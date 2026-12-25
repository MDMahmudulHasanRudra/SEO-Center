using System.Text.Json;
using System.Text.Json.Nodes;
using Seo.Api.Core;
using Seo.Api.Features;
using Seo.Api.Jobs;
using Seo.Api.Providers;

namespace Seo.Api.Mcp;

/// <summary>Reading DataForSEO the way the tools need it.</summary>
static class Reads
{
    public static JsonNode? At(JsonNode? node, string path) { foreach (var part in path.Split('.')) { if (node is not JsonObject o) return null; node = o[part]; } return node; }
    /// <summary>Only the named fields, leaving out the ones the provider didn't send.</summary>
    public static JsonObject Pick(JsonNode? row, params string[] fields) => new(fields.Where(f => (row as JsonObject)?.ContainsKey(f) == true).Select(f => KeyValuePair.Create(f, row![f]?.DeepClone())));

    /// <summary>Queues one search and returns its id. A refusal says why.</summary>
    public static async Task<string> Queue(this DataForSeo api, string path, JsonObject task)
    {
        foreach (var key in task.Where(p => p.Value is null).Select(p => p.Key).ToList()) task.Remove(key);
        var answer = DataForSeo.First((await api.Post(path, [task]))["tasks"]);
        return answer?["status_code"].Int() == 20100 && answer["id"].Text() is { } id ? id : throw new AppError(DataForSeo.InvalidField(answer?["status_message"].Text() ?? "") is null ? "UPSTREAM_UNAVAILABLE" : "VALIDATION_ERROR", answer?["status_message"].Text() ?? "The search was not accepted.");
    }

    public static async Task<DataForSeo.Queued> Wait(this DataForSeo api, string path, string id, TimeSpan longest, TimeSpan pause, CancellationToken stop)
    {
        for (var until = DateTime.UtcNow + longest; ; await Task.Delay(pause, stop))
            if (await api.Collect(path, id) is var got && (got.Status != "pending" || DateTime.UtcNow + pause > until)) return got;
    }
}

public class ResearchTools(DataForSeo api, Cache cache, KeywordData data, Keywords keywords, SavedKeywords saved, KeywordSuggestions suggestions, DomainResearch domains, Backlinks backlinks, Places places)
{
    static (int Location, string Language) Market(Call call, int? location = null, string? language = null)
    {
        var (l, g) = Markets.Resolve(location ?? call.Int("locationCode"), language ?? call.Text("languageCode"), call.Ctx.Project.LocationCode, call.Ctx.Project.LanguageCode);
        if (!Markets.Locations.ContainsKey(l)) throw AppError.Invalid($"Unsupported locationCode {l}. Google country codes are 2000 plus the ISO number, such as 2840 for the United States or 2050 for Bangladesh.");
        return (l, g);
    }
    static (int Location, string Language) LabsMarket(Call call)
    {
        // The older market.country form only ever meant the United States.
        var market = call.Has("market") && !call.Has("locationCode") && !call.Has("languageCode") ? (2840, "en") : Market(call);
        if (Markets.UsesGoogleAds(market.Item1)) throw AppError.Invalid($"Rank data isn't available for {Markets.Country(market.Item1)}. get_keyword_metrics and get_serp_results work there.");
        if (!Markets.Serves(market.Item1, market.Item2)) throw AppError.Invalid($"{Markets.Country(market.Item1)} has data in {string.Join(", ", Markets.LanguagesOf(market.Item1))}, not {market.Item2}.");
        return market;
    }

    [Tool("list_saved_keywords")]
    public async Task<object> Saved(Call call) => new Answer(await saved.List(call.Ctx, new(call.Text("search"), null, null, null, null, null, null, null, null, null, call.List("tags"), 1, call.Int("limit") ?? 100)), "/saved");
    [Tool("remove_saved_keywords")]
    public async Task<object> Remove(Call call) => new Answer(await saved.Remove(call.Ctx, new(call.List("savedKeywordIds")!)), "/saved");
    [Tool("save_keywords")]
    public async Task<object> Save(Call call) => new Answer(await saved.Save(call.Ctx, call.Checked<SavedKeywords.SaveInput>()), "/saved", $"Saved {call.List("keywords")!.Length} keywords.");

    [Tool("get_suggested_keywords")]
    public async Task<object> Suggested(Call call)
    {
        var found = JsonSerializer.SerializeToNode(await suggestions.Get(call.Ctx), Json.Options)!;
        return new Answer(new { suggestions = found["suggestions"], goalKeyword = found["goalKeyword"], searchConsoleConnected = found["searchConsoleConnected"] }, "/keywords");
    }

    record Seed(string Text, int? LocationCode, string? LanguageCode, string? LocationName);

    [Tool("research_keywords")]
    public async Task<object> Research(Call call)
    {
        var results = new List<object>();
        foreach (var item in (JsonArray)call.Args["seeds"]!)
        {
            var seed = new Seed((string)item!["seed"]!, item["locationCode"].Int(), item["languageCode"].Text(), item["locationName"].Text());
            try
            {
                var (location, language) = Market(call, seed.LocationCode, seed.LanguageCode);
                var found = await keywords.Research(call.Ctx, new([seed.Text], location, language, seed.LocationName, call.Int("resultLimit") ?? 150, Clickstream: call.Flag("includeClickstreamData") ?? false, GroupKeywords: call.Flag("groupKeywords") ?? false));
                results.Add(new { seed = seed.Text, ok = true, seed.LocationName, locationCode = location, languageCode = language, rowCount = found.Rows.Count, found.Source, found.UsedFallback, found.Partial, rows = found.Rows.Select(Row) });
            }
            catch (AppError e) when (((JsonArray)call.Args["seeds"]!).Count > 1) { results.Add(new { seed = seed.Text, ok = false, seed.LocationName, rowCount = 0, error = e.Message }); }
        }
        return new Answer(new { results }, "/keywords");
    }
    static object Row(KeywordRow r) => new { r.Keyword, r.SearchVolume, r.KeywordDifficulty, r.Cpc, r.Competition, r.Intent };

    [Tool("get_keyword_metrics")]
    public async Task<object> Metrics(Call call)
    {
        var (location, language) = Market(call);
        if (!Markets.Serves(location, language)) throw AppError.Invalid($"{Markets.Country(location)} has keyword data in {string.Join(", ", Markets.LanguagesOf(location))}, not {language}.");
        var place = call.Text("locationName");
        if (place is not null) await data.RequirePlace(location, place);
        var asked = call.List("keywords")!.Select(KeywordData.Normalize).Where(k => k != "").Distinct().ToList();
        var found = await data.Metrics(asked, location, language, place, call.Flag("includeClickstreamData") ?? false);
        var trends = call.Flag("includeMonthlyTrends") != false;
        double Value(KeywordRow r) => call.Text("sortBy") switch { "keyword_difficulty" => r.KeywordDifficulty, "cpc" => r.Cpc, "competition" => r.Competition, _ => r.SearchVolume } ?? 0;
        var missing = asked.Count - found.Count(r => r.SearchVolume is not null);
        return new Answer(new { locationName = place, keywords = found.OrderByDescending(Value).Select(r => new { r.Keyword, search_volume = r.SearchVolume, keyword_difficulty = r.KeywordDifficulty, main_intent = r.Intent, r.Cpc, r.Competition, competition_level = r.CompetitionLevel, monthly_searches = trends ? r.Trend : null }) }, "/keywords",
            missing > 0 ? $"{missing} of the keywords returned no search volume, usually because it is too low to measure." : null);
    }

    static string? Scope(Call call, string key) => call.Text("scope") ?? (call.Flag("includeSubdomains") is { } sub ? Targets.Parse(call.Need(key)).Path != "" ? "exact_url" : sub ? "subdomains" : "domain" : null);

    [Tool("get_domain_overview")]
    public async Task<object> Domain(Call call) => new Answer(await domains.GetOverview(call.Ctx, new(call.Need("domain"), Scope(call, "domain"), call.Int("locationCode"), call.Text("languageCode"))), $"/domain?domain={Uri.EscapeDataString(call.Need("domain"))}");
    [Tool("get_domain_keyword_suggestions")]
    public async Task<object> DomainKeywords(Call call) => new Answer(new { keywords = await domains.Suggestions(call.Ctx, new(call.Need("domain"), call.Text("scope"), call.Int("locationCode"), call.Text("languageCode"))) }, $"/domain?domain={Uri.EscapeDataString(call.Need("domain"))}");

    static string? LinkScope(Call call) => call.Text("scope") is "page" ? "exact_url" : call.Text("scope");

    [Tool("get_backlinks_overview")]
    public async Task<object> Links(Call call)
    {
        var (target, scope, hide) = (call.Need("target"), LinkScope(call), call.Flag("hideSpam") ?? true);
        var overview = await backlinks.GetOverview(call.Ctx, new(target, scope));
        var rows = await backlinks.GetRows(call.Ctx, new(target, scope, HideSpam: hide));
        var from = overview.Scope == "subfolder" ? null : await backlinks.GetDomains(call.Ctx, new(target, scope, HideSpam: hide));
        return new Answer(new { overview, backlinks = rows, referringDomains = from }, $"/backlinks?target={Uri.EscapeDataString(target)}");
    }
    [Tool("get_backlinks_profile")]
    public async Task<object> LinkRows(Call call)
    {
        call.Args["scope"] = LinkScope(call);
        var input = call.Checked<Backlinks.RowsAsk>();
        return new Answer(await backlinks.GetRows(call.Ctx, input), $"/backlinks?target={Uri.EscapeDataString(input.Target)}");
    }

    [Tool("get_ranked_keywords")]
    public async Task<object> Ranked(Call call)
    {
        var target = Targets.Parse(call.Need("target"), Scope(call, "target"));
        var (location, language) = LabsMarket(call);
        const string item = "ranked_serp_element.serp_item.";
        var filters = DomainResearch.KeywordScope(target).Is("keyword_data.keyword_info.search_volume", ">=", call.Int("minSearchVolume")).Is(item + "rank_absolute", "<=", call.Int("maxRank"));
        foreach (var term in call.List("excludeBrandTerms") ?? []) filters.Add(["keyword_data.keyword", "not_ilike", $"%{Filters.EscapeLike(term)}%"]);
        var order = call.Text("sortBy") switch { "rank" => item + "rank_absolute,asc", "traffic_estimate" => item + "etv,desc", "cpc" => "keyword_data.keyword_info.cpc,desc", _ => "keyword_data.keyword_info.search_volume,desc" };
        var found = await api.Result("/v3/dataforseo_labs/google/ranked_keywords/live", new { target = target.Host, location_code = location, language_code = language, limit = call.Int("limit") ?? 50, offset = call.Int("offset") ?? 0, order_by = new[] { order }, filters = filters.Build(), item_types = call.List("resultTypes") }, true);
        var rows = DataForSeo.Items(found).Select(i => new
        {
            keyword = Reads.At(i, "keyword_data.keyword").Text(), rank = Reads.At(i, item + "rank_absolute").Int(), type = Reads.At(i, item + "type").Text(), searchVolume = Reads.At(i, "keyword_data.keyword_info.search_volume").Int(),
            keywordDifficulty = Reads.At(i, "keyword_data.keyword_properties.keyword_difficulty").Int(), intent = Reads.At(i, "keyword_data.search_intent_info.main_intent").Text(), cpc = Reads.At(i, "keyword_data.keyword_info.cpc").Number(), traffic = Reads.At(i, item + "etv").Number(), url = Reads.At(i, item + "url").Text(),
        }).ToList();
        return new Answer(new { keywords = rows, totalCount = found?["total_count"].Int(), target = target.Display, target.Scope }, $"/domain?domain={Uri.EscapeDataString(target.Display)}&scope={target.Scope}");
    }

    [Tool("find_serp_competitors")]
    public async Task<object> Competitors(Call call)
    {
        var (location, language) = LabsMarket(call);
        var found = await api.Result("/v3/dataforseo_labs/google/serp_competitors/live", new { keywords = call.List("keywords"), location_code = location, language_code = language, item_types = call.List("resultTypes") ?? ["organic", "local_pack"], include_subdomains = call.Flag("includeSubdomains"), limit = call.Int("limit") ?? 50, offset = call.Int("offset") ?? 0 }, true);
        var skip = (call.List("excludeDomains") ?? []).Select(Targets.WithoutWww).ToArray();
        var rows = DataForSeo.Items(found).Where(r => r["domain"].Text() is not { } d || !skip.Any(s => Targets.WithoutWww(d) == s || d.EndsWith("." + s, StringComparison.OrdinalIgnoreCase))).ToList();
        var (field, sign) = call.Text("sortBy") switch { "avg_position" => ("avg_position", 1), "keyword_count" => ("keywords_count", -1), "traffic_estimate" => ("etv", -1), _ => ("visibility", -1) };
        return new Answer(new { competitors = rows.OrderBy(r => sign * (r[field].Number() ?? 0)).Select(r => Reads.Pick(r, "domain", "avg_position", "median_position", "rating", "etv", "keywords_count", "visibility", "relevant_serp_items")) }, "/domain");
    }

    // ---- Live results pages

    [Tool("search_serp_locations")]
    public async Task<object> Locations(Call call) { var found = await places.Search(call.Checked<Places.SearchInput>()); return new Answer(new { locations = found }, Say: found.Count == 0 ? "No Google location matches. Try a shorter name, or check the country code." : null); }

    record Query(string Keyword, int Location, string Language, string? Place, string Device, bool Adjusted);

    [Tool("get_serp_results")]
    public async Task<object> Serp(Call call)
    {
        var (depth, slow) = (call.Int("depth") ?? 10, call.Flag("finalUrls") ?? false);
        var work = ((JsonArray)call.Args["queries"]!).Select(async raw =>
        {
            var o = raw as JsonObject;
            var keyword = KeywordData.Normalize(o is null ? (string)raw! : (string)o["keyword"]!);
            Query? q = null;
            try
            {
                // Some models send the bare ISO number.
                var code = o?["locationCode"].Int();
                var adjusted = code is > 0 and < 1000;
                var (location, language) = Market(call, adjusted ? code + 2000 : code, o?["languageCode"].Text());
                q = new(keyword, location, language, o?["locationName"].Text(), o?["device"].Text() ?? "desktop", adjusted);
                if (q.Place is { } place) await data.RequirePlace(location, place);
                var items = await Results(call, q, depth, slow);
                return (object)new { keyword, ok = items is not null, items, status = items is null ? "processing" : null, error = items is null ? "Still running. Repeat the same call in 2-3 minutes to collect it at no extra charge." : null, locationCode = q.Location, languageCode = q.Language, locationName = q.Place, q.Device, adjusted = q.Adjusted ? $"Read locationCode {code} as {q.Location}." : null };
            }
            catch (AppError e) { return new { keyword, ok = false, error = e.Message, code = e.Code, locationCode = q?.Location, languageCode = q?.Language, locationName = q?.Place }; }
        }).ToList();
        return new Answer(new { results = await Task.WhenAll(work) }, "/keywords");
    }

    async Task<JsonArray?> Results(Call call, Query q, int depth, bool slow)
    {
        var key = Cache.Key("mcp:serp", new { call.Ctx.OrganizationId, call.ProjectId, q, depth, slow });
        if (await cache.Get<JsonArray>(key) is { } hit) return hit;
        var ask = new JsonObject { ["keyword"] = q.Keyword, [q.Place is null ? "location_code" : "location_name"] = q.Place is null ? q.Location : q.Place, ["language_code"] = q.Language, ["device"] = q.Device, ["os"] = q.Device == "desktop" ? "windows" : "android", ["depth"] = depth };
        JsonNode? found;
        if (slow)
        {
            var id = await Receipt(key, () => { ask["resolve_poisoned_results"] = true; return api.Queue("/v3/serp/google/organic/task_post", ask); });
            var got = await api.Collect("/v3/serp/google/organic/task_get/advanced", id);
            if (got.Status == "pending") return null;
            await cache.Remove(key + ":task");
            if (got.Status == "failed") throw new AppError("UPSTREAM_UNAVAILABLE", got.Message);
            found = got.Result;
        }
        else found = await api.Result("/v3/serp/google/organic/live/advanced", ask, true);
        var rows = new JsonArray(DataForSeo.Items(found).SelectMany(Rows).ToArray<JsonNode?>());
        if (rows.Count > 0) await cache.Set(key, rows, TimeSpan.FromHours(12));
        return rows;
    }

    /// <summary>Remembers a paid search until it is collected, so repeating a call never pays twice.</summary>
    async Task<string> Receipt(string key, Func<Task<string>> post)
    {
        if (await cache.Get<string>(key + ":task") is { } id) return id;
        id = await post();
        await cache.Set(key + ":task", id, TimeSpan.FromHours(12));
        return id;
    }

    static IEnumerable<JsonObject> Rows(JsonNode item)
    {
        var type = item["type"].Text() ?? "unknown";
        if (type == "people_also_ask")
        {
            foreach (var question in item["items"].List())
            {
                var answer = question?["expanded_element"].List().FirstOrDefault();
                yield return new() { ["type"] = type, ["position"] = null, ["title"] = question?["title"].Text(), ["url"] = answer?["url"].Text(), ["domain"] = answer?["domain"].Text(), ["description"] = answer?["description"].Text() };
            }
            yield break;
        }
        yield return new() { ["type"] = type, ["position"] = type == "organic" ? item["rank_group"].Int() : null, ["title"] = item["title"].Text(), ["url"] = item["url"].Text(), ["domain"] = item["domain"].Text(), ["description"] = item["description"].Text() };
    }

    [Tool("search_google_jobs")]
    public async Task<object> Jobs(Call call)
    {
        var ((location, language), place, keyword, radius, depth) = (Market(call), call.Text("locationName"), call.Need("keyword"), call.Number("radiusKm"), call.Int("depth") ?? 10);
        if (place is not null) await data.RequirePlace(location, place);
        var scope = new { keyword, locationCode = location, languageCode = language, locationName = place };
        var key = Cache.Key("mcp:google-jobs", new { call.Ctx.OrganizationId, call.ProjectId, scope, radius, depth });
        var jobs = await cache.Get<JsonArray>(key);
        if (jobs is null)
        {
            string? problem = null;
            try
            {
                var id = await Receipt(key, () => api.Queue("/v3/serp/google/jobs/task_post", new() { ["keyword"] = keyword, [place is null ? "location_code" : "location_name"] = place is null ? location : place, ["language_code"] = language, ["depth"] = depth, ["location_radius"] = radius?.ToString(System.Globalization.CultureInfo.InvariantCulture), ["priority"] = 2 }));
                var got = await api.Wait("/v3/serp/google/jobs/task_get/advanced", id, TimeSpan.FromSeconds(40), TimeSpan.FromSeconds(4), call.Stop);
                if (got.Status == "pending") return new Answer(new { status = "processing", scope.keyword, scope.locationCode, scope.languageCode, scope.locationName }, Say: "Still running. Wait about a minute, then call search_google_jobs again with the same arguments to collect it at no extra charge.");
                await cache.Remove(key + ":task");
                if (got.Status == "failed") problem = got.Message ?? "The search failed.";
                else
                {
                    jobs = new(DataForSeo.Items(got.Result).Where(j => j["type"].Text() == "google_jobs_item").Select(j => (JsonNode?)new JsonObject
                    {
                        ["position"] = j["rank_group"].Int(), ["title"] = j["title"].Text(), ["employer"] = j["employer_name"].Text(), ["employerUrl"] = j["employer_url"].Text(), ["location"] = j["location"].Text(), ["source"] = j["source_name"].Text(), ["url"] = j["source_url"].Text(),
                        ["salary"] = j["salary"].Text(), ["employmentType"] = j["contract_type"].Text(), ["posted"] = j["time_ago"].Text(), ["postedAt"] = j["timestamp"].Text(),
                    }).ToArray());
                    if (jobs.Count > 0) await cache.Set(key, jobs, TimeSpan.FromHours(12));
                }
            }
            catch (AppError e) when (DataForSeo.InvalidField(e.Message) is not null) { problem = e.Message; }
            if (problem is not null) throw DataForSeo.InvalidField(problem) is "location_code" or "location_name" ? AppError.Invalid($"Google Jobs is not available for {place ?? Markets.Country(location)}. It works only in some countries, such as the US (2840), UK (2826), Canada (2124), Germany (2276), France (2250) and India (2356).") : new AppError("UPSTREAM_UNAVAILABLE", problem);
        }
        return new Answer(new { status = "completed", scope.keyword, scope.locationCode, scope.languageCode, scope.locationName, jobs }, Say: jobs!.Count == 0 ? "No listings. Try a broader job title, location or radius, or include the word \"jobs\"." : null);
    }
}

public class LocalTools(DataForSeo api, Cache cache, LocalSeo local, Settings settings, Data.SeoDb db)
{
    static string N(double value) => Math.Round(value, 7).ToString(System.Globalization.CultureInfo.InvariantCulture);
    static double D(JsonNode? node, string key) => node![key]!.GetValue<double>();
    static string Business(Call call) => new[] { call.Text("businessName"), call.Text("cid"), call.Text("placeId") }.Count(x => x is not null) != 1 ? throw AppError.Invalid("Pass exactly one of businessName, cid, or placeId.")
        : call.Text("cid") is { } cid ? $"cid:{cid}" : call.Text("placeId") is { } place ? $"place_id:{place}" : call.Need("businessName");
    static string Near(JsonNode near) => $"{N(D(near, "latitude"))},{N(D(near, "longitude"))},{(int)Math.Clamp(Math.Round((near["radiusKm"]?.GetValue<double>() ?? 10) * 1000), 200, 199_999)}";
    static string Language(Call call) => call.Text("languageCode") ?? call.Ctx.Project.LanguageCode;
    static JsonObject Where(Call call, JsonObject ask)
    {
        if (call.Args["near"] is { } near) ask["location_coordinate"] = Near(near); else ask["location_code"] = call.Int("locationCode") ?? call.Ctx.Project.LocationCode;
        ask["language_code"] = Language(call);
        return ask;
    }

    [Tool("search_local_businesses")]
    public async Task<object> Search(Call call)
    {
        var near = call.Args["near"]!;
        var filters = new Filters().Is("rating.value", ">=", call.Number("minRating")).Is("rating.votes_count", ">=", call.Int("minReviews")).Build();
        var found = await api.Result("/v3/business_data/business_listings/search/live", new
        {
            categories = call.List("categories"), title = call.Text("query"), location_coordinate = $"{N(D(near, "latitude"))},{N(D(near, "longitude"))},{Math.Max(1, (int)Math.Round(D(near, "radiusKm")))}", is_claimed = call.Flag("isClaimed"), filters,
            order_by = call.Text("sortBy") switch { "rating" => new[] { "rating.value,desc" }, "reviews" => ["rating.votes_count,desc"], _ => null }, limit = call.Int("limit") ?? 20, offset = call.Int("offset") ?? 0,
        }, true);
        var rows = DataForSeo.Items(found).Select(r => Reads.Pick(r, "title", "description", "category", "additional_categories", "address", "phone", "url", "domain", "rating", "is_claimed", "cid", "place_id", "latitude", "longitude", "total_photos", "check_url")).ToList();
        return new Answer(new { businesses = rows }, Say: rows.Count == 0 ? "Missing from the listings database doesn't mean the business has no Google Business Profile: get_business_profile with the name and near checks Google directly." : null);
    }

    static readonly string[] SerpFields = ["rank_absolute", "title", "domain", "url", "contact_url", "address", "address_info", "phone", "category", "additional_categories", "rating", "rating_distribution", "price_level", "is_claimed", "cid", "place_id", "latitude", "longitude", "total_photos", "work_hours", "local_justifications"];

    [Tool("get_local_serp_results")]
    public async Task<object> Serp(Call call)
    {
        var (near, device, maps) = (call.Args["near"]!, call.Text("device") ?? "mobile", call.Text("searchType") != "local_finder");
        var ask = new JsonObject { ["keyword"] = call.Need("keyword"), ["location_coordinate"] = $"{N(D(near, "latitude"))},{N(D(near, "longitude"))},{near["zoom"].Int() ?? 12}z", ["language_code"] = Language(call), ["device"] = device, ["os"] = device == "desktop" ? "windows" : "android", ["depth"] = call.Int("depth") ?? 20 };
        if (maps) ask["search_places"] = false;
        var rank = 0;
        var rows = DataForSeo.Items(await api.Result($"/v3/serp/google/{(maps ? "maps" : "local_finder")}/live/advanced", ask, true)).Select(r =>
        {
            var paid = r["type"].Text() == "maps_paid_item" || r["is_paid"].Flag() == true;
            var row = new JsonObject { ["rank"] = paid ? null : ++rank, ["sponsored"] = paid };
            foreach (var (key, value) in Reads.Pick(r, SerpFields)) row[key] = value?.DeepClone();
            return row;
        }).ToList();
        return new Answer(new { results = rows });
    }

    [Tool("get_google_business_questions")]
    public async Task<object> Questions(Call call)
    {
        var found = await api.Result("/v3/business_data/google/questions_and_answers/live", new { keyword = Business(call), location_coordinate = Near(call.Args["near"]!), language_code = Language(call), depth = call.Int("depth") ?? 20 }, true);
        var rows = found?["items"].List().Concat(found["items_without_answers"].List()).Select(q =>
        {
            var row = Reads.Pick(q, "rank_absolute", "question_id", "question_text", "original_question_text", "profile_name", "time_ago", "timestamp");
            row["items"] = q?["items"] is JsonArray answers ? new JsonArray(answers.Select(a => (JsonNode?)Reads.Pick(a, "answer_id", "answer_text", "original_answer_text", "profile_name", "time_ago", "timestamp")).ToArray()) : null;
            return row;
        }).ToList() ?? [];
        return new Answer(new { questions = rows }, Say: rows.Count == 0 ? "Google stopped taking new questions in late 2025, so an empty Q&A section is normal and not a gap to fix." : null);
    }

    [Tool("get_business_profile")]
    public async Task<object> Profile(Call call)
    {
        var found = await api.Result("/v3/business_data/google/my_business_info/live", Where(call, new() { ["keyword"] = Business(call) }), true);
        var profile = DataForSeo.Items(found).FirstOrDefault()?.DeepClone();
        return new Answer(new { profile }, Say: profile is null ? "No Google Business Profile matched. For a name lookup, call again with near set to the storefront's coordinate, or find its cid with search_local_businesses." : null);
    }

    async Task<(DataForSeo.Queued Result, string Id)> Collected(Call call, string id, string endpoint, string shown)
    {
        try { return (await api.Wait($"/v3/business_data/google/{endpoint}/task_get", id, TimeSpan.FromSeconds(24), TimeSpan.FromSeconds(4), call.Stop), shown); }
        catch (AppError e) { throw new AppError(e.Code, $"{e.Message} The queued task can still be collected: call again with taskId \"{shown}\" at no extra cost."); }
    }
    static Answer Running(string tool, string id) => new(new { status = "processing", taskId = id }, Say: $"Still collecting. Call {tool} again with taskId \"{id}\" in 30-60 seconds; it costs nothing more.");

    [Tool("get_business_reviews")]
    public async Task<object> Reviews(Call call)
    {
        var wide = call.Flag("includeOtherSources") ?? false;
        string id;
        if (call.Text("taskId") is { } given)
        {
            var parts = given.Split(':', 2);
            if (parts is not ["google" or "extended", { Length: > 0 }]) throw AppError.Invalid("taskId must be the value this tool returned, like \"google:<id>\" or \"extended:<id>\".");
            (wide, id) = (parts[0] == "extended", parts[1]);
        }
        else
        {
            var who = Business(call);
            var ask = Where(call, new() { ["depth"] = call.Int("depth") ?? 20, ["priority"] = 2, ["cid"] = call.Text("cid"), ["place_id"] = call.Text("placeId"), ["keyword"] = call.Text("businessName") });
            if (!wide) ask["sort_by"] = call.Text("sortBy") ?? "newest";
            id = await api.Queue($"/v3/business_data/google/{(wide ? "extended_reviews" : "reviews")}/task_post", ask);
        }
        var shown = $"{(wide ? "extended" : "google")}:{id}";
        var (got, _) = await Collected(call, id, wide ? "extended_reviews" : "reviews", shown);
        if (got.Status == "pending") return Running("get_business_reviews", shown);
        if (got.Status == "failed") throw new AppError("UPSTREAM_UNAVAILABLE", got.Message);
        var rows = DataForSeo.Items(got.Result).Select(r => Reads.Pick(r, "rank_absolute", "time_ago", "timestamp", "rating", "review_text", "original_review_text", "original_language", "profile_name", "local_guide", "reviews_count", "photos_count", "review_highlights", "source", "owner_answer", "owner_time_ago", "owner_timestamp", "review_id")).ToList();
        return new Answer(new { status = "completed", taskId = shown, reviews = rows, totals = got.Result is null ? null : Reads.Pick(got.Result, "reviews_count", "rating", "cid", "place_id") }, Say: rows.Count == 0 ? "No reviews. Confirm the business with get_business_profile, or pass its cid." : null);
    }

    [Tool("get_business_updates")]
    public async Task<object> Updates(Call call)
    {
        if (call.Text("taskId")?.Contains(':') == true) throw AppError.Invalid("This taskId came from get_business_reviews. Pass one that get_business_updates returned.");
        var id = call.Text("taskId") ?? await api.Queue("/v3/business_data/google/my_business_updates/task_post", Where(call, new() { ["keyword"] = Business(call), ["depth"] = call.Int("depth") ?? 10, ["priority"] = 2 }));
        var (got, _) = await Collected(call, id, "my_business_updates", id);
        if (got.Status == "pending") return Running("get_business_updates", id);
        if (got.Status == "failed") throw new AppError("UPSTREAM_UNAVAILABLE", got.Message);
        var rows = DataForSeo.Items(got.Result).Select(r => Reads.Pick(r, "rank_absolute", "author", "post_date", "timestamp", "post_text", "snippet", "url", "links")).ToList();
        return new Answer(new { status = "completed", taskId = id, updates = rows }, Say: rows.Count == 0 ? "No posts. Confirm the business with get_business_profile, or pass its cid." : null);
    }

    record Category(string Name, int? Count);

    [Tool("list_business_categories")]
    public async Task<object> Categories(Call call)
    {
        var all = await cache.GetOrSet(Cache.Key("local:business-categories", "all"), TimeSpan.FromDays(7), async () => (DataForSeo.First((await api.Get("/v3/business_data/business_listings/categories"))["tasks"])?["result"]).List().Select(r => new Category(r?["category_name"].Text() ?? "", r?["business_count"].Int())).Where(c => c.Name != "").ToList());
        var match = all.Where(c => call.Text("query") is not { } q || c.Name.Contains(q, StringComparison.OrdinalIgnoreCase)).ToList();
        return new Answer(new { categories = match.Take(call.Int("limit") ?? 50).Select(c => new { category = c.Name, businessCount = c.Count }), totalCount = match.Count });
    }

    [Tool("get_local_rank_grid")]
    public async Task<object> Grid(Call call)
    {
        var (target, center) = (call.Args["target"]!, call.Args["center"]!);
        var (cid, placeId, name) = (target["cid"].Text(), target["placeId"].Text(), target["name"].Text());
        if (cid is null && placeId is null && name is null) throw AppError.Invalid("Pass target.cid, target.placeId or target.name.");
        var (lat, lng, size, spacing, device, keyword, language) = (D(center, "latitude"), D(center, "longitude"), call.Int("gridSize") ?? 3, call.Number("spacingKm") ?? 2, call.Text("device") ?? "mobile", call.Need("keyword"), Language(call));
        var zoom = call.Int("zoom") ?? LocalGrid.Zoom(lat, size, spacing);
        var points = LocalGrid.Points(lat, lng, size, spacing).ToList();
        var key = Cache.Key("mcp:local-rank-grid", new { call.Ctx.OrganizationId, call.ProjectId, keyword, lat, lng, size, spacing, zoom, device, language });
        // Paid for once: repeating within the hour, or with another target, reads the same searches.
        var tasks = await cache.Get<Dictionary<string, string>>(key);
        if (tasks is null)
        {
            tasks = await api.PostTasks("/v3/serp/google/maps/task_post", points.Select(p => new { keyword, location_coordinate = $"{N(p.Latitude)},{N(p.Longitude)},{zoom}z", language_code = language, device, os = device == "desktop" ? "windows" : "android", depth = LocalGrid.Depth, search_places = false, tag = $"{p.Row}:{p.Col}" }));
            await cache.Set(key, tasks, TimeSpan.FromHours(1));
        }
        var until = TimeSpan.FromSeconds(40);
        var found = await Task.WhenAll(points.Select(async p => (Point: p, Got: tasks.TryGetValue($"{p.Row}:{p.Col}", out var id) ? await api.Wait("/v3/serp/google/maps/task_get/advanced", id, until, TimeSpan.FromSeconds(5), call.Stop) : new("failed", null, "Not accepted"))));
        var ready = found.Count(f => f.Got.Status != "pending");
        if (ready < points.Count) return new Answer(new { status = "processing", pointsReady = ready, pointsTotal = points.Count, retryAfterSeconds = 30 }, Say: "Still searching. Repeat the same call in about 30 seconds; it costs nothing more.");
        if (found.All(f => f.Got.Status == "failed")) { await cache.Remove(key); throw new AppError("UPSTREAM_UNAVAILABLE", "Every search in this grid failed."); }
        (string? Title, string? Cid, string? PlaceId)? matched = null;
        var grid = found.Select(f =>
        {
            var p = f.Point;
            if (f.Got.Status == "failed") return (Rank: (int?)null, Bad: true, Row: (object)new { p.Row, p.Col, p.Latitude, p.Longitude, rank = (int?)null, error = true });
            var items = DataForSeo.Items(f.Got.Result).Where(i => i["type"].Text() != "maps_paid_item").ToList();
            var at = items.FindIndex(i => cid is not null && i["cid"].Text() == cid || placeId is not null && i["place_id"].Text() == placeId || cid is null && placeId is null && i["title"].Text()?.Contains(name!, StringComparison.OrdinalIgnoreCase) == true);
            if (at >= 0) matched ??= (items[at]["title"].Text(), items[at]["cid"].Text(), items[at]["place_id"].Text());
            var rank = at < 0 ? (int?)null : at + 1;
            return (rank, false, new { p.Row, p.Col, p.Latitude, p.Longitude, rank, resultsCount = items.Count, topResult = items.Count == 0 ? null : new { title = items[0]["title"].Text(), cid = items[0]["cid"].Text() } });
        }).ToList();
        var ranks = grid.Where(g => g.Rank is not null).Select(g => g.Rank!.Value).ToList();
        return new Answer(new
        {
            status = "completed", distanceUnit = await settings.GetUnit(call.Ctx), grid = grid.Select(g => g.Row),
            summary = new { pointsSearched = grid.Count(g => !g.Bad), pointsFound = ranks.Count, averageRank = ranks.Count > 0 ? Math.Round(ranks.Average(), 1) : (double?)null, top3Count = ranks.Count(r => r <= 3), top10Count = ranks.Count(r => r <= 10) },
            matchedBusiness = matched is { } m ? new { m.Title, m.Cid, m.PlaceId } : null,
        }, Say: matched is null ? "The business wasn't found at any point. If its name may differ on Maps, get its cid from get_local_serp_results at the center and repeat this call with target.cid within the hour; that costs nothing more." : null);
    }

    [Tool("get_local_rank_tracker")]
    public async Task<object> Tracker(Call call)
    {
        const string path = "/local-seo";
        if (call.Text("trackerId") is not { } text) return new Answer(new { trackers = await local.List(call.Ctx) }, path);
        var id = Guid.TryParse(text, out var g) ? g : throw AppError.NotFound();
        var tracker = JsonSerializer.SerializeToNode(await local.Get(call.Ctx, new(id)), Json.Options)!;
        var (offset, limit, key) = (call.Int("offset") ?? 0, call.Int("limit") ?? 50, id.ToString());
        var words = tracker["keywords"].List();
        var checks = await Microsoft.EntityFrameworkCore.EntityFrameworkQueryableExtensions.ToListAsync(db.LocalRankChecks.Where(c => c.TrackerId == key && (c.Status == "completed" || c.Status == "partial")).OrderByDescending(c => c.CreatedAt).Take(2).Select(c => new { c.Id, c.Status, c.CreatedAt, c.CompletedAt }));
        var ids = checks.Select(c => c.Id).ToArray();
        var scans = await Microsoft.EntityFrameworkCore.EntityFrameworkQueryableExtensions.ToListAsync(db.LocalRankScans.Where(s => ids.Contains(s.CheckId)).Select(s => new { s.CheckId, s.KeywordId, s.Status, points = s.LocalRankPoints.OrderBy(p => p.Row).ThenBy(p => p.Col).Select(p => new { p.Row, p.Col, p.Latitude, p.Longitude, p.Rank, p.Status }).ToList() }));
        object? Seen(int check, string word)
        {
            if (check >= checks.Count || scans.FirstOrDefault(s => s.CheckId == checks[check].Id && s.KeywordId == word) is not { } s) return null;
            var (done, ranks) = (s.points.Count(p => p.Status == "completed"), s.points.Where(p => p.Rank is not null).Select(p => p.Rank!.Value).ToList());
            return new { checkId = s.CheckId, checkedAt = checks[check].CompletedAt ?? checks[check].CreatedAt, s.Status, averageRank = ranks.Count > 0 ? Math.Round(ranks.Average(), 1) : (double?)null, top3Percent = done > 0 ? (int)Math.Round(100.0 * ranks.Count(r => r <= 3) / done, MidpointRounding.AwayFromZero) : (int?)null, s.points };
        }
        var rows = words.Skip(offset).Take(limit).Select(k => new { keywordId = k!["id"].Text(), keyword = k["keyword"].Text(), latest = Seen(0, k["id"].Text()!), previous = Seen(1, k["id"].Text()!) }).ToList();
        return new Answer(new { tracker = tracker["tracker"], results = new { rows, totalCount = words.Count(), offset, limit, nextOffset = offset + rows.Count < words.Count() ? offset + rows.Count : (int?)null, checkRunning = tracker["checks"].List().Any(c => c?["status"].Text() is "running" or "pending") } }, $"{path}/{id}");
    }
}
