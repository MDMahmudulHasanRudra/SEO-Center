using System.ComponentModel.DataAnnotations;
using System.Text.RegularExpressions;
using AngleSharp.Html.Parser;
using Seo.Api.Core;
using Seo.Api.Crawl;

namespace Seo.Api.Features.Tools;

public record LinkCheckInput([property: Required, StringLength(2048)] string Url);
public record PageLink(string Url, string Text);
/// <summary>State is ok, moved, broken or unsure ("couldn't check": it may well work for a person).</summary>
public record LinkResult(string Url, string Text, string State, int? Status, string? Note, string? FinalUrl);

public partial class LinkCheck(PublicWeb web, PageToolLimit limit)
{
    public const int MaxLinks = 200;
    [GeneratedRegex(@"\s+")] private static partial Regex Space();

    /// <summary>Every web address the page links to, once each, with the words of its first link.</summary>
    public static List<PageLink> Links(string html, string pageUrl)
    {
        var doc = new HtmlParser().ParseDocument(html);
        var from = new Uri(pageUrl);
        if (doc.QuerySelector("base[href]")?.GetAttribute("href") is { } own && Uri.TryCreate(from, own, out var other)) from = other;
        var links = new Dictionary<string, PageLink>();
        foreach (var a in doc.QuerySelectorAll("a[href]"))
        {
            var href = a.GetAttribute("href")!.Trim();
            if (href == "" || href[0] == '#' || !Uri.TryCreate(from, href, out var to) || to.Scheme is not ("http" or "https") || to.Host == "") continue;
            var url = to.GetComponents(UriComponents.HttpRequestUrl, UriFormat.UriEscaped);
            var text = Space().Replace(a.TextContent, " ").Trim();
            if (text == "") text = a.QuerySelector("img")?.GetAttribute("alt")?.Trim() ?? "";
            links.TryAdd(url, new(url, text.Length > 80 ? text[..80] + "…" : text));
        }
        return [.. links.Values];
    }

    /// <summary>Only a clear "not there" counts as broken; a refusal says nothing about what a visitor sees.</summary>
    public static (string State, string? Note) Judge(int status, string? problem, bool moved)
    {
        if (problem is not null) return problem switch
        {
            "dns" => ("broken", "That website doesn't exist."),
            "connect" => ("broken", "Nothing answers at that address."),
            "tls" => ("broken", "Its security certificate is broken."),
            "loop" or "too-many" => ("broken", "It redirects in a circle."),
            "bad-location" => ("broken", "It redirects to something that isn't a web page."),
            "timeout" => ("unsure", "Too slow to answer."),
            _ => ("unsure", "It points inside a private network."),
        };
        return status switch
        {
            >= 200 and < 300 when status != 202 => (moved ? "moved" : "ok", null),
            404 or 410 => ("broken", "Page not found."),
            501 or 503 or 520 or 521 or 522 or 523 => ("unsure", "The site is busy or blocking automated checks."),
            >= 500 and < 600 => ("broken", "The server shows an error."),
            401 or 403 => ("unsure", "The site asks for a login or blocks automated checks."),
            429 => ("unsure", "The site asked us to slow down."),
            _ => ("unsure", "The site refused our automated check."),
        };
    }

    async Task<LinkResult> One(PageLink link, CancellationToken stop)
    {
        if (stop.IsCancellationRequested) return new(link.Url, link.Text, "unsure", null, "We ran out of time before reaching this one.", null);
        var chain = await PageFetch.Chain(web, link.Url, HttpMethod.Head, TimeSpan.FromSeconds(8), stop);
        // Plenty of servers answer HEAD wrongly, so a bad answer is only believed after asking the normal way.
        if (chain.Status >= 400 && chain.Status != 429 || chain.Problem is "connect")
        {
            chain.Dispose();
            chain = await PageFetch.Chain(web, link.Url, HttpMethod.Get, TimeSpan.FromSeconds(8), stop);
        }
        using (chain)
        {
            var moved = chain.Hops.Count > 1;
            var (state, note) = Judge(chain.Status, chain.Problem, moved);
            return new(link.Url, link.Text, state, chain.Status == 0 ? null : chain.Status, note, moved ? chain.Url : null);
        }
    }

    [Rpc("tools-page/checkLinks")]
    public async Task<object> Check(Ctx ctx, LinkCheckInput input)
    {
        if (!limit.Allow(ctx.UserId, "links", 5)) return new { Ok = false, Message = PageToolLimit.Wait };
        using var all = new CancellationTokenSource(TimeSpan.FromSeconds(75));
        var (chain, html, message) = await PageFetch.Html(web, input.Url, all.Token);
        if (chain is null) return new { Ok = false, Message = message };
        using var page = chain;
        var found = Links(html, page.Url);
        var results = await PageFetch.Gently(found.Take(MaxLinks).ToList(), l => new Uri(l.Url).Host, l => One(l, all.Token));
        return new { Ok = true, page.Url, Found = found.Count, Links = results };
    }
}
