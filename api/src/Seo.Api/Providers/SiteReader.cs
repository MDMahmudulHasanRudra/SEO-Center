using System.Net;
using System.Text.RegularExpressions;
using Seo.Api.Core;
using Seo.Api.Crawl;

namespace Seo.Api.Providers;

public record SitePage(string Url, string? Title, string Text);
/// <summary>One page as it was fetched. <paramref name="Url"/> is where redirects ended.</summary>
public record WebPage(string Url, int Status, string Html, bool Rendered);

/// <summary>Reads a website's homepage and a few pages from its sitemap as plain text.</summary>
public partial class SiteReader(PublicWeb web, Renderer renderer)
{
    const int PageLimit = 4000, MostHtml = 3_000_000;
    [GeneratedRegex(@"<(script|style|noscript)\b[^>]*>[\s\S]*?</\1>|<!--[\s\S]*?-->|<[^>]+>", RegexOptions.IgnoreCase)] private static partial Regex Markup();
    [GeneratedRegex(@"\s+")] private static partial Regex Spaces();
    [GeneratedRegex(@"<title[^>]*>([^<]*)</title>", RegexOptions.IgnoreCase)] private static partial Regex Title();
    [GeneratedRegex(@"<loc>\s*([^<\s]+)\s*</loc>", RegexOptions.IgnoreCase)] private static partial Regex Location();
    [GeneratedRegex(@"<sitemapindex\b", RegexOptions.IgnoreCase)] private static partial Regex Index();

    public async Task<List<SitePage>> Read(string website, int most)
    {
        string start;
        try { start = await web.StartUrl(website); }
        catch (AppError) { return []; }
        var home = await Page(start);
        // Some sites only answer on www.
        if (home is null && !new Uri(start).Host.StartsWith("www.") && Targets.Stem(new Uri(start).Host) is not null)
        {
            start = new UriBuilder(start) { Host = "www." + new Uri(start).Host }.Uri.AbsoluteUri;
            home = await Page(start);
        }
        if (home is null) return [];
        var pages = new List<SitePage> { home };
        if (most > 1)
        {
            var more = (await Sitemap(new Uri(home.Url).GetLeftPart(UriPartial.Authority), most)).Where(u => Urls.Loose(u) != Urls.Loose(home.Url)).Distinct().Take(most - 1);
            pages.AddRange((await Task.WhenAll(more.Select(Page))).OfType<SitePage>());
        }
        return pages;
    }

    /// <summary>
    /// Reads one public page with no outside service: a plain fetch, then this machine's browser when the page
    /// only fills itself in with JavaScript. Failures are sentences a person can read.
    /// </summary>
    public async Task<WebPage> Open(string address, CancellationToken stop = default)
    {
        var start = await web.StartUrl(address);
        (HttpResponseMessage Response, string Url)? found;
        string html, final;
        int status;
        try
        {
            found = await web.Follow(start, TimeSpan.FromSeconds(15));
            if (found is not var (response, url)) throw AppError.Invalid("The site redirected too many times.");
            using (response)
            {
                (status, final) = ((int)response.StatusCode, url);
                if (status is 401 or 403 or 429 or 503) throw AppError.Invalid($"The site blocked the request ({status}). It does not allow automatic reading.");
                if (status is 404 or 410) throw new AppError("NOT_FOUND", $"That page does not exist ({status}).");
                if (status >= 400) throw AppError.Invalid($"The site answered with an error ({status}).");
                var type = response.Content.Headers.ContentType?.MediaType ?? "text/html";
                var markup = type.Contains("html") || type.Contains("xml");
                if (!markup && !type.StartsWith("text/") && !type.Contains("json")) throw AppError.Invalid($"That address is a file ({type}) that can't be read. Pass a web page.");
                html = await PublicWeb.Text(response, MostHtml);
                if (!markup) html = $"<pre>{WebUtility.HtmlEncode(html)}</pre>";
            }
        }
        catch (Exception e) when (e is HttpRequestException or OperationCanceledException or IOException && !stop.IsCancellationRequested)
        {
            // A blocked private address arrives wrapped in the connection error.
            if (e.InnerException is AppError blocked) throw blocked;
            throw AppError.Invalid("The site could not be reached.");
        }
        stop.ThrowIfCancellationRequested();
        if (renderer.Available && html.Contains("<script", StringComparison.OrdinalIgnoreCase) && PageMarkdown.From(html, new Uri(final)).Length < 200
            && await renderer.Render(final) is var (drawn, _))
            return new(final, status, drawn, true);
        return new(final, status, html, false);
    }

    /// <summary>The site's robots.txt, and empty rules when it has none.</summary>
    public async Task<Robots> Rules(string origin) => new(await Fetch(origin + "/robots.txt") is var (text, _) ? text : null);

    /// <summary>Addresses listed in the sitemaps robots.txt names, or in /sitemap.xml.</summary>
    public async Task<List<string>> Listed(string origin, int enough)
    {
        var named = (await Rules(origin)).Sitemaps.Take(3).ToList();
        var pages = new List<string>();
        foreach (var file in named.Count > 0 ? named : [origin + "/sitemap.xml"])
        {
            if (pages.Count >= enough) break;
            pages.AddRange(await Sitemap(origin, enough - pages.Count, file));
        }
        return pages.Distinct().Take(enough).ToList();
    }

    async Task<(string Body, string Url)?> Fetch(string url)
    {
        try
        {
            if (await web.Follow(url, TimeSpan.FromSeconds(10)) is not { } found) return null;
            using var response = found.Response;
            return response.IsSuccessStatusCode && await PublicWeb.Text(response, 2_000_000) is { } body ? (body, found.Url) : null;
        }
        catch (Exception e) when (e is HttpRequestException or OperationCanceledException or AppError or IOException) { return null; }
    }

    async Task<SitePage?> Page(string url)
    {
        if (await Fetch(url) is not var (html, final)) return null;
        var text = WebUtility.HtmlDecode(Spaces().Replace(Markup().Replace(html, " "), " ").Trim());
        return text == "" ? null : new(final, Title().Match(html) is { Success: true } m ? WebUtility.HtmlDecode(m.Groups[1].Value.Trim()) : null, text.Length > PageLimit ? text[..PageLimit] : text);
    }

    async Task<List<string>> Sitemap(string origin, int enough, string? file = null)
    {
        List<string> Found(string xml) => Location().Matches(xml).Select(m => Uri.TryCreate(new Uri(origin), WebUtility.HtmlDecode(m.Groups[1].Value), out var u) ? u : null).Where(u => u?.GetLeftPart(UriPartial.Authority) == origin).Select(u => u!.AbsoluteUri).ToList();
        if (await Fetch(file ?? origin + "/sitemap.xml") is not var (xml, _)) return [];
        if (!Index().IsMatch(xml)) return Found(xml);
        var pages = new List<string>();
        foreach (var child in Found(xml).Take(3))
        {
            if (pages.Count >= enough) break;
            if (await Fetch(child) is var (inner, _) && !Index().IsMatch(inner)) pages.AddRange(Found(inner));
        }
        return pages;
    }
}
