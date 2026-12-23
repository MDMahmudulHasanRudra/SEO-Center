using System.Text.Json;
using System.Text.Json.Nodes;
using Seo.Api.Core;

namespace Seo.Api.Providers;

/// <summary>
/// Made-up answers in DataForSEO's shape, used when DataForSeo:ApiKey is "sample". Lets every screen be tried
/// without a paid key. The same question always gets the same numbers.
/// </summary>
public static class SampleData
{
    static readonly System.Collections.Concurrent.ConcurrentDictionary<string, (string Path, JsonNode Task)> Posted = new();

    static int Pick(string seed, int max) => (int)(System.IO.Hashing.XxHash32.HashToUInt32(System.Text.Encoding.UTF8.GetBytes(seed)) % (uint)max);

    public static JsonNode Answer(string path, object[]? tasks)
    {
        if (tasks is null && path.EndsWith("business_listings/categories")) return Envelope([Task(new JsonArray(new[] { "bakery", "coffee_shop", "restaurant", "dentist", "plumber" }.Select((c, i) => (JsonNode?)new JsonObject { ["category_name"] = c, ["business_count"] = 1000 * (5 - i) }).ToArray()))]);
        if (tasks is null) return path.Contains("/task_get/") ? Collected(path) : Envelope([Task(new JsonArray(Places(path.Split('/')[^1]).ToArray<JsonNode?>()))]);
        var asked = tasks.Select(t => JsonSerializer.SerializeToNode(t)!).ToArray();
        if (path.EndsWith("/task_post"))
            return Envelope(asked.Select(a =>
            {
                var id = Guid.NewGuid().ToString();
                Posted[id] = (path, a);
                return (JsonNode)new JsonObject { ["id"] = id, ["status_code"] = 20100, ["cost"] = 0, ["data"] = a.DeepClone() };
            }));
        return Envelope(asked.Select(a => Task(Results(path, a))));
    }

    static JsonNode Collected(string path) => Posted.TryGetValue(Uri.UnescapeDataString(path.Split('/')[^1]), out var posted)
        ? Envelope([Task(Results(posted.Path, posted.Task))])
        : Envelope([new JsonObject { ["status_code"] = 40400, ["status_message"] = "Sample task not found (the server restarted)" }]);

    static JsonNode Envelope(IEnumerable<JsonNode> tasks) => new JsonObject { ["status_code"] = 20000, ["cost"] = 0, ["tasks"] = new JsonArray(tasks.ToArray<JsonNode?>()) };
    static JsonNode Task(JsonArray result) => new JsonObject { ["status_code"] = 20000, ["cost"] = 0, ["result"] = result };
    static JsonArray Page(IEnumerable<object> items, int? total = null)
    {
        var list = items.Select(i => JsonSerializer.SerializeToNode(i)).ToArray();
        return [new JsonObject { ["total_count"] = total ?? list.Length, ["items_count"] = list.Length, ["items"] = new JsonArray(list) }];
    }

    static IEnumerable<object> Months(int volume) => Enumerable.Range(1, 12).Select(i => DateTime.UtcNow.AddMonths(-i)).Select(m => new { year = m.Year, month = m.Month, search_volume = volume * (80 + Pick($"{volume}{m.Month}", 40)) / 100 });

    static object Keyword(string keyword)
    {
        var volume = (1 + Pick(keyword, 90)) * 100;
        return new
        {
            keyword, keyword_info = new { search_volume = volume, cpc = Pick(keyword + "c", 900) / 100.0, competition = Pick(keyword + "p", 100) / 100.0, competition_level = "MEDIUM", monthly_searches = Months(volume) },
            keyword_properties = new { keyword_difficulty = Pick(keyword + "d", 90) },
            search_intent_info = new { main_intent = new[] { "informational", "commercial", "transactional", "navigational" }[Pick(keyword + "i", 4)] },
        };
    }
    static readonly string[] SampleBrands = ["Example", "Rival One", "Northwind", "Contoso"];
    static (string Text, JsonArray Sources) AiText(string prompt)
    {
        var brands = SampleBrands.Where((b, i) => Pick($"{prompt}{b}", 3) > 0 || i == 1).ToArray();
        return ($"Here are some options for **{prompt}**:\n\n{string.Join('\n', brands.Select((b, i) => $"- **{b}** is a popular choice [{i + 1}](https://{Slug(b)}.com/guide)"))}\n\nThis is sample text, not a real answer.",
            new JsonArray(brands.Select(b => (JsonNode?)new JsonObject { ["url"] = $"https://{Slug(b)}.com/guide", ["title"] = $"{b} guide" }).ToArray()));
    }
    static string Slug(string name) => name.ToLowerInvariant().Replace(" ", "");
    static JsonNode AiAnswerPage(string prompt) { var (text, sources) = AiText(prompt); return new JsonObject { ["markdown"] = text, ["sources"] = sources }; }
    static JsonNode AiOverview(string prompt) { var (text, sources) = AiText(prompt); return new JsonObject { ["type"] = "ai_overview", ["markdown"] = text, ["references"] = sources }; }
    static JsonNode Model(JsonNode ask)
    {
        var (text, sources) = AiText(ask["user_prompt"].Text() ?? "");
        return new JsonObject
        {
            ["model_name"] = ask["model_name"].Text(), ["web_search"] = ask["web_search"].Flag(), ["output_tokens"] = 120, ["fan_out_queries"] = new JsonArray($"best {ask["user_prompt"].Text()}"),
            ["items"] = new JsonArray(new JsonObject { ["type"] = "message", ["sections"] = new JsonArray(new JsonObject { ["text"] = text, ["annotations"] = sources }) }),
        };
    }
    static object AdsKeyword(string keyword)
    {
        var volume = (1 + Pick(keyword, 90)) * 10;
        return new { keyword, search_volume = volume, cpc = Pick(keyword + "c", 900) / 100.0, competition = "MEDIUM", competition_index = Pick(keyword + "p", 100), monthly_searches = Months(volume) };
    }

    static readonly string[] Words = ["best", "cheap", "online", "near me", "price", "review", "guide", "for beginners", "vs", "2027", "how to choose", "free", "top 10", "service", "company", "ideas", "examples", "tools", "tips", "cost"];
    static IEnumerable<string> Phrases(string seed, string kind, int limit) => Words.Select((w, i) => kind == "idea" ? $"{w} {seed}" : $"{seed} {w}").Prepend(seed).Take(limit);

    static IEnumerable<object> Organic(string keyword, int depth) => Enumerable.Range(1, Math.Clamp(depth, 10, 100)).Select(i => new
    {
        type = "organic", rank_group = i, rank_absolute = i, domain = $"sample{Pick(keyword + i, 60)}.example", title = $"Sample result {i} for {keyword}",
        url = $"https://sample{Pick(keyword + i, 60)}.example/{Uri.EscapeDataString(keyword)}", description = "Sample data, not a real search result.",
        etv = 1000.0 / i, estimated_paid_traffic_cost = 2000.0 / i, backlinks_info = new { referring_domains = 200 / i, backlinks = 900 / i },
    });

    static object Metrics(string seed) => new { organic = new { pos_1 = Pick(seed, 9), pos_2_3 = 12, pos_4_10 = 40, etv = 400.0 + Pick(seed, 9000), count = 50 + Pick(seed + "n", 900), estimated_paid_traffic_cost = 500.0 + Pick(seed + "$", 5000) } };

    // The same twenty made-up shops everywhere, in an order that depends on the spot searched from.
    static IEnumerable<object> MapPlaces(string keyword, string spot, int depth) => Enumerable.Range(1, 20).OrderBy(i => Pick($"{keyword}{spot}{i}", 1000) + i * 40).Take(Math.Min(depth, 20)).Select((i, rank) => new
    {
        type = "maps_search", rank_group = rank + 1, rank_absolute = rank + 1, title = $"Sample Shop {i}", cid = $"{9000000000 + i}", place_id = $"sample-place-{i}", address = $"{i} Example Street", category = "Bakery",
        latitude = 23.78 + i * 0.002, longitude = 90.40 + i * 0.002, rating = new { value = 3.5 + i % 15 / 10.0, votes_count = 20 * i },
    });

    static JsonArray Results(string path, JsonNode ask)
    {
        var keyword = ask["keyword"].Text() ?? ask["keywords"].List().FirstOrDefault().Text() ?? "sample";
        var target = ask["target"].Text() ?? "example.com";
        var limit = ask["limit"].Int() ?? 20;
        if (path.Contains("keyword_suggestions")) return Page(Phrases(keyword, "suggestion", limit).Select(Keyword));
        if (path.Contains("keyword_ideas")) return Page(Phrases(keyword, "idea", limit).Select(Keyword));
        if (path.Contains("related_keywords")) return Page(Phrases(keyword, "idea", limit).Select(k => new { keyword_data = Keyword(k) }));
        if (path.Contains("keyword_overview")) return Page(ask["keywords"].List().Select(k => Keyword(k.Text()!)));
        if (path.Contains("keywords_for_keywords")) return new(Phrases(keyword, "idea", 20).Select(k => JsonSerializer.SerializeToNode(AdsKeyword(k))).ToArray());
        if (path.Contains("search_volume")) return new(ask["keywords"].List().Select(k => JsonSerializer.SerializeToNode(AdsKeyword(k.Text()!))).ToArray());
        if (path.Contains("/llm_scraper/")) return [AiAnswerPage(keyword)];
        if (path.Contains("/google/ai_mode/")) return [new JsonObject { ["items"] = new JsonArray(AiOverview(keyword)) }];
        if (path.Contains("/llm_responses/")) return [Model(ask)];
        if (path.Contains("/google/organic/") && ask["load_async_ai_overview"].Flag() == true) return [new JsonObject { ["items"] = Pick(keyword, 4) == 0 ? new JsonArray() : new JsonArray(AiOverview(keyword)) }];
        if (path.Contains("business_listings/search") || path.Contains("/local_finder/")) return Page(MapPlaces(ask["title"].Text() ?? keyword, ask["location_coordinate"].Text() ?? "", limit));
        if (path.Contains("my_business_info")) return Page([new { type = "google_business_info", title = "Sample Shop 1", cid = "9000000001", place_id = "sample-place-1", category = "Bakery", address = "1 Example Street", phone = "+1 555 0100", rating = new { value = 4.4, votes_count = 120 }, is_claimed = true }]);
        if (path.Contains("questions_and_answers")) return Page([new { rank_absolute = 1, question_id = "q1", question_text = "Is there parking? (sample)", profile_name = "Sample visitor", time_ago = "a year ago", items = new[] { new { answer_id = "a1", answer_text = "Yes, behind the shop.", profile_name = "Owner" } } }]);
        if (path.Contains("reviews")) return Page(Enumerable.Range(1, 5).Select(i => new { type = "google_reviews_search", rank_absolute = i, rating = new { value = 6 - i }, review_text = $"Sample review {i}", profile_name = $"Visitor {i}", time_ago = $"{i} weeks ago", owner_answer = i % 2 == 0 ? "Thank you!" : null, review_id = $"r{i}" }));
        if (path.Contains("my_business_updates")) return Page(Enumerable.Range(1, 3).Select(i => new { type = "google_business_post", rank_absolute = i, author = "Sample Shop 1", post_text = $"Sample post {i}", timestamp = "2026-12-01 09:00:00 +00:00" }));
        if (path.Contains("/google/jobs/")) return Page(Enumerable.Range(1, 5).Select(i => new { type = "google_jobs_item", rank_group = i, title = $"{keyword} {i} (sample)", employer_name = $"Company {i}", location = "Dhaka", source_name = "Sample Jobs", source_url = $"https://jobs.example/{i}", time_ago = $"{i} days ago" }));
        if (path.Contains("/google/maps/")) return Page(MapPlaces(keyword, ask["location_coordinate"].Text() ?? ask["location_name"].Text() ?? "", ask["depth"].Int() ?? 20));
        if (path.Contains("/organic/")) return Page(Organic(keyword, ask["depth"].Int() ?? 10));
        if (path.Contains("domain_rank_overview")) return Page([new { metrics = Metrics(target) }]);
        if (path.Contains("ranked_keywords")) return Page(Phrases(target.Split('.')[0], "suggestion", limit).Select((k, i) => new
        {
            keyword_data = Keyword(k),
            ranked_serp_element = new { serp_item = new { type = "organic", url = $"https://{target}/page-{i}", relative_url = $"/page-{i}", rank_absolute = 1 + Pick(k + target, 40), etv = 500.0 / (i + 1) } },
        }));
        if (path.Contains("relevant_pages")) return Page(Enumerable.Range(1, Math.Min(limit, 20)).Select(i => new { page_address = $"https://{target}/page-{i}", metrics = Metrics(target + i) }));
        if (path.Contains("serp_competitors")) return Page(Enumerable.Range(1, 10).Select(i => new { domain = $"rival{i}.example", avg_position = 3.0 + i, median_position = 3 + i, visibility = 1.0 / i, etv = 900.0 / i, keywords_count = 20 - i }));
        if (path.Contains("backlinks/summary")) return [JsonSerializer.SerializeToNode(new
        {
            target, rank = 30, backlinks = 1200 + Pick(target, 5000), backlinks_spam_score = 8, broken_backlinks = 12, broken_pages = 4, referring_domains = 150 + Pick(target, 400), referring_domains_nofollow = 30,
            referring_main_domains = 140, referring_pages = 900, crawled_pages = 300, info = new { target_spam_score = 5 }, first_seen = "2020-01-01 00:00:00 +00:00", lost_date = (string?)null,
        })];
        if (path.Contains("backlinks/history")) return Page(Enumerable.Range(0, 12).Select(i => new { date = DateTime.UtcNow.AddMonths(i - 11).ToString("yyyy-MM-01 00:00:00 +00:00"), rank = 20 + i, backlinks = 1000 + i * 40, referring_domains = 140 + i * 3, new_backlinks = 60, lost_backlinks = 20, new_referring_domains = 6, lost_referring_domains = 2 }));
        if (path.Contains("backlinks/backlinks")) return Page(Enumerable.Range(1, Math.Min(limit, 40)).Select(i => new
        {
            domain_from = $"source{i}.example", url_from = $"https://source{i}.example/post", url_to = $"https://{target}/", anchor = $"sample link {i}", item_type = "anchor", dofollow = i % 3 != 0, rank = 80 - i, domain_from_rank = 60 - i,
            page_from_rank = 100, backlink_spam_score = i % 20, first_seen = "2024-03-01 00:00:00 +00:00", last_seen = "2026-12-01 00:00:00 +00:00", is_new = i < 4, is_lost = false, is_broken = false, links_count = 1, page_from_title = $"Sample page {i}",
        }));
        if (path.Contains("referring_domains")) return Page(Enumerable.Range(1, Math.Min(limit, 40)).Select(i => new { domain = $"source{i}.example", rank = 60 - i, backlinks = 40 - i, backlinks_spam_score = i % 20, first_seen = "2024-03-01 00:00:00 +00:00", referring_pages = 10, broken_backlinks = 0, broken_pages = 0 }));
        if (path.Contains("domain_pages_summary")) return Page(Enumerable.Range(1, Math.Min(limit, 20)).Select(i => new { url = $"https://{target}/page-{i}", rank = 40 - i, backlinks = 90 - i, referring_domains = 40 - i, broken_backlinks = 0 }));
        if (path.Contains("/lighthouse/")) return [Lighthouse(ask["url"].Text()!, ask["for_mobile"].Flag() == true)];
        return Page([]);
    }

    static JsonNode Lighthouse(string url, bool mobile)
    {
        double Score(string part) => (55 + Pick(url + part + mobile, 45)) / 100.0;
        object Audit(string title, double value, string shown) => new { title, description = "Sample data, not a real measurement.", score = 0.6, scoreDisplayMode = "metricSavings", displayValue = shown, numericValue = value, details = new { overallSavingsMs = 320, items = new[] { new { url = url + "app.js", wastedBytes = 42000 } } } };
        return JsonSerializer.SerializeToNode(new Dictionary<string, object>
        {
            ["requestedUrl"] = url, ["finalUrl"] = url, ["lighthouseVersion"] = "sample",
            ["categories"] = new Dictionary<string, object>
            {
                ["performance"] = new { score = Score("p"), auditRefs = new[] { new { id = "unused-javascript" }, new { id = "render-blocking-resources" } } }, ["accessibility"] = new { score = Score("a"), auditRefs = new[] { new { id = "color-contrast" } } },
                ["best-practices"] = new { score = Score("b") }, ["seo"] = new { score = Score("s") },
            },
            ["audits"] = new Dictionary<string, object>
            {
                ["unused-javascript"] = Audit("Reduce unused JavaScript", 320, "Potential savings of 42 KiB"), ["render-blocking-resources"] = Audit("Eliminate render-blocking resources", 320, "Potential savings of 320 ms"), ["color-contrast"] = Audit("Colors do not have enough contrast", 0, ""),
                ["largest-contentful-paint"] = Audit("LCP", 1800 + Pick(url, 2500), "2.4 s"), ["cumulative-layout-shift"] = Audit("CLS", 0.08, "0.08"), ["server-response-time"] = Audit("TTFB", 200 + Pick(url, 500), "0.3 s"),
            },
        })!;
    }

    static IEnumerable<JsonNode> Places(string country) => (country == "bd"
            ? new[] { ("Dhaka,Dhaka Division,Bangladesh", "City"), ("Chittagong,Chittagong Division,Bangladesh", "City"), ("Sylhet,Sylhet Division,Bangladesh", "City") }
            : [("Portland,Oregon,United States", "City"), ("Portland,Maine,United States", "City"), ("Austin,Texas,United States", "City"), ("New York,New York,United States", "City")])
        .Select((p, i) => JsonSerializer.SerializeToNode(new { location_code = 1000000 + i, location_name = p.Item1, location_type = p.Item2 })!);
}
