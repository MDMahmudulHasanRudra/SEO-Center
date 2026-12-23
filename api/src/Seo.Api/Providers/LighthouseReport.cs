using System.Text.Json;
using System.Text.Json.Nodes;
using Seo.Api.Core;

namespace Seo.Api.Providers;

public record JsonMetric(int? Score, string? DisplayValue, double? NumericValue);
public record JsonFinding(string Category, string AuditKey, string Title, string Description, int? Score, string? ScoreDisplayMode, string? DisplayValue, double? ImpactMs, double? ImpactBytes, string Severity, string[] Items);
public record JsonReportSource(string RequestedUrl, string FinalUrl, string Strategy, string FetchedAt, string? LighthouseVersion, string? TaskId, double? Cost);
public record JsonReport(int Version, string Source, bool HasIssueDetails, JsonReportSource Metadata, Dictionary<string, int?> Scores, Dictionary<string, JsonMetric> Metrics, List<JsonFinding> Issues)
{
    public List<JsonFinding> Sorted(string? category = null) => Issues.Where(i => category is null || i.Category == category).OrderByDescending(i => (i.ImpactMs ?? 0) * 1000 + (i.ImpactBytes ?? 0)).ThenBy(i => i.Score ?? 100).ToList();
}

/// <summary>Google's page speed and quality test (Lighthouse), from DataForSEO or PageSpeed Insights.</summary>
public static class LighthouseReport
{
    public static readonly string[] Categories = ["performance", "accessibility", "best-practices", "seo"];
    static readonly Dictionary<string, string> MetricKeys = new()
    {
        ["firstContentfulPaint"] = "first-contentful-paint", ["largestContentfulPaint"] = "largest-contentful-paint", ["totalBlockingTime"] = "total-blocking-time", ["cumulativeLayoutShift"] = "cumulative-layout-shift",
        ["speedIndex"] = "speed-index", ["timeToInteractive"] = "interactive", ["interactionToNextPaint"] = "interaction-to-next-paint", ["serverResponseTime"] = "server-response-time",
    };
    static readonly HashSet<string> Diagnostics = ["largest-contentful-paint-element", "layout-shifts", "diagnostics", "metrics", "network-requests", "network-rtt", "network-server-latency", "main-thread-tasks", "screenshot-thumbnails", "final-screenshot", "script-treemap-data", "resource-summary"];
    static readonly string[] ItemFields = ["url", "source", "nodeLabel", "snippet", "totalBytes", "wastedBytes", "wastedMs", "label", "value"];
    static int? Percent(JsonNode? score) => score.Number() is { } s ? (int)Math.Round(s * 100) : null;

    public static async Task<JsonReport> Fetch(DataForSeo api, string url, string strategy)
    {
        var task = await api.Ask("/v3/on_page/lighthouse/live/json", new { url, for_mobile = strategy == "mobile", categories = new[] { "performance", "accessibility", "best_practices", "seo" } });
        var result = DataForSeo.First(task["result"]) ?? throw new AppError("UPSTREAM_UNAVAILABLE", "The speed test returned no report.");
        return Parse(result, url, strategy, "dataforseo-lighthouse", task["id"].Text(), task["cost"].Number());
    }

    public static JsonReport Parse(JsonNode result, string url, string strategy, string source, string? taskId, double? cost)
    {
        var (categories, audits) = (result["categories"], result["audits"]);
        var scores = Categories.ToDictionary(c => c, c => Percent(categories?[c]?["score"]));
        if (scores.Values.All(s => s is null)) throw new AppError("UPSTREAM_UNAVAILABLE", $"The speed test returned no scores for {url}.");
        var metrics = MetricKeys.ToDictionary(m => m.Key, m => new JsonMetric(Percent(audits?[m.Value]?["score"]), audits?[m.Value]?["displayValue"].Text(), audits?[m.Value]?["numericValue"].Number()));
        var findings = new List<JsonFinding>();
        foreach (var category in Categories)
            foreach (var key in categories?[category]?["auditRefs"].List().Select(r => r["id"].Text()).OfType<string>() ?? [])
                if (!Diagnostics.Contains(key) && audits?[key] is { } audit && Finding(category, key, audit) is { } finding) findings.Add(finding);
        return new(2, source, Categories.Any(c => categories?[c]?["auditRefs"].List().Any() == true),
            new(result["requestedUrl"].Text() ?? url, result["finalDisplayedUrl"].Text() ?? result["finalUrl"].Text() ?? url, strategy, Clock.NowIso(), result["lighthouseVersion"].Text(), taskId, cost), scores, metrics, findings);
    }

    static JsonFinding? Finding(string category, string key, JsonNode audit)
    {
        var (score, mode, details) = (Percent(audit["score"]), audit["scoreDisplayMode"].Text(), audit["details"]);
        // Lighthouse 13 "insight" audits fail with score 0 and may be "numeric" when they estimate no savings.
        var insight = key.EndsWith("-insight", StringComparison.Ordinal);
        if (score is null or >= 90 || mode is "notApplicable" or "informative" or "manual" or "error" || mode is "numeric" && !insight) return null;
        var saved = new[] { "LCP", "FCP", "INP" }.Max(m => audit["metricSavings"]?[m].Number());
        var (ms, bytes) = (details?["overallSavingsMs"].Number() ?? (saved > 0 ? saved : null), details?["overallSavingsBytes"].Number() ?? details?["debugData"]?["wastedBytes"].Number());
        var severity = ms >= 300 || bytes >= 150_000 || !insight && score < 50 ? "critical" : "warning";
        return new(category, key, audit["title"].Text() ?? key, audit["description"].Text() ?? "", score, mode, audit["displayValue"].Text(), ms, bytes, severity, Rows(details).Take(10).Select(Compact).ToArray());
    }

    // Details come as a table, a checklist keyed by name, or a list holding tables.
    static IEnumerable<JsonObject> Rows(JsonNode? details)
    {
        if (details?["items"] is JsonObject one)
        {
            var checks = one.Select(p => p.Value).OfType<JsonObject>().Where(c => c["label"] is not null && c["value"] is JsonValue).ToList();
            return checks.Count == 0 ? [one] : checks.Where(c => c["value"]!.ToJsonString() == "false").Select(c => new JsonObject { ["label"] = c["label"]!.DeepClone() });
        }
        return (details?["items"].List().OfType<JsonObject>() ?? []).SelectMany(item =>
            item["items"] is JsonArray ? Rows(item) : item["value"] is JsonObject inner && inner["items"] is not null ? Rows(inner) : [item]);
    }

    static string Compact(JsonObject item)
    {
        if (item["node"] is JsonObject node && item["url"] is null) item = node;
        var useful = ItemFields.Where(f => item[f] is not null).ToArray();
        if (useful.Length == 0) useful = item.Select(p => p.Key).Take(6).ToArray();
        return JsonSerializer.Serialize(useful.ToDictionary(f => f, f => item[f]), Json.Options);
    }
}
