using System.ComponentModel.DataAnnotations;
using System.Text.RegularExpressions;
using Seo.Api.Core;
using Seo.Api.Providers;

namespace Seo.Api.Features;

public record SerpItem(int Rank, string Title, string Url, string Domain, string Description, double? Etv, double? EstimatedPaidTrafficCost, int? ReferringDomains, int? Backlinks, bool IsNew = false, int? RankChange = null);
public record SerpAnalysis(string RequestedKeyword, List<SerpItem> Items, int Depth, string? Reason);
public record ResearchResult(List<KeywordRow> Rows, string Source, bool UsedFallback, bool Partial = false);

/// <summary>Finds keywords and shows who ranks for them.</summary>
public partial class Keywords(KeywordData data, DataForSeo api, Cache cache, Activation activation, ILogger<Keywords> log)
{
    public record ResearchInput([Required, MinLength(1), MaxLength(200)] string[] Keywords, int? LocationCode, string? LanguageCode, [MaxLength(200)] string? LocationName,
        [AllowedValues(150, 300, 500)] int ResultLimit = 150, [AllowedValues("auto", "related", "suggestions", "ideas")] string Mode = "auto",
        bool Clickstream = false, bool GroupKeywords = false, bool Progressive = false, string? CachedScope = null);
    public record SerpInput([Required] string Keyword, int? LocationCode, string? LanguageCode, [MaxLength(200)] string? LocationName, [Range(10, 100)] int Depth = 10);

    [Rpc("keywords/researchKeywords")]
    public async Task<object> ResearchForPage(Ctx ctx, ResearchInput input)
    {
        if (!input.Progressive) return await Research(ctx, input);
        var market = Markets.Resolve(input.LocationCode, input.LanguageCode, ctx.Project.LocationCode, ctx.Project.LanguageCode);
        // The page keeps results per scope and only asks again when the question changed.
        var scope = Cache.Key("keyword-browser", new { ctx.UserId, ctx.ProjectId, market.Location, market.Language, input = input with { CachedScope = null, Progressive = false } });
        var rankingMarket = new
        {
            LocationCode = market.Location, LanguageCode = market.Language,
            Scope = Cache.Key("keyword-browser", new { ctx.UserId, ctx.ProjectId, market.Location, market.Language, input.LocationName }),
        };
        if (input.CachedScope == scope) return new { Reuse = true, RankingMarket = rankingMarket };
        return new { Scope = scope, RankingMarket = rankingMarket, Result = await Research(ctx, input) };
    }

    public async Task<ResearchResult> Research(Ctx ctx, ResearchInput input)
    {
        var seed = input.Keywords.Select(KeywordData.Normalize).FirstOrDefault(k => k != "") ?? throw AppError.Invalid("Enter a keyword.");
        var (location, language) = Markets.Resolve(input.LocationCode, input.LanguageCode, ctx.Project.LocationCode, ctx.Project.LanguageCode);
        var wildcard = seed.Contains('*');
        var ads = Markets.UsesGoogleAds(location);
        if (wildcard && Anchor(seed) == "") throw AppError.Invalid("Add at least one word besides *, like best * for dogs.");
        if (wildcard && ads) throw AppError.Invalid("Wildcard search isn't available for this country.");
        var place = string.IsNullOrWhiteSpace(input.LocationName) ? null : input.LocationName.Trim();
        if (place is not null) await data.RequirePlace(location, place);

        var mode = ads ? "auto" : wildcard ? "suggestions" : input.Mode;
        var ask = new Question(seed, location, language, input.ResultLimit, !ads && place is null && input.Clickstream, !ads && input.GroupKeywords);
        await activation.Research(ctx.ProjectId, "keywords");
        var key = Cache.Key("kw:research", new { v = 1, ctx.ProjectId, ask, mode, place });
        if (await cache.Get<ResearchResult>(key) is { Rows.Count: > 0 } hit) return hit;

        var result = wildcard ? new ResearchResult(await data.Find("suggestions", Anchor(seed), location, language, input.ResultLimit, ask.Clickstream, ask.Group, WildcardFilter(seed)), "suggestions", false)
            : ads ? new(await data.AdsIdeas(seed, location, language, input.ResultLimit), "google_ads", false)
            : mode != "auto" ? new(await Find(ask, mode), mode, false)
            : await Blend(ask);
        await data.Store(ctx.ProjectId, location, language, result.Rows);
        if (place is not null) result = result with { Rows = await Localize(result.Rows, location, language, place) };
        await cache.Set(key, result, TimeSpan.FromDays(1));
        return result;
    }

    record Question(string Seed, int Location, string Language, int Limit, bool Clickstream, bool Group);
    Task<List<KeywordRow>> Find(Question q, string source, int? limit = null) => data.Find(source, q.Seed, q.Location, q.Language, limit ?? q.Limit, q.Clickstream, q.Group);

    async Task<ResearchResult> Blend(Question q)
    {
        var half = (q.Limit + 1) / 2;
        var suggestions = Find(q, "suggestions", half);
        var ideas = Find(q, "ideas", half);
        try { await Task.WhenAll(suggestions, ideas); }
        catch (AppError e) when (e.Code == "UPSTREAM_UNAVAILABLE" && (Rows(suggestions) ?? Rows(ideas)) is not null)
        {
            // Half an answer now is better than none, as long as the page says it's partial.
            log.LogWarning("One keyword source failed: {Message}", e.Message);
            return new((Rows(suggestions) ?? Rows(ideas))!, Rows(suggestions) is null ? "ideas" : "suggestions", false, true);
        }
        var blended = Interleave(suggestions.Result, ideas.Result, q.Limit);
        if (blended.Count(r => r.Keyword != q.Seed) >= 5) return new(blended, "blended", false);
        return new(Interleave(blended, await Find(q, "related"), q.Limit), "blended", true);

        static List<KeywordRow>? Rows(Task<List<KeywordRow>> task) => task.IsCompletedSuccessfully && task.Result.Count > 0 ? task.Result : null;
    }

    public static List<KeywordRow> Interleave(List<KeywordRow> first, List<KeywordRow> second, int limit) =>
        Enumerable.Range(0, Math.Max(first.Count, second.Count)).SelectMany(i => first.Skip(i).Take(1).Concat(second.Skip(i).Take(1)))
            .DistinctBy(r => r.Keyword).Take(limit).ToList();

    async Task<List<KeywordRow>> Localize(List<KeywordRow> rows, int location, string language, string place)
    {
        var local = (await data.AdsVolume(rows.Select(r => r.Keyword).ToList(), location, language, place)).ToDictionary(r => r.Keyword);
        return rows.Select(r => local.GetValueOrDefault(r.Keyword) is var l && l is null
            ? r with { SearchVolume = null, Trend = [], Cpc = null, Competition = null }
            : r with { SearchVolume = l.SearchVolume, Trend = l.Trend, Cpc = l.Cpc, Competition = l.Competition }).ToList();
    }

    [GeneratedRegex(@"\*+")] private static partial Regex Stars();
    public static string Anchor(string seed) => seed.Split('*').Select(p => p.Trim()).MaxBy(p => p.Length) ?? "";
    static object[] WildcardFilter(string seed)
    {
        var pattern = string.Join('%', Stars().Replace(seed, "*").Split('*').Select(Filters.EscapeLike));
        string[] places = [pattern, $"{pattern} %", $"% {pattern}", $"% {pattern} %"];
        return Filters.Join("or", places.Select(p => new object[] { "keyword", "like", p }));
    }

    [Rpc("keywords/getSerpAnalysis")]
    public async Task<SerpAnalysis> Serp(Ctx ctx, SerpInput input)
    {
        var keyword = KeywordData.Normalize(input.Keyword);
        var (location, language) = Markets.Resolve(input.LocationCode, input.LanguageCode, ctx.Project.LocationCode, ctx.Project.LanguageCode);
        if (input.LocationName is { } place) await data.RequirePlace(location, place);
        var key = Cache.Key("serp:analysis", new { ctx.ProjectId, keyword, location, language, input.LocationName });
        if (await cache.Get<SerpAnalysis>(key) is { } hit && hit.Depth >= input.Depth) return hit;
        var found = await api.Result("/v3/serp/google/organic/live/advanced", new
        {
            keyword, location_name = input.LocationName, location_code = input.LocationName is null ? location : (int?)null,
            language_code = language, device = "desktop", os = "windows", depth = input.Depth,
        }, emptyIsFine: true);
        var items = DataForSeo.Items(found).Where(i => i["type"].Text() == "organic").Select((i, n) => new SerpItem(n + 1, i["title"].Text() ?? "", i["url"].Text() ?? "",
            i["domain"].Text() ?? "", i["description"].Text() ?? "", i["etv"].Number(), i["estimated_paid_traffic_cost"].Number(),
            i["backlinks_info"]?["referring_domains"].Int(), i["backlinks_info"]?["backlinks"].Int())).ToList();
        var result = new SerpAnalysis(keyword, items, input.Depth, items.Count == 0 ? "no_organic_results" : null);
        if (items.Count > 0) await cache.Set(key, result, TimeSpan.FromHours(12));
        return result;
    }
}
