using System.Net;
using System.Text.Json;
using System.Text.RegularExpressions;
using AngleSharp.Html.Parser;
using Seo.Api.Crawl;

namespace Seo.Api.Autopilot;

/// <summary>A page as a visitor sees it.</summary>
public record LivePage(string Url, string Html, string Title, string Description, string Heading, string[] JsonLd, string[] Links)
{
    public static LivePage Parse(string url, string html)
    {
        var doc = new HtmlParser(new HtmlParserOptions { IsScripting = false }).ParseDocument(html);
        return new(url, html, SiteText.Clean(doc.QuerySelector("title")?.TextContent), SiteText.Clean(doc.QuerySelector("meta[name=description i]")?.GetAttribute("content")),
            SiteText.Clean(doc.QuerySelector("h1")?.TextContent), doc.QuerySelectorAll("script[type='application/ld+json']").Select(s => s.TextContent).ToArray(),
            doc.QuerySelectorAll("a[href]").Select(a => a.GetAttribute("href")!).ToArray());
    }

    /// <param name="fresh">Adds a throwaway query, so a cached copy does not answer for the page.</param>
    public static async Task<LivePage?> Fetch(PublicWeb web, string url, bool fresh = false)
    {
        try
        {
            var asked = fresh ? url + (url.Contains('?') ? "&" : "?") + "sccheck=" + DateTime.UtcNow.Ticks : url;
            if (await web.Follow(asked, TimeSpan.FromSeconds(15)) is not { } got) return null;
            using var response = got.Response;
            return response.IsSuccessStatusCode ? Parse(url, await PublicWeb.Text(response, 3_000_000)) : null;
        }
        catch (Exception e) when (e is HttpRequestException or OperationCanceledException or IOException or Seo.Api.Core.AppError) { return null; }
    }

    /// <summary>Which system the site runs on, to say where to paste.</summary>
    public string Platform => Html.Contains("cdn.shopify.com") ? "Shopify" : Html.Contains("wixstatic.com") ? "Wix" : Html.Contains("squarespace") ? "Squarespace"
        : Html.Contains("data-wf-site") ? "Webflow" : Html.Contains("/wp-content/") ? "WordPress" : "";
}

/// <summary>Small text rules shared by every way of changing a website.</summary>
public static partial class SiteText
{
    [GeneratedRegex(@"\s+")] private static partial Regex Space();
    [GeneratedRegex("<[^>]+>")] private static partial Regex Tags();
    [GeneratedRegex("""(?:href|src)\s*=\s*(?:"([^"]*)"|'([^']*)')""", RegexOptions.IgnoreCase)] private static partial Regex Addresses();
    [GeneratedRegex(@"<\s*(script|iframe|object|embed|form)\b|\son\w+\s*=|javascript:", RegexOptions.IgnoreCase)] private static partial Regex Active();

    public static string Clean(string? text) => Space().Replace(WebUtility.HtmlDecode(text ?? ""), " ").Trim();
    public static bool Same(string? a, string? b) => Clean(a) == Clean(b);
    public static bool SameHtml(string? a, string? b) => (a ?? "").Replace("\r\n", "\n").Trim() == (b ?? "").Replace("\r\n", "\n").Trim();
    public static string Plain(string? html) => Clean(Tags().Replace(html ?? "", " "));

    public static string Host(string host) => host.ToLowerInvariant().TrimEnd('.') is var h && h.StartsWith("www.") ? h[4..] : host.ToLowerInvariant().TrimEnd('.');

    /// <summary>Whether a new body keeps what was there: nothing removed, nothing that runs added.</summary>
    public static string? Unsafe(string? before, string after)
    {
        if (Active().Matches(after).Count > Active().Matches(before ?? "").Count) return "The new text holds code, so it was not used.";
        if (before is null) return null;
        var kept = Addresses().Matches(after).Select(m => m.Groups[1].Value + m.Groups[2].Value).ToHashSet();
        if (Addresses().Matches(before).Any(m => !kept.Contains(m.Groups[1].Value + m.Groups[2].Value)) || Plain(after).Length < Plain(before).Length * 0.8)
            return "The new text would remove part of the page, so it was not used.";
        return null;
    }

    /// <summary>The structured data ready for a script tag, or null when it is no JSON object or claims reviews or ratings.</summary>
    public static string? JsonLd(string text)
    {
        try
        {
            using var parsed = JsonDocument.Parse(text);
            if (parsed.RootElement.ValueKind is not (JsonValueKind.Object or JsonValueKind.Array) || Claims(parsed.RootElement)) return null;
            return JsonSerializer.Serialize(parsed.RootElement).Replace("<", "\\u003c");
        }
        catch (JsonException) { return null; }

        static bool Claims(JsonElement e) => e.ValueKind switch
        {
            JsonValueKind.Object => e.EnumerateObject().Any(p => p.Name.Contains("review", StringComparison.OrdinalIgnoreCase) || p.Name.Contains("rating", StringComparison.OrdinalIgnoreCase)
                || p.Name == "award" || p.Name == "@type" && Regex.IsMatch(p.Value.ToString(), "Review|Rating", RegexOptions.IgnoreCase) || Claims(p.Value)),
            JsonValueKind.Array => e.EnumerateArray().Any(Claims),
            _ => false,
        };
    }

    public static bool HasJsonLd(LivePage page, string wanted)
    {
        static string? Flat(string json) { try { return JsonSerializer.Serialize(JsonDocument.Parse(json).RootElement); } catch (JsonException) { return null; } }
        var flat = Flat(wanted);
        return flat is not null && page.JsonLd.Any(s => Flat(s) == flat);
    }
}
