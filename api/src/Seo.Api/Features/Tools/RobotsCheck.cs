using System.ComponentModel.DataAnnotations;
using Seo.Api.Core;
using Seo.Api.Crawl;

namespace Seo.Api.Features.Tools;

public record ToolsSiteUrl([Required, StringLength(2000)] string Url);

/// <summary>Which search engines and AI bots robots.txt lets in.</summary>
public class RobotsCheck(ToolsSiteFetch fetch)
{
    /// <summary>Group: search (search engines), aiSearch, aiUser (only when a person asks) or aiTraining.</summary>
    public record Bot(string Name, string Owner, string Group, string? Note = null);

    // From each company's own crawler page, checked 2026-12-23 (Bytespider: no company page found).
    public const string CheckedOn = "2026-12-23";
    const string Ignores = "Its company says this one may not follow robots.txt.";
    public static readonly Bot[] Bots =
    [
        new("Googlebot", "Google", "search"), new("Bingbot", "Microsoft Bing", "search"), new("Applebot", "Apple", "search"), new("DuckDuckBot", "DuckDuckGo", "search"), new("YandexBot", "Yandex", "search"), new("Baiduspider", "Baidu", "search"),
        new("OAI-SearchBot", "ChatGPT search", "aiSearch"), new("Claude-SearchBot", "Claude search", "aiSearch"), new("PerplexityBot", "Perplexity", "aiSearch"), new("meta-webindexer", "Meta AI", "aiSearch"), new("MistralAI-Index", "Mistral", "aiSearch"), new("Amzn-SearchBot", "Amazon", "aiSearch"),
        new("ChatGPT-User", "ChatGPT", "aiUser", Ignores), new("Claude-User", "Claude", "aiUser"), new("Perplexity-User", "Perplexity", "aiUser", Ignores), new("meta-externalfetcher", "Meta AI", "aiUser", Ignores), new("MistralAI-User", "Mistral", "aiUser"), new("Amzn-User", "Amazon", "aiUser"),
        new("GPTBot", "OpenAI", "aiTraining"), new("ClaudeBot", "Anthropic", "aiTraining"), new("Google-Extended", "Google Gemini", "aiTraining", "A switch for AI training only. It does not change Google Search."), new("Applebot-Extended", "Apple", "aiTraining", "A switch for AI training only. It does not change Apple's search."),
        new("meta-externalagent", "Meta", "aiTraining"), new("MistralAI-Training", "Mistral", "aiTraining"), new("Amazonbot", "Amazon", "aiTraining"), new("CCBot", "Common Crawl", "aiTraining", "A public web archive that many AI models learn from."), new("Bytespider", "ByteDance", "aiTraining", "We found no company page for this one."),
    ];

    public record Verdict(bool Allowed, string? Line, int? LineNumber, string? Group);
    public record Row(string Name, string Owner, string Group, string? Note, Verdict Home, Verdict? Page);
    public record Result(string PageUrl, string RobotsUrl, int Status, string State, string Summary, string? Text, List<string> Sitemaps, List<string> Warnings, List<Row> Rows, string CheckedOn) { public bool Ok => true; }

    public static List<Row> Judge(string? text, string home, string? page) => Bots.Select(bot =>
    {
        var robots = new Robots(text, bot.Name);
        Verdict For(string url) => robots.Deciding(url) is { } rule ? new(rule.Allow, rule.Line, rule.LineNumber, robots.Group) : new(true, null, null, robots.Group);
        return new Row(bot.Name, bot.Owner, bot.Group, bot.Note, For(home), page is null ? null : For(page));
    }).ToList();

    [Rpc("tools-site/getBots")]
    public Bot[] ListBots(Ctx ctx) => Bots;

    [Rpc("tools-site/checkRobots")]
    public async Task<object> Check(Ctx ctx, ToolsSiteUrl input)
    {
        try
        {
            var url = await fetch.Start(ctx, input.Url);
            var home = ToolsSiteFetch.Origin(url) + "/";
            var got = await fetch.Get(home + "robots.txt", 500 * 1024);
            var warnings = new List<string>();
            var (state, summary, text) = got switch
            {
                { Error: { } why } => ("unreachable", $"We couldn't read robots.txt. {why}", (string?)null),
                { Status: 429 or >= 500 } => ("unavailable", $"robots.txt answered with error {got.Status}. Google may stop visiting the whole site while this lasts.", null),
                { Good: false } => ("missing", got.Status is 404 or 410 ? "There is no robots.txt file, so every bot may read everything." : $"robots.txt answered {got.Status}. Google treats that as no rules.", ""),
                _ when got.Html || got.Text.TrimStart().StartsWith('<') => ("missing", "The robots.txt address shows a web page instead of a text file, so there are no rules in it.", ""),
                _ => ("found", "We read your robots.txt file.", got.Text),
            };
            if (got.Cut) warnings.Add("The file is bigger than 500 KB. Google ignores everything after that.");
            if (got.Status is 401 or 403) warnings.Add("The site refused our request. A firewall may be blocking bots even if the rules allow them.");
            var robots = new Robots(text);
            if (state == "found" && robots.Sitemaps.Count == 0) warnings.Add("The file does not say where your sitemap is. Add a line like: Sitemap: " + home + "sitemap.xml");
            // Without an answer there is nothing to say about any bot.
            var rows = text is null ? [] : Judge(text, home, url == home ? null : url);
            return new Result(url, home + "robots.txt", got.Status, state, summary, string.IsNullOrEmpty(text) ? null : text[..Math.Min(text.Length, 20_000)], robots.Sitemaps.Take(20).ToList(), warnings, rows, CheckedOn);
        }
        catch (ToolsSiteProblem e) { return new ToolsSiteFail(e.Message); }
    }
}
