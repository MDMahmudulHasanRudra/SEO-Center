using System.ComponentModel.DataAnnotations;
using System.Text.Json.Nodes;
using Seo.Api.Core;
using Seo.Api.Providers;

namespace Seo.Api.Features;

public record RankedKeyword(string Keyword, int? Position, int? SearchVolume, double? Traffic, double? Cpc, string? Url, string? RelativeUrl, int? KeywordDifficulty);
public record RankedPage(string Page, string? RelativePath, int? OrganicTraffic, int? Keywords);

/// <summary>What any website ranks for on Google.</summary>
public class DomainResearch(DataForSeo api, Cache cache, Activation activation)
{
    static readonly TimeSpan Keep = TimeSpan.FromHours(12);
    public record Ask([Required, MaxLength(2048)] string Domain, string? Scope = null, int? LocationCode = null, string? LanguageCode = null);
    public record FilterInput(string? Include, string? Exclude, double? MinTraffic, double? MaxTraffic, double? MinVol, double? MaxVol, double? MinCpc, double? MaxCpc, double? MinKd, double? MaxKd, double? MinRank, double? MaxRank);
    public record KeywordsAsk([Required, MaxLength(2048)] string Domain, string? Scope = null, int? LocationCode = null, string? LanguageCode = null, [Range(1, 100_000)] int Page = 1, [AllowedValues(50, 100, 200)] int PageSize = 50,
        [AllowedValues("rank", "traffic", "volume", "score", "cpc")] string SortMode = "traffic", [AllowedValues("asc", "desc")] string SortOrder = "desc", FilterInput? Filters = null, string? Search = null);
    public record PagesAsk([Required, MaxLength(2048)] string Domain, string? Scope = null, int? LocationCode = null, string? LanguageCode = null, [Range(1, 100_000)] int Page = 1, [AllowedValues(50, 100, 200)] int PageSize = 50,
        [AllowedValues("traffic", "keywords")] string SortMode = "traffic", [AllowedValues("asc", "desc")] string SortOrder = "desc", FilterInput? Filters = null, string? Search = null);

    public record Overview(string Domain, int? OrganicTraffic, int? OrganicKeywords, bool HasData, string FetchedAt, string Scope, string DisplayTarget);
    public record KeywordsPage(string Domain, int Page, int PageSize, int? TotalCount, bool HasMore, List<RankedKeyword> Keywords, string FetchedAt);
    public record PagesPage(string Domain, int Page, int PageSize, int? TotalCount, bool HasMore, List<RankedPage> Pages, string FetchedAt);

    const string Item = "ranked_serp_element.serp_item.";
    static (int Location, string Language) Market(Ctx ctx, int? location, string? language) => Markets.Resolve(location, language, ctx.Project.LocationCode, ctx.Project.LanguageCode);
    public static bool HasMore(int offset, int got, int? total, int size) => got >= size && (total is null || offset + got < total);
    static int? Round(JsonNode? n) => n.Number() is { } v ? (int)Math.Round(v) : null;
    public static string? RelativePath(string? url) => Uri.TryCreate(url, UriKind.Absolute, out var u) ? u.PathAndQuery : null;

    /// <summary>Limits ranked keywords to the chosen host, folder or page.</summary>
    public static Filters KeywordScope(Target t)
    {
        var filters = new Filters();
        if (t.Scope == "subdomains") return filters;
        filters.Add([Item + "domain", "in", new[] { t.Host, "www." + t.Host }]);
        var (path, like, field) = (t.Path == "" ? "/" : t.Path, Filters.EscapeLike(t.Path == "" ? "/" : t.Path), Item + "relative_url");
        return t.Scope switch
        {
            "subfolder" => filters.Any([field, "=", path], [field, "like", like + "/%"], [field, "like", like + "?%"]),
            "exact_url" => filters.Any([field, "in", new[] { path, path + "/" }], [field, "like", like + "?%"], [field, "like", like + "/?%"]),
            _ => filters,
        };
    }

    static Filters PageScope(Target t)
    {
        const string field = "page_address";
        var hosts = new[] { t.Host, "www." + t.Host }.Select(Filters.EscapeLike);
        var path = Filters.EscapeLike(t.Path == "" ? "/" : t.Path);
        return t.Scope switch
        {
            "domain" => new Filters().Any(hosts.Select(h => new object[] { field, "like", $"%://{h}/%" }).ToArray()),
            "subfolder" => new Filters().InFolder(field, t),
            "exact_url" => new Filters().Any(hosts.SelectMany(h => new[] { "", "/" }.Select(end => new object[] { field, "like", $"%://{h}{path}{end}" })).ToArray()),
            _ => new(),
        };
    }

    [Rpc("domain/getDomainOverview")]
    public async Task<Overview> GetOverview(Ctx ctx, Ask input)
    {
        var target = Targets.Parse(input.Domain, input.Scope);
        var market = Market(ctx, input.LocationCode, input.LanguageCode);
        var key = Cache.Key("domain:overview", new { ctx.OrganizationId, target.Host, market.Location, market.Language });
        var found = await cache.Get<Overview>(key);
        if (found is null)
        {
            var organic = DataForSeo.Items(await api.Result("/v3/dataforseo_labs/google/domain_rank_overview/live", new { target = target.Host, location_code = market.Location, language_code = market.Language, limit = 1 }, true)).FirstOrDefault()?["metrics"]?["organic"];
            var count = Round(organic?["count"]);
            found = new(target.Host, Round(organic?["etv"]), count, count > 0, Clock.NowIso(), "", "");
            if (found.HasData) await cache.Set(key, found, Keep);
        }
        await activation.Research(ctx.ProjectId, "competitor");
        return found with { Scope = target.Scope, DisplayTarget = target.Display };
    }

    public async Task<(List<RankedKeyword> Rows, int Got, int? Total)> Ranked(Target target, (int Location, string Language) market, int limit, int offset, string order, object[]? filters)
    {
        var result = await api.Result("/v3/dataforseo_labs/google/ranked_keywords/live", new { target = target.Host, location_code = market.Location, language_code = market.Language, limit, offset, order_by = new[] { order }, filters, item_types = new[] { "organic" } }, true);
        var items = DataForSeo.Items(result).ToList();
        return (items.Select(Map).OfType<RankedKeyword>().ToList(), items.Count, result?["total_count"].Int());
    }

    static RankedKeyword? Map(JsonNode item)
    {
        var (data, element) = (item["keyword_data"], item["ranked_serp_element"]);
        var (info, serp) = (data?["keyword_info"], element?["serp_item"] ?? element);
        if ((data?["keyword"] ?? item["keyword"]).Text() is not { Length: > 0 } keyword) return null;
        var url = serp?["url"].Text();
        return new(keyword, Round(serp?["rank_absolute"]), Round(info?["search_volume"]), serp?["etv"].Number(), info?["cpc"].Number(), url, serp?["relative_url"].Text() ?? RelativePath(url), Round(data?["keyword_properties"]?["keyword_difficulty"] ?? info?["keyword_difficulty"]));
    }

    [Rpc("domain/getDomainKeywordSuggestions")]
    public async Task<object> Suggestions(Ctx ctx, Ask input)
    {
        var target = Targets.Parse(input.Domain, input.Scope);
        var market = Market(ctx, input.LocationCode, input.LanguageCode);
        var rows = await TopKeywords(target, market);
        return rows.Select(r => new { r.Keyword, r.Position, r.SearchVolume, r.Traffic, r.Cpc, r.KeywordDifficulty });
    }

    /// <summary>The hundred keywords that bring a site the most visits.</summary>
    public async Task<List<RankedKeyword>> TopKeywords(Target target, (int Location, string Language) market)
    {
        var key = Cache.Key("domain:top-keywords", new { target.Host, target.Scope, target.Path, market.Location, market.Language });
        if (await cache.Get<List<RankedKeyword>>(key) is { Count: > 0 } hit) return hit;
        var rows = (await Ranked(target, market, 100, 0, Item + "etv,desc", KeywordScope(target).Build())).Rows;
        if (rows.Count > 0) await cache.Set(key, rows, Keep);
        return rows;
    }

    [Rpc("domain/getDomainKeywordsPage")]
    public Task<KeywordsPage> GetKeywords(Ctx ctx, KeywordsAsk input)
    {
        var target = Targets.Parse(input.Domain, input.Scope);
        var market = Market(ctx, input.LocationCode, input.LanguageCode);
        var f = input.Filters;
        const string info = "keyword_data.keyword_info.";
        var filters = KeywordScope(target).IncludeAll("keyword_data.keyword", f?.Include).Exclude("keyword_data.keyword", f?.Exclude).Range(info + "search_volume", f?.MinVol, f?.MaxVol).Range(Item + "etv", f?.MinTraffic, f?.MaxTraffic)
            .Range(info + "cpc", f?.MinCpc, f?.MaxCpc).Range("keyword_data.keyword_properties.keyword_difficulty", f?.MinKd, f?.MaxKd).Range(Item + "rank_absolute", f?.MinRank, f?.MaxRank);
        if (input.Search?.Trim() is { Length: > 0 } text) filters.Any(["keyword_data.keyword", "ilike", $"%{Filters.EscapeLike(text)}%"], [Item + "url", "ilike", $"%{Filters.EscapeLike(text)}%"]);
        var built = filters.Build();
        var sort = input.SortMode switch { "rank" => Item + "rank_absolute", "volume" => info + "search_volume", "score" => "keyword_data.keyword_properties.keyword_difficulty", "cpc" => info + "cpc", _ => Item + "etv" };
        return cache.GetOrSet(Cache.Key("domain:keywords-page", new { target.Host, market.Location, market.Language, input.Page, input.PageSize, sort, input.SortOrder, built }), Keep, async () =>
        {
            var offset = (input.Page - 1) * input.PageSize;
            var (rows, got, total) = await Ranked(target, market, input.PageSize, offset, $"{sort},{input.SortOrder}", built);
            return new KeywordsPage(target.Host, input.Page, input.PageSize, total, HasMore(offset, got, total, input.PageSize), rows, Clock.NowIso());
        });
    }

    [Rpc("domain/getDomainPagesPage")]
    public Task<PagesPage> GetPages(Ctx ctx, PagesAsk input)
    {
        var target = Targets.Parse(input.Domain, input.Scope);
        var market = Market(ctx, input.LocationCode, input.LanguageCode);
        var f = input.Filters;
        var filters = PageScope(target).IncludeAll("page_address", f?.Include).Exclude("page_address", f?.Exclude).Range("metrics.organic.etv", f?.MinTraffic, f?.MaxTraffic).Range("metrics.organic.count", f?.MinVol, f?.MaxVol);
        if (input.Search?.Trim() is { Length: > 0 } text) filters.Is("page_address", "ilike", $"%{Filters.EscapeLike(text)}%");
        var built = filters.Build();
        var order = $"metrics.organic.{(input.SortMode == "keywords" ? "count" : "etv")},{input.SortOrder}";
        return cache.GetOrSet(Cache.Key("domain:pages-page", new { target.Host, market.Location, market.Language, input.Page, input.PageSize, order, built }), Keep, async () =>
        {
            var offset = (input.Page - 1) * input.PageSize;
            var result = await api.Result("/v3/dataforseo_labs/google/relevant_pages/live", new { target = target.Host, location_code = market.Location, language_code = market.Language, limit = input.PageSize, offset, order_by = new[] { order }, filters = built }, true);
            var items = DataForSeo.Items(result).ToList();
            var rows = items.Where(i => i["page_address"].Text() is not null).Select(i => new RankedPage(i["page_address"].Text()!, RelativePath(i["page_address"].Text()), Round(i["metrics"]?["organic"]?["etv"]), Round(i["metrics"]?["organic"]?["count"]))).ToList();
            var total = result?["total_count"].Int();
            return new PagesPage(target.Host, input.Page, input.PageSize, total, HasMore(offset, items.Count, total, input.PageSize), rows, Clock.NowIso());
        });
    }
}
