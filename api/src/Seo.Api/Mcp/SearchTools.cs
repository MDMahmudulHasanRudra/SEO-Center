using System.Text.Json.Nodes;
using Seo.Api.Core;
using Seo.Api.Features;
using Seo.Api.Providers;

namespace Seo.Api.Mcp;

/// <summary>Search Console, IndexNow and visitor analytics.</summary>
public class SearchTools(SearchConsole console, IndexNow indexNow, Analytics analytics, Ga4 ga4)
{
    record Filter(string Dimension, string Expression, string Operator = "equals");

    static string? Wrong(Call call, string[]? dimensions, Filter[] filters)
    {
        var (ai, type) = (call.Text("scope") == "generativeAi", call.Text("type") ?? "web");
        bool Uses(string d) => dimensions?.Contains(d) == true || filters.Any(f => f.Dimension == d);
        var brand = filters.Where(f => f.Dimension == "brandedClassification").ToList();
        return dimensions is { Length: > 1 } && dimensions.Contains("searchAppearance") ? "searchAppearance must be the only dimension when used."
            : brand.Any(f => f.Operator != "equals" || f.Expression is not ("BRANDED" or "NON_BRANDED")) ? "Filter brandedClassification with operator 'equals' and expression 'BRANDED' or 'NON_BRANDED'."
            : Uses("brandedClassification") && filters.Any(f => f.Dimension == "query") ? "Google can't combine brandedClassification with a query filter in one request. Drop one of them."
            : ai && type is not ("web" or "webMultimodal" or "discover") ? "scope 'generativeAi' is only supported when type is 'web', 'webMultimodal', or 'discover'."
            : ai && (Uses("query") || Uses("brandedClassification") || Uses("searchAppearance")) ? "scope 'generativeAi' does not report queries, brandedClassification, or searchAppearance. Group or filter by page, country, device (Search only), or date."
            : ai && (call.Has("minPosition") || call.Has("maxPosition")) ? "Google omits average position for scope 'generativeAi', so minPosition and maxPosition cannot be used."
            : ai && type == "discover" && Uses("device") ? "Discover does not support the device dimension or filter."
            : call.Has("startDate") != call.Has("endDate") ? "Provide both startDate and endDate, or neither (use dateRange instead)." : null;
    }

    static Answer Unavailable(Call call, SearchConsoleError e)
    {
        var url = call.Page("/settings/integrations");
        var none = e.Code == "gsc_not_connected";
        return new(new { ok = false, reason = none ? "not_connected" : "api_error", connectionRequired = e.LostAccess && !e.ApiDisabled, connectUrl = url }, "/search-performance", e.ApiDisabled ? e.Message : $"{e.Message} {(none ? "Connect it" : "Reconnect")} here: {url}", true);
    }

    [Tool("get_search_console_performance")]
    public async Task<object> Performance(Call call)
    {
        const string path = "/search-performance";
        var (dimensions, filters) = (call.List("dimensions"), call.As<Filter[]?>("filters") ?? []);
        if (Wrong(call, dimensions, filters) is { } wrong) return new Answer(new { ok = false, reason = "invalid_request" }, path, wrong, true);
        var (scope, type) = (call.Text("scope") ?? "overall", call.Text("type") ?? "web");
        dimensions ??= scope == "generativeAi" ? ["page"] : ["query"];
        var (start, end) = call.Text("startDate") is { } from ? (from, call.Need("endDate")) : SearchConsole.Range(call.Text("dateRange") ?? "last_28_days");
        var (limit, first, narrowed) = (call.Int("rowLimit") ?? 100, call.Int("startRow") ?? 0, call.Has("minPosition") || call.Has("maxPosition") || call.Has("minImpressions"));
        var ask = narrowed ? SearchConsole.MaxRows : limit;
        try
        {
            var site = await console.Open(call.ProjectId);
            var got = await console.Query(site, new(start, end, dimensions, filters.Select(f => new SearchFilter(f.Dimension, f.Operator, f.Expression)).ToArray(), ask, first, type, scope, call.Text("dataState") ?? "all"));
            var kept = got.Select((r, i) => (Row: r, At: i)).Where(x => x.Row.Impressions >= (call.Int("minImpressions") ?? 0) && !(x.Row.Position is null && (call.Has("minPosition") || call.Has("maxPosition"))) && !(x.Row.Position < call.Number("minPosition")) && !(x.Row.Position > call.Number("maxPosition"))).ToList();
            var rows = kept.Take(limit).ToList();
            var cut = kept.Count > rows.Count;
            var more = cut || got.Count >= ask;
            var next = first + (cut ? rows[^1].At + 1 : got.Count);
            return new Answer(new
            {
                ok = true, siteUrl = site.Url, scope = call.Text("scope"), startDate = start, endDate = end, dimensions, rowCount = rows.Count, hasMore = more, nextStartRow = more ? next : (int?)null,
                rows = rows.Select(x => new { keys = x.Row.Keys, x.Row.Clicks, x.Row.Impressions, ctr = Math.Round(x.Row.Ctr, 4), position = x.Row.Position is { } p ? Math.Round(p, 1) : (double?)null }),
            }, path, rows.Count == 0 ? "No rows for this query and date range." : more ? $"More rows are available: call again with startRow={next}." : null);
        }
        catch (SearchConsoleError e) when (e.HttpStatus == 400 && (scope == "generativeAi" || type == "webMultimodal")) { return new Answer(new { ok = false, reason = "invalid_request" }, path, $"Google rejected this request. {(scope == "generativeAi" ? "generativeAi supports page, country, device (Search only) or date" : "webMultimodal has no query data: pass dimensions without 'query'")}. {e.Message}", true); }
        catch (SearchConsoleError e) { return Unavailable(call, e); }
    }

    [Tool("inspect_urls")]
    public async Task<object> Inspect(Call call)
    {
        try
        {
            var site = await console.Open(call.ProjectId);
            return new Answer(new { ok = true, siteUrl = site.Url, results = await console.Inspect(site, call.List("urls")!, call.Text("languageCode")) }, "/search-performance");
        }
        catch (SearchConsoleError e) { return Unavailable(call, e); }
    }

    [Tool("submit_indexnow_urls")]
    public async Task<object> Submit(Call call) => new Answer(await indexNow.Submit(call.Ctx, new(call.List("urls")!)), "/settings/integrations#indexnow");

    // ---- Visitors

    static ReportPage Page(Call call) => new(call.Text("startDate"), call.Text("endDate"), call.Int("limit") ?? 100, call.Int("offset") ?? 0);

    static async Task<object> Tell(Call call, Func<Task<object>> read)
    {
        try { return new Answer(await read()); }
        catch (Exception e) when (e is AnalyticsError or SearchConsoleError)
        {
            var error = (AppError)e;
            return new Answer(new { status = "error", error = new { error.Code, error.Message, retryAfterSeconds = (e as AnalyticsError)?.RetryAfterSeconds, actionUrl = call.Page("/settings/integrations") } }, Say: error.Message, Failed: true);
        }
    }

    async Task<IVisitorAnalytics> Active(Call call) => (await analytics.Connected(call.ProjectId)).FirstOrDefault()?.Tool ?? throw new AnalyticsError("analytics_not_connected", "No analytics tool is connected to this project. Connect Google Analytics, PostHog, Umami or Plausible in its settings.");

    /// <summary>For reports only Google Analytics has.</summary>
    async Task<object> Google(Call call, Func<Task<object>> read)
    {
        var first = (await analytics.Connected(call.ProjectId)).FirstOrDefault()?.Tool.Provider;
        return first is null or Ga4.Id ? await read() : throw new AnalyticsError("analytics_provider_mismatch", $"This report needs Google Analytics, but the project's active analytics tool is {first}.");
    }

    [Tool("get_analytics_organic_overview", "get_google_analytics_organic_overview")]
    public Task<object> Overview(Call call) => Tell(call, async () => await (await Active(call)).Overview(call.ProjectId, call.Text("startDate"), call.Text("endDate"), call.Text("trend") ?? "daily"));
    [Tool("get_analytics_organic_landing_pages", "get_google_analytics_organic_landing_pages")]
    public Task<object> Landing(Call call) => Tell(call, async () => await (await Active(call)).LandingPages(call.ProjectId, Page(call)));
    [Tool("get_analytics_traffic_acquisition", "get_google_analytics_traffic_acquisition")]
    public Task<object> Acquisition(Call call) => Tell(call, async () =>
    {
        var (tool, by) = (await Active(call), call.Text("breakdown") ?? "channel_group");
        return call.Flag("comparePreviousPeriod") != true ? await tool.Acquisition(call.ProjectId, Page(call), by) : await Google(call, async () => await ga4.Report(call.ProjectId, new("traffic_acquisition", Page(call), "all", by, ComparePrevious: true)));
    });
    [Tool("get_analytics_conversions", "get_google_analytics_key_events")]
    public Task<object> Conversions(Call call) => Tell(call, async () =>
    {
        var (tool, by, channel) = (await Active(call), call.Text("breakdown") ?? "event", call.Text("channel") ?? "organic_search");
        return call.Flag("comparePreviousPeriod") != true ? await tool.Conversions(call.ProjectId, Page(call), by, channel) : await Google(call, async () => await ga4.Report(call.ProjectId, new("key_events", Page(call), channel, by, ComparePrevious: true)));
    });
    [Tool("get_search_opportunities")]
    public Task<object> Opportunities(Call call) => Tell(call, () => analytics.Opportunities(call.ProjectId, call.Text("startDate"), call.Text("endDate"), call.Int("limit") ?? 50));

    Task<object> Report(Call call, string kind, string? breakdown = null, string? channel = null) => Tell(call, () => Google(call, async () => await ga4.Report(call.ProjectId,
        new(kind, Page(call), channel ?? call.Text("channel") ?? "organic_search", breakdown, call.Flag("includeDate") ?? false, call.Flag("onlyWithTransactions") ?? false, call.Flag("comparePreviousPeriod") ?? false))));

    [Tool("get_google_analytics_page_performance")] public Task<object> Pages(Call call) => Report(call, "page_performance");
    [Tool("get_google_analytics_ecommerce_performance")] public Task<object> Shop(Call call) => Report(call, "ecommerce_performance", call.Text("breakdown") ?? "item");
    [Tool("get_google_analytics_site_search")] public Task<object> SiteSearch(Call call) => Report(call, "site_search", channel: "all");
    [Tool("get_google_analytics_audience_breakdown")] public Task<object> Audience(Call call) => Report(call, "audience_breakdown", call.Text("breakdown") ?? "device");
    [Tool("get_google_analytics_measurement_health")] public Task<object> Health(Call call) => Tell(call, () => Google(call, () => ga4.MeasurementHealth(call.ProjectId)));
}
