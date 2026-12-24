using System.ComponentModel.DataAnnotations;
using AngleSharp.Html.Parser;
using Seo.Api.Core;

namespace Seo.Api.Features.Tools;

public record CompareInput([property: Required, StringLength(2048)] string Url, [property: Required, StringLength(2048)] string Other);
public record PageHeading(int Level, string Text);
/// <summary>One side of a comparison. When Ok is false, Message says why and the rest is empty.</summary>
public record ComparedPage(bool Ok, string? Message, string Url, string Title, string Description, int Words, List<PageHeading> Headings, List<PageWord> TopWords);
public record ImageRow(string Url, string? Alt, long? Bytes, string? Format, bool OldFormat, bool Big);

/// <summary>The image checker and the page comparison: both read pages the same way as the page checker.</summary>
public partial class PageCheck
{
    public const int MaxImages = 60;
    public const long BigImage = 300_000;

    /// <summary>Every picture in the page's code, once per address. Alt is null when the tag has none at all.</summary>
    public static List<(string Url, string? Alt)> Pictures(string html, string url)
    {
        var doc = new HtmlParser(new HtmlParserOptions { IsScripting = false }).ParseDocument(html);
        var found = new Dictionary<string, string?>();
        foreach (var img in doc.QuerySelectorAll("img"))
        {
            // Lazy loaders keep the real address in data-src and a tiny placeholder in src.
            var src = img.GetAttribute("data-src") is { Length: > 0 } lazy ? lazy : img.GetAttribute("src");
            if (string.IsNullOrWhiteSpace(src) || !Uri.TryCreate(new Uri(url), src.Trim(), out var full) || full.Scheme is not ("http" or "https")) continue;
            var alt = img.GetAttribute("alt")?.Trim();
            // The same file used twice is flagged if any use lacks a description.
            if (!found.TryGetValue(full.AbsoluteUri, out var seen)) found[full.AbsoluteUri] = alt;
            else if (alt is null) found[full.AbsoluteUri] = null;
        }
        return [.. found.Select(f => (f.Key, f.Value))];
    }

    /// <summary>The file type from what the server says, or failing that from the address.</summary>
    public static string? Format(string? type, string url)
    {
        var name = type?.StartsWith("image/", StringComparison.OrdinalIgnoreCase) == true ? type[6..] : Path.GetExtension(new Uri(url).AbsolutePath).TrimStart('.');
        return name.ToLowerInvariant() switch
        {
            "jpg" or "jpeg" or "pjpeg" => "JPEG", "png" => "PNG", "gif" => "GIF", "bmp" or "x-ms-bmp" => "BMP", "tif" or "tiff" => "TIFF",
            "webp" => "WebP", "avif" => "AVIF", "svg" or "svg+xml" => "SVG", "x-icon" or "vnd.microsoft.icon" or "ico" => "ICO",
            _ => null,
        };
    }

    async Task<ImageRow> Picture((string Url, string? Alt) image, CancellationToken stop)
    {
        long? bytes = null;
        string? type = null;
        if (!stop.IsCancellationRequested)
        {
            using var chain = await PageFetch.Chain(web, image.Url, HttpMethod.Head, TimeSpan.FromSeconds(5), stop);
            if (chain.Status == 200)
            {
                bytes = chain.Response!.Content.Headers.ContentLength;
                type = chain.Response.Content.Headers.ContentType?.MediaType;
            }
        }
        var format = Format(type, image.Url);
        return new(image.Url, image.Alt, bytes, format, format is "JPEG" or "PNG" or "GIF" or "BMP" or "TIFF", bytes > BigImage);
    }

    [Rpc("tools-page/checkImages")]
    public async Task<object> Images(Ctx ctx, PreviewInput input)
    {
        if (!limit.Allow(ctx.UserId, "images", 6)) return new { Ok = false, Message = PageToolLimit.Wait };
        using var all = new CancellationTokenSource(TimeSpan.FromSeconds(45));
        var (chain, html, message) = await PageFetch.Html(web, input.Url, all.Token);
        if (chain is null) return new { Ok = false, Message = message };
        using var held = chain;
        var pictures = Pictures(html, chain.Url);
        var rows = await PageFetch.Gently(pictures.Take(MaxImages).ToList(), p => new Uri(p.Url).Host, p => Picture(p, all.Token), total: 5);
        return new { Ok = true, chain.Url, Total = pictures.Count, Images = rows };
    }

    /// <summary>Words and pairs the other page uses at least twice and ours never does.</summary>
    public static List<PageWord> Missing(string mine, string[] theirs)
    {
        var have = $" {string.Join(' ', Tokens(mine))} ";
        var pieces = theirs.SelectMany(s => Pause().Split(s)).Select(Tokens).ToList();
        var total = Math.Max(1, pieces.Sum(p => p.Length));
        return [.. new[] { 2, 1 }.SelectMany(size => pieces
                .SelectMany(p => Enumerable.Range(0, Math.Max(0, p.Length - size + 1)).Select(i => p[i..(i + size)]))
                .Where(g => !Stop.Contains(g[0]) && !Stop.Contains(g[^1]) && g.All(w => w.Length > 1 && !w.All(char.IsDigit)))
                .GroupBy(g => string.Join(' ', g))
                .Where(g => g.Count() > 1 && !have.Contains($" {g.Key} "))
                .OrderByDescending(g => g.Count()).ThenBy(g => g.Key, StringComparer.Ordinal)
                .Take(size == 2 ? 10 : 20)
                .Select(g => new PageWord(g.Key, g.Count(), Math.Round(100.0 * g.Count() * size / total, 1))))];
    }

    async Task<(ComparedPage Page, string[] Text)> Side(string input, CancellationToken stop)
    {
        var (chain, html, message) = await PageFetch.Html(web, input, stop);
        if (chain is null) return (new(false, message, input, "", "", 0, [], []), []);
        using var held = chain;
        var page = Read(chain, html);
        var extras = Extras(html, chain.Url);
        var doc = new HtmlParser(new HtmlParserOptions { IsScripting = false }).ParseDocument(html);
        var headings = doc.QuerySelectorAll("h1,h2,h3")
            .Select(h => new PageHeading(h.LocalName[1] - '0', Space().Replace(h.TextContent, " ").Trim()))
            .Where(h => h.Text != "").Take(80).ToList();
        return (new(true, null, chain.Url, page.Title, page.Description, page.Words, headings, TopWords(extras.Segments)[0]),
            [page.Title, page.Description, .. extras.Segments]);
    }

    [Rpc("tools-page/comparePages")]
    public async Task<object> Compare(Ctx ctx, CompareInput input)
    {
        if (!limit.Allow(ctx.UserId, "compare", 6)) return new { Ok = false, Message = PageToolLimit.Wait };
        using var all = new CancellationTokenSource(TimeSpan.FromSeconds(45));
        var mine = Side(input.Url, all.Token);
        var theirs = Side(input.Other, all.Token);
        await Task.WhenAll(mine, theirs);
        var (a, aText) = await mine;
        var (b, bText) = await theirs;
        // With one page unread, "you are missing everything" would be a lie, so nothing is listed.
        return new { Ok = true, Mine = a, Theirs = b, Missing = a.Ok && b.Ok ? Missing(string.Join('\n', aText), bText) : [] };
    }
}
