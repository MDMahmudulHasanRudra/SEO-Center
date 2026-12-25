using System.Text;
using System.Text.Json.Nodes;
using System.Text.RegularExpressions;
using Microsoft.EntityFrameworkCore;
using Seo.Api.Core;
using Seo.Api.Data;

namespace Seo.Api.Providers;

public record MonthVolume(int Year, int Month, int SearchVolume);
public record KeywordRow(string Keyword, int? SearchVolume, IReadOnlyList<MonthVolume> Trend, double? Cpc, double? Competition, int? KeywordDifficulty, string Intent)
{
    [System.Text.Json.Serialization.JsonIgnore] public string? CompetitionLevel { get; init; }
}
public record SerpLocation(int LocationCode, string LocationName, string LocationType, string DisplayLabel);

/// <summary>Search volume, cost per click, difficulty and related searches.</summary>
public partial class KeywordData(DataForSeo api, Cache cache, SeoDb db)
{
    [GeneratedRegex(@"[\uFF01-\uFF09\uFF0B-\uFF5E\uFF61-\uFF9F]+")] private static partial Regex FullWidth();
    [GeneratedRegex(@"\s{2,}")] private static partial Regex Spaces();
    [GeneratedRegex(@"[!@%,*(){}<>|^~;=?`]|[\u2600-\u27BF]|[\uD83C-\uD83E][\uDC00-\uDFFF]")] private static partial Regex AdsRefuses();

    public static string Normalize(string text) => Spaces()
        .Replace(FullWidth().Replace(text, m => m.Value.Normalize(NormalizationForm.FormKC)).Normalize(NormalizationForm.FormC), " ")
        .Trim().Replace("İ", "i").ToLowerInvariant();

    public static string Intent(string? raw) => raw?.ToLowerInvariant() switch
    {
        null => "unknown",
        var v when v.Contains("inform") => "informational",
        var v when v.Contains("commerc") => "commercial",
        var v when v.Contains("transact") => "transactional",
        var v when v.Contains("navig") => "navigational",
        _ => "unknown",
    };

    static List<MonthVolume> Months(JsonNode? list) =>
        list.List().Select(m => new MonthVolume(m["year"].Int() ?? 0, m["month"].Int() ?? 0, m["search_volume"].Int() ?? 0)).ToList();

    static KeywordRow? FromLabs(JsonNode? item)
    {
        if (item?["keyword"].Text() is not { Length: > 0 } keyword) return null;
        var info = item["keyword_info"];
        var volume = item["keyword_info_normalized_with_clickstream"]?["search_volume"].Int() is > 0 ? item["keyword_info_normalized_with_clickstream"] : info;
        return new(Normalize(keyword), volume?["search_volume"].Int(), Months(volume?["monthly_searches"]), info?["cpc"].Number(), info?["competition"].Number(),
            item["keyword_properties"]?["keyword_difficulty"].Int(), Intent(item["search_intent_info"]?["main_intent"].Text()))
        { CompetitionLevel = info?["competition_level"].Text() };
    }

    static KeywordRow? FromAds(JsonNode? item) => item?["keyword"].Text() is not { Length: > 0 } keyword ? null :
        new(Normalize(keyword), item["search_volume"].Int(), Months(item["monthly_searches"]), item["cpc"].Number(), item["competition_index"].Number() / 100, null, "unknown")
        { CompetitionLevel = item["competition"].Text() };

    static List<KeywordRow> Unique(IEnumerable<KeywordRow?> rows) => rows.OfType<KeywordRow>().DistinctBy(r => r.Keyword).ToList();

    public async Task<List<KeywordRow>> Find(string source, string seed, int location, string language, int limit, bool clickstream, bool group, object[]? filters = null)
    {
        const string labs = "/v3/dataforseo_labs/google/";
        var shared = new Dictionary<string, object?>
        {
            ["location_code"] = location, ["language_code"] = language, ["limit"] = limit, ["include_clickstream_data"] = clickstream,
            ["include_serp_info"] = false, ["ignore_synonyms"] = !group,
        };
        if (source == "related")
        {
            var related = await api.Result(labs + "related_keywords/live", new Dictionary<string, object?>(shared) { ["keyword"] = seed, ["depth"] = 3 });
            return Unique(DataForSeo.Items(related).Select(i => FromLabs(i["keyword_data"])));
        }
        if (source == "ideas")
        {
            var ideas = await api.Result(labs + "keyword_ideas/live", new Dictionary<string, object?>(shared) { ["keywords"] = new[] { seed }, ["closely_variants"] = false });
            return Unique(DataForSeo.Items(ideas).Select(FromLabs));
        }
        var ask = new Dictionary<string, object?>(shared) { ["keyword"] = seed, ["include_seed_keyword"] = filters is null, ["exact_match"] = false };
        if (filters is not null) ask["filters"] = filters;
        var found = await api.Result(labs + "keyword_suggestions/live", ask);
        return Unique(DataForSeo.Items(found).Prepend(found?["seed_keyword_data"]!).Select(FromLabs)).Take(limit).ToList();
    }

    public async Task<List<KeywordRow>> AdsIdeas(string seed, int location, string language, int limit)
    {
        var task = await api.Ask("/v3/keywords_data/google_ads/keywords_for_keywords/live",
            new { keywords = new[] { seed }, location_code = location, language_code = AdsLanguage(language), sort_by = "search_volume" });
        return Unique(task["result"].List().Take(limit).Select(FromAds));
    }

    static readonly HashSet<string> AdsLanguages = [.. "ar bn bg ca zh_CN zh_TW hr cs da nl en et fa fi fr de el iw hi hu is id it ja ko lv lt ms no pl pt ro ru sr sk sl es sv tl ta te th tr uk ur vi".Split(' ')];
    static string? AdsLanguage(string code)
    {
        code = code switch { "nb" => "no", "he" => "iw", "zh-CN" => "zh_CN", "zh-TW" => "zh_TW", _ => code };
        return AdsLanguages.Contains(code) ? code : null;
    }

    // Google Ads rejects the whole batch when one phrase breaks these limits.
    static bool AdsAccepts(string keyword) => keyword.Length <= 80 && keyword.Split(' ', StringSplitOptions.RemoveEmptyEntries).Length <= 10 && !AdsRefuses().IsMatch(keyword);

    public async Task<List<KeywordRow>> AdsVolume(IReadOnlyCollection<string> keywords, int location, string language, string? place)
    {
        var accepted = keywords.Where(AdsAccepts).ToArray();
        if (accepted.Length == 0) return [];
        var task = await api.Ask("/v3/keywords_data/google_ads/search_volume/live", new
        {
            keywords = accepted, location_name = place, location_code = place is null ? location : (int?)null, language_code = AdsLanguage(language),
        });
        return Unique(task["result"].List().Select(FromAds));
    }

    /// <summary>Numbers for a known list. A place name swaps volume and cost for that place's, keeping national difficulty and intent.</summary>
    public async Task<List<KeywordRow>> Metrics(IReadOnlyCollection<string> keywords, int location, string language, string? place = null, bool clickstream = false)
    {
        var rows = new List<KeywordRow>();
        foreach (var batch in keywords.Chunk(700))
        {
            if (Markets.UsesGoogleAds(location)) { rows.AddRange(await AdsVolume(batch, location, language, place)); continue; }
            var national = api.Result("/v3/dataforseo_labs/google/keyword_overview/live",
                new { keywords = batch, location_code = location, language_code = language, include_clickstream_data = clickstream && place is null });
            if (place is null) { rows.AddRange(Unique(DataForSeo.Items(await national).Select(FromLabs))); continue; }
            var localRows = AdsVolume(batch, location, language, place);
            await Task.WhenAll(national, localRows);
            var labs = Unique(DataForSeo.Items(national.Result).Select(FromLabs)).ToDictionary(r => r.Keyword);
            var local = localRows.Result.ToDictionary(r => r.Keyword);
            rows.AddRange(batch.Select(Normalize).Distinct().Select(k => (local.GetValueOrDefault(k) ?? new(k, null, [], null, null, null, "unknown")) with
            {
                KeywordDifficulty = labs.GetValueOrDefault(k)?.KeywordDifficulty, Intent = labs.GetValueOrDefault(k)?.Intent ?? "unknown",
            }));
        }
        return rows;
    }

    /// <summary>Remembers numbers for the project. A newer number replaces an older one; a blank never does.</summary>
    public async Task Store(string projectId, int location, string language, IEnumerable<KeywordRow> rows)
    {
        var at = Clock.NowIso();
        foreach (var batch in rows.GroupBy(r => r.Keyword).Select(g => g.Last()).Chunk(500))
            await db.Database.ExecuteSqlAsync($"""
                insert into keyword_metrics (project_id, keyword, location_code, language_code, search_volume, cpc, competition, keyword_difficulty, intent, monthly_searches, fetched_at)
                select {projectId}, k, {location}, {language}, v, c, p, d, i, m, {at}
                from unnest({batch.Select(r => r.Keyword).ToArray()}, {batch.Select(r => r.SearchVolume).ToArray()}, {batch.Select(r => (float?)r.Cpc).ToArray()},
                  {batch.Select(r => (float?)r.Competition).ToArray()}, {batch.Select(r => r.KeywordDifficulty).ToArray()}, {batch.Select(r => r.Intent).ToArray()},
                  {batch.Select(r => Json.Write(r.Trend)).ToArray()}) as t(k, v, c, p, d, i, m)
                on conflict (project_id, keyword, location_code, language_code) do update set
                  search_volume = coalesce(excluded.search_volume, keyword_metrics.search_volume), cpc = coalesce(excluded.cpc, keyword_metrics.cpc),
                  competition = coalesce(excluded.competition, keyword_metrics.competition), keyword_difficulty = coalesce(excluded.keyword_difficulty, keyword_metrics.keyword_difficulty),
                  intent = case when excluded.intent = 'unknown' then coalesce(keyword_metrics.intent, excluded.intent) else excluded.intent end,
                  monthly_searches = case when excluded.monthly_searches = '[]' then coalesce(keyword_metrics.monthly_searches, excluded.monthly_searches) else excluded.monthly_searches end,
                  fetched_at = case when coalesce(excluded.search_volume, excluded.keyword_difficulty) is null and excluded.cpc is null and excluded.competition is null
                    then keyword_metrics.fetched_at else excluded.fetched_at end
                """);
    }

    static readonly HashSet<string> PlaceTypes = ["City", "County", "Municipality", "DMA Region", "Region"];
    public static string PlaceLabel(string name) => string.Join(", ", name.Split(',').Select(p => p.Trim()));

    public Task<List<SerpLocation>> Places(string country) => cache.GetOrSet(Cache.Key("serp-locations", country.ToLowerInvariant()), TimeSpan.FromDays(30), async () =>
        (await api.GetTask($"/v3/serp/google/locations/{Uri.EscapeDataString(country.ToLowerInvariant())}"))["result"].List()
            .Where(i => i["location_code"].Int() is not null && i["location_name"].Text() is not null && PlaceTypes.Contains(i["location_type"].Text() ?? ""))
            .Select(i => new SerpLocation(i["location_code"].Int()!.Value, i["location_name"].Text()!, i["location_type"].Text()!, PlaceLabel(i["location_name"].Text()!)))
            .ToList());

    // The country list says UK because it reads better; the provider wants the ISO code.
    public static string Iso(int location) => Markets.Locations.GetValueOrDefault(location)?.ShortLabel is { } code and not "UK" ? code.ToLowerInvariant() : "gb";

    public async Task RequirePlace(int location, string place)
    {
        var country = Markets.Locations.GetValueOrDefault(location) ?? throw AppError.Invalid("Unsupported DataForSEO location code");
        if (!(await Places(Iso(location))).Any(l => l.LocationName == place))
            throw new AppError("UNKNOWN_LOCATION", $"\"{PlaceLabel(place)}\" is not a city, county, or region we can find in {country.Label}.");
    }
}
