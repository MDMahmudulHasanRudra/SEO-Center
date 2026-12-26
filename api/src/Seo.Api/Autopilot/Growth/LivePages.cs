using System.Text.RegularExpressions;
using AngleSharp.Html.Parser;
using Seo.Api.Core;
using Seo.Api.Crawl;

namespace Seo.Api.Autopilot.Growth;

/// <summary>A page as a visitor gets it right now.</summary>
/// <param name="Text">The visible words of the main part, without menus and footer.</param>
/// <param name="All">Every visible word on the page, footer included.</param>
public record LivePage(string Url, string Title, string Description, string H1, string Text, string All, string[] Links, string JsonLd);

public interface ILivePages
{
    /// <summary>Null when the page could not be read: that says nothing about it.</summary>
    Task<LivePage?> Get(string url, CancellationToken stop = default);
}

[Service(As = typeof(ILivePages))]
public partial class LivePages(PublicWeb web) : ILivePages
{
    [GeneratedRegex(@"\s+")] private static partial Regex Space();
    static string Flat(string? text) => Space().Replace(text ?? "", " ").Trim();

    public async Task<LivePage?> Get(string url, CancellationToken stop = default)
    {
        try
        {
            if (await web.Follow(url, TimeSpan.FromSeconds(15)) is not { } followed) return null;
            using var response = followed.Response;
            if (!response.IsSuccessStatusCode || response.Content.Headers.ContentType?.MediaType?.Contains("html") != true) return null;
            return Read(followed.Url, await PublicWeb.Text(response, 1_500_000));
        }
        catch (Exception e) when (e is HttpRequestException or IOException or OperationCanceledException or AppError) { return null; }
    }

    public static LivePage Read(string url, string html)
    {
        var doc = new HtmlParser().ParseDocument(html);
        var jsonLd = string.Join("\n", doc.QuerySelectorAll("script[type='application/ld+json']").Select(s => s.TextContent));
        foreach (var hidden in doc.QuerySelectorAll("script,style,noscript,template,svg").ToList()) hidden.Remove();
        var links = doc.QuerySelectorAll("a[href]").Select(a => Urls.Normalize(a.GetAttribute("href")!.Trim(), url)).OfType<string>().Distinct().ToArray();
        // Blocks are kept apart, or the last word of one would stick to the first of the next.
        foreach (var block in doc.QuerySelectorAll("p,div,li,br,h1,h2,h3,h4,h5,h6,td,section,article,header,footer,nav,address").ToList()) block.Parent?.InsertBefore(doc.CreateTextNode(" "), block.NextSibling);
        var all = Flat(doc.Body?.TextContent);
        var h1 = Flat(doc.QuerySelector("h1")?.TextContent);
        foreach (var around in doc.QuerySelectorAll("nav,header,footer,aside,form").ToList()) around.Remove();
        var text = Flat((doc.QuerySelector("main,article") ?? doc.Body)?.TextContent);
        return new(url, Flat(doc.QuerySelector("title")?.TextContent), Flat(doc.QuerySelector("meta[name=description i]")?.GetAttribute("content")), h1, text, all, links, jsonLd);
    }
}
