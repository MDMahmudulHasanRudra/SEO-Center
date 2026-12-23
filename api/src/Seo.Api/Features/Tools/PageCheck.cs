using System.ComponentModel.DataAnnotations;
using System.Text.RegularExpressions;
using AngleSharp.Dom;
using AngleSharp.Html.Parser;
using Seo.Api.Core;
using Seo.Api.Crawl;

namespace Seo.Api.Features.Tools;

public record PageCheckInput([property: Required, StringLength(2048)] string Url, [property: StringLength(100)] string? Keyword = null);
public record PreviewInput([property: Required, StringLength(2048)] string Url);
/// <summary>Severity is critical, warning or info.</summary>
public record PageFix(string Id, string Severity, string Title, string Why, string How);
public record PageWord(string Text, int Count, double Percent);
public record KeywordPlace(string Where, bool Found);
public record PageImage(string Url, long? Bytes);
/// <summary>What the checker needs beyond what the audit's page reader keeps.</summary>
public record PageExtras(string H1, string? Lang, bool Viewport, bool Favicon, int Insecure, string[] NoAlt, string[] Images, string[] Segments);
public record PageReport(int Score, string Band, List<PageFix> Fixes, List<string> Good);

public partial class PageCheck(PublicWeb web, PageToolLimit limit)
{
    // Vowel signs in Bangla and other scripts are marks, which \w leaves out.
    [GeneratedRegex(@"[\p{L}\p{M}\p{N}\u200c\u200d]+(?:['’\-][\p{L}\p{M}\p{N}\u200c\u200d]+)*")] private static partial Regex Word();
    [GeneratedRegex(@"[.!?;:,()\[\]{}|\u0964\n]+")] private static partial Regex Pause();
    [GeneratedRegex(@"\s+")] private static partial Regex Space();
    static readonly HashSet<string> Stop = [.. ("a about after all also an and any are as at be because been but by can could did do does for from get had has have he her here him his how i if in into is it its just like may me more most my no not of on one only or our out over she so some such than that the their them then there these they this those through to too up us use very was we were what when where which while who why will with would you your"
        + " এবং ও যে এই সেই তার আর একটি এক থেকে করে করা হয় হবে ছিল আছে জন্য সাথে না কি তা তবে বা আপনি আপনার আমরা আমাদের তাদের").Split(' ')];

    static string[] Tokens(string text) => [.. Word().Matches(text.ToLowerInvariant()).Select(m => m.Value)];

    public static PageExtras Extras(string html, string url)
    {
        var doc = new HtmlParser(new HtmlParserOptions { IsScripting = false }).ParseDocument(html);
        foreach (var hidden in doc.QuerySelectorAll("script,style,noscript,template,svg").ToList()) hidden.Remove();
        string? Full(string? value) => !string.IsNullOrWhiteSpace(value) && Uri.TryCreate(new Uri(url), value.Trim(), out var u) && u.Scheme is "http" or "https" ? u.AbsoluteUri : null;
        var images = doc.QuerySelectorAll("img");
        var insecure = !url.StartsWith("https://") ? 0 : doc.QuerySelectorAll("img[src],script[src],iframe[src],video[src],audio[src],source[src],link[rel=stylesheet][href]")
            .Count(e => (e.GetAttribute("src") ?? e.GetAttribute("href"))!.TrimStart().StartsWith("http://", StringComparison.OrdinalIgnoreCase));
        return new(
            Space().Replace(doc.QuerySelector("h1")?.TextContent ?? "", " ").Trim(),
            doc.DocumentElement.GetAttribute("lang")?.Trim(),
            doc.QuerySelector("meta[name=viewport i]")?.GetAttribute("content")?.Replace(" ", "").Contains("width=device-width", StringComparison.OrdinalIgnoreCase) == true,
            doc.QuerySelector("link[rel~=icon]") is not null,
            insecure,
            [.. images.Where(i => !i.HasAttribute("alt")).Select(i => Full(i.GetAttribute("src")) ?? "(image with no address)").Distinct().Take(30)],
            [.. images.Select(i => Full(i.GetAttribute("src"))).OfType<string>().Distinct().Take(20)],
            doc.Body is null ? [] : [.. doc.Body.Descendants<IText>().Select(t => t.Data).Where(t => !string.IsNullOrWhiteSpace(t))]);
    }

    /// <summary>The most used words and two or three word phrases. Phrases never start or end on a filler word.</summary>
    public static List<PageWord>[] TopWords(string[] segments)
    {
        var pieces = segments.SelectMany(s => Pause().Split(s)).Select(Tokens).ToList();
        var total = pieces.Sum(p => p.Length);
        return [.. new[] { 1, 2, 3 }.Select(size => pieces
            .SelectMany(p => Enumerable.Range(0, Math.Max(0, p.Length - size + 1)).Select(i => p[i..(i + size)]))
            .Where(g => !Stop.Contains(g[0]) && !Stop.Contains(g[^1]) && g.All(w => !w.All(char.IsDigit)) && (size > 1 || g[0].Length > 1))
            .GroupBy(g => string.Join(' ', g))
            .Where(g => g.Count() > 1)
            .OrderByDescending(g => g.Count()).ThenBy(g => g.Key, StringComparer.Ordinal)
            .Take(size == 1 ? 10 : 6)
            .Select(g => new PageWord(g.Key, g.Count(), Math.Round(100.0 * g.Count() * size / total, 1)))
            .ToList())];
    }

    public static List<KeywordPlace> Places(string keyword, CrawledPage page, PageExtras extras)
    {
        var wanted = $" {string.Join(' ', Tokens(keyword))} ";
        bool In(IEnumerable<string> words) => wanted.Trim() != "" && $" {string.Join(' ', words)} ".Contains(wanted);
        return
        [
            new("Page title", In(Tokens(page.Title))),
            new("Description", In(Tokens(page.Description))),
            new("Main heading", In(Tokens(extras.H1))),
            new("First 100 words", In(Tokens(string.Join(' ', extras.Segments)).Take(100))),
            new("Web address", In(Tokens(Uri.UnescapeDataString(new Uri(page.Url).AbsolutePath).Replace('-', ' ').Replace('_', ' ')))),
        ];
    }

    /// <summary>Our own score: 100, less 25 for each serious problem, 8 for each warning and 3 for each tip.</summary>
    public static PageReport Report(CrawledPage p, PageExtras x, IReadOnlyList<PageImage> heavy)
    {
        var fixes = new List<PageFix>();
        var good = new List<string>();
        void Check(bool ok, string passed, string id, string severity, string title, string why, string how)
        {
            if (!ok) fixes.Add(new(id, severity, title, why, how));
            else if (passed != "") good.Add(passed);
        }
        Check(p.Indexable, "Google is allowed to show this page.", "noindex", "critical", "This page tells Google not to show it",
            "It will not appear in search results at all.", "Remove \"noindex\" from the page's robots setting. In WordPress, check that search engines are not discouraged.");
        if (p.JavascriptShell)
            Check(false, "", "javascript", "critical", "The page is empty until scripts run",
                "Some search engines and most AI assistants would see a blank page. We couldn't check its text either.", "Ask your developer for server-side rendering or a pre-built HTML version.");
        Check(p.Title != "", "", "title-missing", "critical", "The page has no title", "The title is the blue line people click in Google.", "Add a title of about 30 to 60 characters that says what the page is about.");
        if (p.Title != "")
            Check(p.Title.Length is >= 10 and <= 60, "The title is a good length.", "title-length", "info", p.Title.Length > 60 ? "The title is long" : "The title is very short",
                p.Title.Length > 60 ? "Google will probably cut it off." : "It says little about the page.", "Aim for about 30 to 60 characters, most important words first.");
        Check(p.Description != "", "", "description-missing", "warning", "There is no description", "Google then picks any text from the page to show under your title.", "Add a meta description of one or two sentences that gives a reason to click.");
        if (p.Description != "")
            Check(p.Description.Length is >= 70 and <= 160, "The description is a good length.", "description-length", "info", p.Description.Length > 160 ? "The description is long" : "The description is short",
                p.Description.Length > 160 ? "Google will probably cut it off." : "There is room to say more.", "Aim for about 70 to 160 characters.");
        Check(x.Viewport, "It is set up to fit phone screens.", "viewport", "critical", "The page is not set up for phones",
            "Most people search on a phone, and Google judges the phone version.", "Add <meta name=\"viewport\" content=\"width=device-width, initial-scale=1\"> to the page's head.");
        if (!p.JavascriptShell)
        {
            Check(p.H1Count > 0, "", "h1-missing", "warning", "There is no main heading", "Readers and Google use it to see what the page is about.", "Add one H1 heading at the top of the content.");
            if (p.H1Count > 0) Check(p.H1Count == 1, "It has one clear main heading.", "h1-many", "warning", $"There are {p.H1Count} main headings", "One main heading makes the topic clear.", "Keep one H1 and make the others H2.");
            Check(!p.Headings.Zip(p.Headings.Skip(1)).Any(h => h.Second > h.First + 1), "Headings are in a sensible order.", "heading-order", "info", "Heading levels jump",
                "Screen readers use heading levels like a table of contents.", "Go down one level at a time: H1, then H2, then H3.");
            Check(p.Words >= 150, "There is a fair amount of text.", "thin", "warning", $"Very little text ({p.Words} words)", "A page with little text rarely answers what people search for.", "Add what a visitor would want to know. Quality matters more than length.");
        }
        Check(p.Url.StartsWith("https://"), "It uses a secure connection (https).", "https", "critical", "The page is not secure (no https)", "Browsers warn visitors, and Google prefers secure pages.", "Turn on https with your host; most offer a free certificate.");
        Check(x.Insecure == 0, "", "mixed", "warning", $"{x.Insecure} file(s) load without https", "Browsers may block them, so parts of the page can break.", "Change those http:// addresses to https://.");
        Check(x.NoAlt.Length == 0, p.Images > 0 ? "Every image has a description." : "", "alt", "warning", $"{p.ImagesMissingAlt} image(s) have no description",
            "Blind visitors and image search rely on it.", "Add alt text saying what each picture shows. Leave it empty (alt=\"\") for pure decoration.");
        Check(heavy.Count == 0, "", "heavy-images", "warning", $"{heavy.Count} image(s) are large files", "They make the page slow, especially on phones.", "Resize them to the size they are shown at and save as WebP. Aim for under 300 KB each.");
        var canonical = p.Canonical ?? p.HeaderCanonical;
        Check(canonical is not null, "", "canonical-missing", "info", "No preferred address is set", "If the page opens at several addresses, Google has to guess which to show.", "Add <link rel=\"canonical\"> with this page's own address.");
        if (canonical is not null)
            Check(canonical == Urls.Normalize(p.Url, keepTracking: true), "It names itself as the preferred address.", "canonical-other", "warning", "The page points Google to another address",
                $"Google will usually show {canonical} instead of this page.", "If that is not what you want, set the canonical link to this page's own address.");
        Check(!string.IsNullOrWhiteSpace(p.OgTitle) && !string.IsNullOrWhiteSpace(p.OgImage), "Shared links get a title and picture.", "social", "info", "Sharing the page may look plain",
            "Facebook, WhatsApp and LinkedIn use special tags for the title and picture.", "Open the Google and social preview tool and copy the tags it makes.");
        Check(!string.IsNullOrEmpty(x.Lang), "The page says what language it is in.", "lang", "info", "The page doesn't say its language", "It helps browsers and screen readers.", "Add lang to the html tag, for example <html lang=\"en\">.");
        Check(x.Favicon, "", "favicon", "info", "No site icon is named", "Google shows the icon next to your result.", "Add <link rel=\"icon\" href=\"/favicon.png\">.");
        Check(p.ResponseMs <= 1500, "The server answered quickly.", "slow", "info", $"The server took {p.ResponseMs / 1000.0:0.0} seconds to answer", "Slow pages lose visitors.", "Turn on caching, or ask your host why it is slow.");

        static int Weight(string severity) => severity switch { "critical" => 25, "warning" => 8, _ => 3 };
        var score = Math.Max(0, 100 - fixes.Sum(f => Weight(f.Severity)));
        // A page hidden from Google is never "good", whatever else it does well.
        if (!p.Indexable) score = Math.Min(score, 40);
        return new(score, score >= 80 ? "Good" : score >= 50 ? "Needs work" : "Poor", [.. fixes.OrderByDescending(f => Weight(f.Severity))], good);
    }

    static CrawledPage Read(PageChain chain, string html)
    {
        var response = chain.Response!;
        return PageReader.Read(html, new CrawledPage(Urls.Normalize(chain.Url, keepTracking: true) ?? chain.Url, chain.Status, "ok", chain.Hops[^1].Ms)
        {
            XRobotsTag = response.Headers.TryGetValues("X-Robots-Tag", out var robots) ? string.Join(",", robots) : null,
            HeaderCanonical = response.Headers.TryGetValues("Link", out var links) ? HeaderCanonical(string.Join(",", links), chain.Url) : null,
        });
    }

    [GeneratedRegex(@"<([^>]*)>\s*;[^,<]*\brel\s*=\s*""?canonical\b", RegexOptions.IgnoreCase)] private static partial Regex CanonicalLink();
    static string? HeaderCanonical(string link, string url) => CanonicalLink().Match(link) is { Success: true } m ? Urls.Normalize(m.Groups[1].Value, url, keepTracking: true) : null;

    async Task<long?> Size(string url, CancellationToken stop)
    {
        if (stop.IsCancellationRequested) return null;
        using var chain = await PageFetch.Chain(web, url, HttpMethod.Head, TimeSpan.FromSeconds(5), stop);
        return chain.Status == 200 ? chain.Response!.Content.Headers.ContentLength : null;
    }

    [Rpc("tools-page/checkPage")]
    public async Task<object> Check(Ctx ctx, PageCheckInput input)
    {
        if (!limit.Allow(ctx.UserId, "page", 10)) return new { Ok = false, Message = PageToolLimit.Wait };
        using var all = new CancellationTokenSource(TimeSpan.FromSeconds(45));
        var (chain, html, message) = await PageFetch.Html(web, input.Url, all.Token);
        if (chain is null) return new { Ok = false, Message = message };
        using var held = chain;
        var page = Read(chain, html);
        var extras = Extras(html, chain.Url);
        var sizes = await PageFetch.Gently(extras.Images, u => new Uri(u).Host, async u => new PageImage(u, await Size(u, all.Token)), total: 5);
        var heavy = sizes.Where(i => i.Bytes > 300_000).OrderByDescending(i => i.Bytes).ToList();
        var report = Report(page, extras, heavy);
        var words = TopWords(extras.Segments);
        return new
        {
            Ok = true, chain.Url, report.Score, report.Band, report.Fixes, report.Good, page.Title, page.Description, page.Words,
            TopWords = words[0], TopPairs = words[1], TopTriples = words[2], ImagesWithoutDescription = extras.NoAlt, LargeImages = heavy,
            Keyword = string.IsNullOrWhiteSpace(input.Keyword) ? null : Places(input.Keyword, page, extras),
        };
    }

    /// <summary>Width and height from the first bytes of a PNG, GIF, JPEG or WebP.</summary>
    public static (int Width, int Height)? ImageSize(ReadOnlySpan<byte> b)
    {
        if (b.Length < 30) return null;
        if (b[0] == 0x89 && b[1] == 'P' && b[2] == 'N' && b[3] == 'G') return (b[16] << 24 | b[17] << 16 | b[18] << 8 | b[19], b[20] << 24 | b[21] << 16 | b[22] << 8 | b[23]);
        if (b[0] == 'G' && b[1] == 'I' && b[2] == 'F') return (b[6] | b[7] << 8, b[8] | b[9] << 8);
        if (b[0] == 'R' && b[1] == 'I' && b[2] == 'F' && b[3] == 'F' && b[8] == 'W' && b[9] == 'E' && b[10] == 'B' && b[11] == 'P')
            return (b[12], b[13], b[14], b[15]) switch
            {
                (0x56, 0x50, 0x38, 0x20) => ((b[26] | b[27] << 8) & 0x3fff, (b[28] | b[29] << 8) & 0x3fff),
                (0x56, 0x50, 0x38, 0x4c) => (1 + ((b[21] | b[22] << 8) & 0x3fff), 1 + ((b[22] >> 6 | b[23] << 2 | b[24] << 10) & 0x3fff)),
                (0x56, 0x50, 0x38, 0x58) => (1 + (b[24] | b[25] << 8 | b[26] << 16), 1 + (b[27] | b[28] << 8 | b[29] << 16)),
                _ => null,
            };
        if (b[0] != 0xff || b[1] != 0xd8) return null;
        for (var i = 2; i + 9 < b.Length;)
        {
            if (b[i] != 0xff) return null;
            var marker = b[i + 1];
            if (marker == 0xff) { i++; continue; }
            if (marker is >= 0xc0 and <= 0xcf and not (0xc4 or 0xc8 or 0xcc)) return (b[i + 7] << 8 | b[i + 8], b[i + 5] << 8 | b[i + 6]);
            i += 2 + (b[i + 2] << 8 | b[i + 3]);
        }
        return null;
    }

    async Task<object?> Picture(string url, CancellationToken stop)
    {
        using var chain = await PageFetch.Chain(web, url, HttpMethod.Get, TimeSpan.FromSeconds(8), stop);
        if (chain.Status != 200) return new { Works = false, Width = (int?)null, Height = (int?)null, Bytes = (long?)null };
        byte[] start;
        try { start = await PublicWeb.Bytes(chain.Response!, 600_000, stop: stop) ?? []; }
        catch (Exception e) when (e is HttpRequestException or OperationCanceledException or IOException) { return null; }
        var size = ImageSize(start);
        return new { Works = true, Width = size?.Width, Height = size?.Height, Bytes = chain.Response!.Content.Headers.ContentLength };
    }

    [Rpc("tools-page/preview")]
    public async Task<object> Preview(Ctx ctx, PreviewInput input)
    {
        if (!limit.Allow(ctx.UserId, "preview", 20)) return new { Ok = false, Message = PageToolLimit.Wait };
        using var all = new CancellationTokenSource(TimeSpan.FromSeconds(30));
        var (chain, html, message) = await PageFetch.Html(web, input.Url, all.Token);
        if (chain is null) return new { Ok = false, Message = message };
        using var held = chain;
        var doc = new HtmlParser(new HtmlParserOptions { IsScripting = false }).ParseDocument(html);
        var page = Read(chain, html);
        string Meta(string name) => doc.QuerySelector($"meta[property='{name}' i],meta[name='{name}' i]")?.GetAttribute("content")?.Trim() ?? "";
        var named = Meta("og:image") is { Length: > 0 } og ? og : Meta("twitter:image");
        var image = named != "" && Uri.TryCreate(new Uri(chain.Url), named, out var u) && u.Scheme is "http" or "https" ? u.AbsoluteUri : "";
        return new
        {
            Ok = true, chain.Url, page.Title, page.Description, SiteName = Meta("og:site_name"), OgTitle = Meta("og:title"), OgDescription = Meta("og:description"),
            Image = image, TwitterCard = Meta("twitter:card"), Picture = image == "" ? null : await Picture(image, all.Token),
        };
    }
}
