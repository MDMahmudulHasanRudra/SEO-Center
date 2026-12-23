using System.Security.Cryptography;
using System.Text;
using System.Text.RegularExpressions;
using AngleSharp.Dom;
using AngleSharp.Html.Parser;
using Seo.Api.Core;

namespace Seo.Api.Crawl;

public record Link(string Url, bool Internal);

/// <summary>What one fetched page told us.</summary>
public record CrawledPage(string Url, int Status, string FetchClass, int ResponseMs)
{
    public string? RedirectUrl { get; init; }
    public string? XRobotsTag { get; init; }
    public string? HeaderCanonical { get; init; }
    public bool IsHtml { get; init; }
    public string Title { get; init; } = "";
    public string Description { get; init; } = "";
    public string? Canonical { get; init; }
    public string? RobotsMeta { get; init; }
    public string? OgTitle { get; init; }
    public string? OgDescription { get; init; }
    public string? OgImage { get; init; }
    public int H1Count { get; init; }
    public int[] Headings { get; init; } = [];
    public int Words { get; init; }
    public string? ContentHash { get; init; }
    public bool JavascriptShell { get; init; }
    public int Images { get; init; }
    public int ImagesMissingAlt { get; init; }
    public Link[] Links { get; init; } = [];
    public bool StructuredData { get; init; }
    public bool Indexable { get; init; }
    public int? Depth { get; init; }
    public bool InSitemap { get; init; }
}

public record Issue(string Type, string? PageId, string PageUrl, object? Details = null);

public static partial class PageReader
{
    static readonly HashSet<string> Hidden = ["SCRIPT", "STYLE", "NOSCRIPT", "SVG", "TEMPLATE", "HEAD"];
    static readonly HashSet<string> Blocks = [.. "ADDRESS ARTICLE ASIDE BLOCKQUOTE BR CAPTION DD DETAILS DIALOG DIV DL DT FIELDSET FIGCAPTION FIGURE FOOTER FORM H1 H2 H3 H4 H5 H6 HEADER HGROUP HR LI MAIN NAV OL P PRE SECTION SUMMARY TABLE TD TH TR UL".Split(' ')];
    static readonly HashSet<string> AppRoots = ["root", "app", "__next", "__nuxt"];
    [GeneratedRegex(@"[\p{IsCJKUnifiedIdeographs}\p{IsHiragana}\p{IsKatakana}\p{IsThai}\p{IsLao}\p{IsKhmer}\p{IsMyanmar}]")] private static partial Regex Spaceless();
    [GeneratedRegex(@"\s+")] private static partial Regex Space();
    [GeneratedRegex(@"<title>\s*(?:just a moment\.\.\.|attention required! \| cloudflare|one moment, please\.\.\.|checking your browser)\s*</title>|/\.well-known/sgcaptcha/", RegexOptions.IgnoreCase)] private static partial Regex Challenge();

    /// <summary>Whether we got the page, or a refusal: ok, blocked, rate_limited or error.</summary>
    public static string Classify(int status, bool mitigated, string start) => status switch
    {
        0 => "error",
        429 => "rate_limited",
        _ when mitigated || status is 401 or 403 or 202 => "blocked",
        >= 200 and < 300 when Challenge().IsMatch(start) => "blocked",
        503 when new[] { "just a moment...", "challenge-platform", "cf-browser-verification", "attention required! | cloudflare", "verifying you are human" }.Any(m => start.Contains(m, StringComparison.OrdinalIgnoreCase)) => "blocked",
        _ => "ok",
    };

    // shortcut: scripts without spaces (Chinese, Japanese, Thai) are counted as two characters a word.
    // Use an ICU word breaker if thin-content results on such sites look wrong.
    static int CountWords(string text) => text.Split(' ', StringSplitOptions.RemoveEmptyEntries)
        .Sum(t => Spaceless().Count(t) is var dense && dense > 0 ? Math.Max(1, (dense + 1) / 2) : 1);

    static void VisibleText(INode node, StringBuilder into)
    {
        foreach (var child in node.ChildNodes)
        {
            if (child is IText text) into.Append(text.Data);
            else if (child is IElement element && !Hidden.Contains(element.TagName.ToUpperInvariant()))
            {
                var block = Blocks.Contains(element.TagName.ToUpperInvariant());
                if (block) into.Append(' ');
                VisibleText(element, into);
                if (block) into.Append(' ');
            }
        }
    }
    static string TextOf(INode node) { var text = new StringBuilder(); VisibleText(node, text); return Space().Replace(text.ToString(), " ").Trim(); }

    /// <summary>Reads the parts of a page the audit checks.</summary>
    public static CrawledPage Read(string html, CrawledPage page)
    {
        var doc = new HtmlParser(new HtmlParserOptions { IsScripting = false }).ParseDocument(html);
        // Text for browsers without JavaScript is not what visitors or Google see.
        foreach (var fallback in doc.QuerySelectorAll("noscript").ToList()) fallback.Remove();
        string? Meta(string selector) => doc.QuerySelector(selector)?.GetAttribute("content");

        var text = doc.Body is { } body ? TextOf(body) : "";
        var headings = doc.QuerySelectorAll("h1,h2,h3,h4,h5,h6").ToArray();
        var images = doc.QuerySelectorAll("img");
        var links = new Dictionary<string, Link>();
        foreach (var a in doc.QuerySelectorAll("a[href]"))
        {
            if (links.Count >= 1000) break;
            var href = a.GetAttribute("href")!.Trim();
            if (href == "" || href[0] == '#' || Urls.Normalize(href, page.Url) is not { } url) continue;
            links.TryAdd(url, new(url, Urls.SameSite(url, page.Url)));
        }
        var words = CountWords(text);
        var hasRoot = doc.Body?.QuerySelector("app-root") is not null || AppRoots.Any(id => doc.GetElementById(id) is not null);
        var hasScript = doc.QuerySelectorAll("script").Any(s => s.GetAttribute("type")?.ToLowerInvariant() is null or "" or "module" or "text/javascript" or "application/javascript");
        var shell = hasRoot && hasScript && words < 20 && headings.Length == 0 && links.Count == 0 && images.Length == 0;
        var robots = Meta("meta[name=robots i]");
        var canonical = doc.QuerySelector("link[rel=canonical]")?.GetAttribute("href");
        return page with
        {
            IsHtml = true,
            Title = Space().Replace(doc.QuerySelectorAll("title").FirstOrDefault(t => t.Closest("svg") is null)?.TextContent ?? "", " ").Trim(),
            Description = Meta("meta[name=description i]")?.Trim() ?? "",
            Canonical = string.IsNullOrWhiteSpace(canonical) ? null : Urls.Normalize(canonical, page.Url, keepTracking: true) ?? canonical,
            RobotsMeta = robots, OgTitle = Meta("meta[property='og:title']"), OgDescription = Meta("meta[property='og:description']"), OgImage = Meta("meta[property='og:image']"),
            H1Count = headings.Count(h => h.TagName == "H1" && TextOf(h) != ""), Headings = headings.Select(h => h.TagName[1] - '0').ToArray(),
            Words = words, JavascriptShell = shell, ContentHash = text == "" || shell ? null : Convert.ToHexStringLower(SHA256.HashData(Encoding.UTF8.GetBytes(text))),
            Images = images.Length, ImagesMissingAlt = images.Count(i => !i.HasAttribute("alt")), Links = [.. links.Values],
            StructuredData = doc.QuerySelector("script[type='application/ld+json']") is not null,
            Indexable = !$"{robots},{page.XRobotsTag}".Contains("noindex", StringComparison.OrdinalIgnoreCase),
        };
    }

    static string Short(string text) => text.Length > 100 ? text[..100] + "…" : text;

    /// <summary>Problems visible from the page alone.</summary>
    public static IEnumerable<Issue> Check(CrawledPage p, string id)
    {
        Issue Found(string type, object? details = null) => new(type, id, p.Url, details);
        if (p.FetchClass == "blocked") { yield return Found("blocked-page", new { statusCode = p.Status }); yield break; }
        if (p.FetchClass == "rate_limited") { yield return Found("rate-limited-page", new { statusCode = p.Status }); yield break; }
        if (p.FetchClass == "error") yield break;
        if (p.Status >= 500) { yield return Found("server-error", new { statusCode = p.Status }); yield break; }
        if (p.Status >= 400) { yield return Found("broken-page", new { statusCode = p.Status }); yield break; }
        if (p.Status >= 300) yield break;
        if (p.ResponseMs > 1500) yield return Found("slow-response", new { responseTimeMs = p.ResponseMs });
        if (!p.IsHtml) yield break;
        if (!p.Indexable) yield return Found("noindex-page", new { robotsMeta = p.RobotsMeta, xRobotsTag = p.XRobotsTag });
        if (p.Canonical is not null && p.HeaderCanonical is not null && p.Canonical != p.HeaderCanonical) yield return Found("canonical-conflict", new { htmlCanonical = p.Canonical, headerCanonical = p.HeaderCanonical });
        if ((p.Canonical ?? p.HeaderCanonical) is { } canonical && canonical != p.Url) yield return Found("canonicalized-page", new { canonicalUrl = canonical });
        if (p.Depth >= 5) yield return Found("deep-page", new { crawlDepth = p.Depth });
        if (p.JavascriptShell) { yield return Found("javascript-rendering-suspected", new { wordCount = p.Words }); yield break; }
        if (p.Title == "") yield return Found("missing-title");
        else if (p.Title.Length > 60) yield return Found("title-too-long", new { length = p.Title.Length, max = 60, title = Short(p.Title) });
        else if (p.Title.Length < 10) yield return Found("title-too-short", new { length = p.Title.Length, min = 10, title = p.Title });
        if (p.Description == "") yield return Found("missing-meta-description");
        else if (p.Description.Length > 160) yield return Found("meta-description-too-long", new { length = p.Description.Length, max = 160, description = Short(p.Description) });
        else if (p.Description.Length < 70) yield return Found("meta-description-too-short", new { length = p.Description.Length, min = 70, description = p.Description });
        if (p.H1Count == 0) yield return Found("missing-h1");
        else if (p.H1Count > 1) yield return Found("multiple-h1", new { h1Count = p.H1Count });
        if (p.Headings.Zip(p.Headings.Skip(1)).Any(x => x.Second > x.First + 1)) yield return Found("heading-order-skip");
        if (p.Indexable && p.Words < 150) yield return Found("thin-content", new { wordCount = p.Words });
        if (p.ImagesMissingAlt > 0) yield return Found("images-missing-alt", new { imagesMissingAlt = p.ImagesMissingAlt, imagesTotal = p.Images });
        if (p.Indexable && p.Links.Length == 0) yield return Found("no-outgoing-links");
    }

    public static string Severity(string type) => type switch
    {
        "blocked-page" or "server-error" or "broken-internal-link" or "missing-title" => "critical",
        "title-too-long" or "title-too-short" or "meta-description-too-long" or "meta-description-too-short" or "heading-order-skip" or "slow-response" or "noindex-page" or "canonicalized-page" or "deep-page" => "info",
        _ => "warning",
    };
}
