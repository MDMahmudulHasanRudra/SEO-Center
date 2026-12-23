using System.Net.Http.Json;
using System.Text.Json.Nodes;
using Microsoft.EntityFrameworkCore;
using Seo.Api.Core;
using Seo.Api.Data;
using Seo.Api.Data.Entities;

namespace Seo.Api.Providers;

/// <summary>Reads visitor reports from Google Analytics 4.</summary>
public class Ga4(SeoDb db, GoogleAuth google) : IVisitorAnalytics
{
    public const string Id = "google_analytics";
    const string Admin = "https://analyticsadmin.googleapis.com/v1beta", AdminAlpha = "https://analyticsadmin.googleapis.com/v1alpha", Data = "https://analyticsdata.googleapis.com/v1beta";
    const int CompleteRows = 1000;
    static readonly string[] OverviewMetrics = ["sessions", "activeUsers", "engagedSessions", "engagementRate", "keyEvents", "transactions", "purchaseRevenue"];

    public string Provider => Id;
    public HeadlineMetric[] Headline => [new("sessions", "Sessions"), new("activeUsers", "Active users"), new("engagementRate", "Engagement rate", "percent"), new("keyEvents", "Key events")];
    public string TrendLabel => "Sessions";
    public string TrendMetric => "sessions";
    public string ValueMetric(IReadOnlyCollection<ReportRow> joined) => joined.Count > 0 && joined.All(r => r.GetValueOrDefault("sessionKeyEventRate") is null or 0d) ? "engagementRate" : "sessionKeyEventRate";

    public Task<Ga4Connection?> Find(string projectId) => db.Ga4Connections.AsNoTracking().FirstOrDefaultAsync(c => c.ProjectId == projectId && db.Members.Any(m => m.UserId == c.ConnectedByUserId && m.OrganizationId == c.OrganizationId));
    public async Task<(string SiteName, string TimeZone)?> Connected(string projectId) => await Find(projectId) is { } c ? (c.PropertyDisplayName, c.PropertyTimeZone) : null;

    public async Task<string> Token(string userId, string accountId)
    {
        try { return await google.AccessToken(GoogleProduct.Analytics, userId, accountId); }
        catch (GoogleTokenException) { throw Reconnect; }
    }
    static AnalyticsError Reconnect => new("ga4_reconnect_required", "The Google Analytics connection has expired or was revoked.");
    static AnalyticsError Unreadable => new("ga4_malformed_response", "Google Analytics returned an invalid report.");
    static AnalyticsError Unavailable => new("ga4_upstream_unavailable", "Google Analytics reporting is temporarily unavailable.");

    async Task<(Ga4Connection Connection, string Token)> Open(string projectId)
    {
        var c = await Find(projectId) ?? throw new AnalyticsError("ga4_not_connected", "Google Analytics is not connected for this project.");
        return (c, await Token(c.ConnectedByUserId, c.Ga4AccountId));
    }

    async Task<JsonNode> Request(string token, string url, object? body = null)
    {
        for (var attempt = 0; ; attempt++)
        {
            HttpResponseMessage response;
            try { response = await google.Send(token, url, body); }
            catch (Exception e) when (e is HttpRequestException or TaskCanceledException) { throw Unavailable; }
            using (response)
            {
                if (response.IsSuccessStatusCode) return await response.Content.ReadFromJsonAsync<JsonNode>() ?? throw Unreadable;
                var (status, text) = ((int)response.StatusCode, await response.Content.ReadAsStringAsync());
                if (status == 429 && attempt < 2) { await Task.Delay(TimeSpan.FromSeconds((1 << attempt) * (1 + Random.Shared.NextDouble()))); continue; }
                throw status switch
                {
                    400 => new AnalyticsError("ga4_report_incompatible", "This report is not compatible with the selected Analytics property."),
                    401 => Reconnect,
                    403 when text.Contains("SERVICE_DISABLED") => new("ga4_upstream_unavailable", "The Google Analytics API is not enabled for this Google Cloud project."),
                    403 or 404 => new("ga4_property_inaccessible", "The connected Google account can no longer access this property."),
                    429 => new("ga4_quota_exhausted", "Google Analytics reporting quota is exhausted. Try again later.", (int?)response.Headers.RetryAfter?.Delta?.TotalSeconds),
                    _ => Unavailable,
                };
            }
        }
    }

    public record PropertySummary(string PropertyId, string DisplayName, string AccountDisplayName);
    public record PropertyDetails(string Name, string DisplayName, string TimeZone, string CurrencyCode);

    public async Task<List<PropertySummary>> Properties(string token)
    {
        var found = new List<PropertySummary>();
        string? next = null;
        for (var page = 0; page < 100; page++)
        {
            var answer = await Request(token, $"{Admin}/accountSummaries?pageSize=200{(next is null ? "" : "&pageToken=" + Uri.EscapeDataString(next))}");
            foreach (var account in answer["accountSummaries"].List())
                found.AddRange(account["propertySummaries"].List().Select(p => new PropertySummary(p["property"].Text() ?? "", p["displayName"].Text() ?? "", account["displayName"].Text() ?? "")));
            next = answer["nextPageToken"].Text();
            if (string.IsNullOrEmpty(next)) break;
        }
        return found;
    }

    public async Task<PropertyDetails> Property(string token, string propertyId)
    {
        var p = await Request(token, $"{Admin}/{propertyId}");
        return new(p["name"].Text() ?? throw Unreadable, p["displayName"].Text() ?? "", p["timeZone"].Text() ?? throw Unreadable, p["currencyCode"].Text() ?? "USD");
    }

    // ---- Reports ----

    /// <summary>One of seven reports. Breakdown means something different for each kind; null is its default.</summary>
    public record Ask(string Kind, ReportPage Page, string Channel = "organic_search", string? Breakdown = null, bool IncludeDate = false, bool OnlyWithTransactions = false, bool ComparePrevious = false);
    record Shape(string Breakdown, string[] Dimensions, string[] Metrics, string Order);

    static Shape ShapeOf(Ask a)
    {
        string[] purchases = ["transactions", "purchaseRevenue"], landing = ["hostName", "landingPage"];
        return a.Kind switch
        {
            "landing_pages" => new("landing_page", landing, ["sessions", "activeUsers", "engagedSessions", "engagementRate", "keyEvents", "sessionKeyEventRate", .. purchases], "sessions"),
            "page_performance" => new(a.IncludeDate ? "page_and_date" : "page", a.IncludeDate ? ["hostName", "pagePath", "date"] : ["hostName", "pagePath"], ["screenPageViews", "activeUsers", "userEngagementDuration", "keyEvents"], "screenPageViews"),
            "key_events" => new(a.Breakdown ?? "event", a.Breakdown == "event_and_landing_page" ? ["eventName", .. landing] : ["eventName"], ["keyEvents", "totalUsers"], "keyEvents"),
            "traffic_acquisition" => new(a.Breakdown ?? "channel_group", [a.Breakdown switch { "source_medium" => "sessionSourceMedium", "campaign" => "sessionCampaignName", _ => "sessionDefaultChannelGroup" }], ["sessions", "activeUsers", "engagedSessions", "engagementRate", "keyEvents", .. purchases], "sessions"),
            "ecommerce_performance" when a.Breakdown == "landing_page" => new("landing_page", landing, ["sessions", .. purchases], "purchaseRevenue"),
            "ecommerce_performance" => new("item", ["itemName", "itemId"], ["itemsViewed", "itemsAddedToCart", "itemsPurchased", "itemRevenue"], "itemRevenue"),
            "site_search" => new("search_term", ["searchTerm"], ["eventCount", "activeUsers", "sessions", "engagedSessions", "engagementRate"], "eventCount"),
            "audience_breakdown" => new(a.Breakdown ?? "device", [a.Breakdown switch { "country" => "country", "new_vs_returning" => "newVsReturning", _ => "deviceCategory" }], ["activeUsers", "sessions", "engagementRate", "keyEvents"], "activeUsers"),
            _ => throw AnalyticsError.Invalid("Unknown report."),
        };
    }

    static object Equal(string field, string value) => new { filter = new { fieldName = field, stringFilter = new { matchType = "EXACT", value } } };
    static readonly object Organic = Equal("sessionDefaultChannelGroup", "Organic Search");
    static object Positive(string field) => new { filter = new { fieldName = field, numericFilter = new { operation = "GREATER_THAN", value = new { doubleValue = 0 } } } };
    static object[] Named(IEnumerable<string> names) => names.Select(name => (object)new { name }).ToArray();

    class Answer { public required List<ReportRow> Rows; public required int Total; public required bool Limited; public required object Metadata; public JsonNode? Quota; public bool Complete => Rows.Count == Total; }

    async Task<Answer> Run(string token, string property, DateSpan dates, string[] dimensions, string[] metrics, object? filter, object? metricFilter, object[] order, int limit, int offset = 0)
    {
        var answer = await Request(token, $"{Data}/{property}:runReport", new
        {
            dateRanges = new[] { dates }, dimensions = Named(dimensions), metrics = Named(metrics), dimensionFilter = filter, metricFilter, offset = offset.ToString(), limit = limit.ToString(), orderBys = order, keepEmptyRows = false, returnPropertyQuota = true,
        });
        var meta = answer["metadata"];
        var restricted = meta?["schemaRestrictionResponse"]?["activeMetricRestrictions"].List().Select(r => r["metricName"].Text() ?? "").ToArray() ?? [];
        var rows = answer["rows"].List().Select(r =>
        {
            var (names, values) = (r["dimensionValues"].List().ToList(), r["metricValues"].List().ToList());
            if (names.Count != dimensions.Length || values.Count != metrics.Length) throw Unreadable;
            var row = new ReportRow();
            for (var i = 0; i < names.Count; i++) row[dimensions[i]] = names[i]["value"].Text() ?? "";
            // Google hides some figures from accounts without the right role; those are unknown, not zero.
            for (var i = 0; i < values.Count; i++) row[metrics[i]] = restricted.Contains(metrics[i]) ? null : double.TryParse(values[i]["value"].Text(), System.Globalization.CultureInfo.InvariantCulture, out var n) ? n : throw Unreadable;
            return row;
        }).ToList();
        var (loss, threshold, sampling) = (meta?["dataLossFromOtherRow"].Flag() ?? false, meta?["subjectToThresholding"].Flag() ?? false, meta?["samplingMetadatas"]);
        var limited = loss || threshold || restricted.Length > 0 || sampling.List().Any();
        return new()
        {
            Rows = rows, Total = answer["rowCount"].Int() ?? rows.Count, Limited = limited, Quota = answer["propertyQuota"]?.DeepClone(),
            Metadata = new { dataLossFromOtherRow = loss, subjectToThresholding = threshold, sampling = sampling?.DeepClone(), restrictedMetrics = restricted, emptyReason = meta?["emptyReason"].Text(), hasLimitedData = limited },
        };
    }

    public async Task<AnalyticsReport> Report(string projectId, Ask ask)
    {
        ask.Page.Check();
        var (c, token) = await Open(projectId);
        var dates = ReportDates.Resolve(ask.Page.StartDate, ask.Page.EndDate, c.PropertyTimeZone);
        var shape = ShapeOf(ask);
        if (ask.ComparePrevious && !(ask.Kind == "key_events" && shape.Breakdown == "event" || ask.Kind == "traffic_acquisition" && shape.Breakdown == "channel_group" || ask.Kind == "audience_breakdown" && shape.Breakdown != "country"))
            throw AnalyticsError.Invalid("Previous-period comparison is only available for event key events, channel-group acquisition, device audiences, and new-versus-returning audiences.");
        // Some notes below need every row, not only the page asked for.
        var whole = ask.ComparePrevious || ask.Kind is "ecommerce_performance" or "site_search" || shape.Breakdown == "source_medium";
        object? filter = ask.Kind == "site_search" ? new { andGroup = new { expressions = new[] { Equal("eventName", "view_search_results"), new { notExpression = Equal("searchTerm", "(not set)") } } } } : ask.Channel == "organic_search" ? Organic : null;
        object? metricFilter = ask.Kind == "key_events" ? Positive("keyEvents") : ask.Kind == "ecommerce_performance" && shape.Breakdown == "landing_page" && ask.OnlyWithTransactions ? Positive("transactions") : null;
        Task<Answer> Fetch(DateSpan span, int limit, int offset) => Run(token, c.PropertyId, span, shape.Dimensions, shape.Metrics, filter, metricFilter, [new { metric = new { metricName = shape.Order }, desc = true }], limit, offset);

        var (limitTo, skip) = (ask.Page.Limit, ask.Page.Offset);
        var current = Fetch(dates.Resolved, whole ? CompleteRows : limitTo, whole ? 0 : skip);
        var previous = ask.ComparePrevious ? Fetch(dates.Resolved.Previous(), CompleteRows, 0) : null;
        await Task.WhenAll(current, previous ?? Task.CompletedTask);
        var got = current.Result;
        var rows = !whole ? got.Rows : got.Complete || skip + limitTo <= got.Rows.Count ? got.Rows.Skip(skip).Take(limitTo).ToList() : (await Fetch(dates.Resolved, limitTo, skip)).Rows;
        var more = rows.Count > 0 && skip + rows.Count < got.Total;
        var (notes, activity, coverage) = Notes(ask, shape, got);
        return new()
        {
            Source = new(Id, c.PropertyId, c.PropertyDisplayName), Request = new(ask.Kind, dates.Requested, dates.Resolved, c.PropertyTimeZone, ask.Channel, shape.Breakdown, shape.Dimensions, shape.Metrics, limitTo, skip, c.PropertyCurrencyCode),
            TotalRowCount = got.Total, Rows = rows, PageInfo = new(skip, limitTo, more, more ? skip + rows.Count : null), HasLimitedData = got.Limited, ReportMetadata = got.Metadata, Quota = previous?.Result.Quota ?? got.Quota,
            Comparison = previous is null ? null : Compare(shape, got, previous.Result, dates.Resolved.Previous()), Diagnostics = notes, Activity = activity, DiagnosticCoverage = coverage,
            Warnings = [.. dates.Warnings, .. previous is not null && !(got.Complete && previous.Result.Complete) ? new[] { "comparison_incomplete" } : []],
        };
    }

    static object Compare(Shape shape, Answer now, Answer before, DateSpan previousDates)
    {
        string Key(ReportRow r) => Json.Write(shape.Dimensions.Select(d => r[d]));
        var (a, b) = (now.Rows.ToDictionary(Key), before.Rows.ToDictionary(Key));
        return new
        {
            previousDateRange = previousDates, dimensions = shape.Dimensions, metrics = shape.Metrics,
            rows = a.Keys.Union(b.Keys).Select(k => new
            {
                dimensions = shape.Dimensions.ToDictionary(d => d, d => (a.GetValueOrDefault(k) ?? b[k])[d]),
                metrics = shape.Metrics.ToDictionary(m => m, m => new Compared(AnalyticsOverview.Value(a.GetValueOrDefault(k), m), AnalyticsOverview.Value(b.GetValueOrDefault(k), m))),
            }),
            coverage = new { complete = now.Complete && before.Complete }, hasLimitedData = now.Limited || before.Limited,
        };
    }

    static double Sum(IEnumerable<ReportRow> rows, string metric) => rows.Sum(r => AnalyticsOverview.Value(r, metric) ?? 0);

    /// <summary>What the figures suggest is wrong with the tracking itself.</summary>
    static (List<Diagnostic>, object? Activity, object? Coverage) Notes(Ask ask, Shape shape, Answer got)
    {
        var reliable = got.Complete && !got.Limited;
        var notes = new List<Diagnostic>();
        if (ask.Kind == "traffic_acquisition" && shape.Breakdown == "source_medium")
        {
            if (reliable)
            {
                string Source(ReportRow r) => r["sessionSourceMedium"] as string ?? "";
                var (all, unset) = (Sum(got.Rows, "sessions"), Sum(got.Rows.Where(r => Source(r) == "(not set)"), "sessions"));
                if (all > 0 && unset / all >= 0.05) notes.Add(new("attribution_not_set_share_high", "warning", "A notable share of sessions has no source/medium attribution.", new { sessions = unset, totalSessions = all, share = unset / all }));
                var local = got.Rows.Where(r => IsInternal(Source(r))).ToList();
                if (Sum(local, "sessions") > 0) notes.Add(new("internal_referral_traffic_detected", "warning", "Local or private-network referral sources appear in acquisition data.", new { sessions = Sum(local, "sessions"), sources = local.Select(Source) }));
                var variants = got.Rows.Select(Source).Distinct().GroupBy(s => s.ToLowerInvariant()).Where(g => g.Count() > 1).Select(g => g.ToArray()).ToArray();
                if (variants.Length > 0) notes.Add(new("source_medium_case_variants_detected", "info", "Source/medium values differ only by letter casing.", new { variantGroups = variants }));
            }
            return (notes, null, new { complete = got.Complete, limitedData = got.Limited, fetchedRowCount = got.Rows.Count, totalRowCount = got.Total });
        }
        if (ask.Kind is not ("ecommerce_performance" or "site_search")) return (notes, null, null);
        var shop = ask.Kind == "ecommerce_performance";
        var evidence = (shop ? shape.Breakdown == "item" ? shape.Metrics : ["transactions", "purchaseRevenue"] : new[] { "eventCount" }).ToDictionary(m => m, m => Sum(got.Rows, m));
        var status = !reliable ? "unknown" : evidence.Values.Any(v => v > 0) ? "detected" : "none";
        var reason = status switch
        {
            "none" => shop ? "No matching ecommerce activity was reported for this period and channel." : "No measured site-search terms were reported for this period.",
            "unknown" => $"The fetched report is incomplete or limited, so {(shop ? "ecommerce" : "site-search")} activity cannot be determined.", _ => null,
        };
        if (status == "none") notes.Add(new(shop ? "no_ecommerce_activity" : "no_site_search_activity", "info", reason!, evidence));
        return (notes, new { status, evidence, reason }, null);
    }

    static bool IsInternal(string sourceMedium)
    {
        var host = sourceMedium.Split(" / ")[0].ToLowerInvariant().Replace("https://", "").Replace("http://", "").Trim('[', ']');
        if (!System.Net.IPAddress.TryParse(host, out var address)) { host = host.Split(':')[0]; System.Net.IPAddress.TryParse(host, out address); }
        return host == "localhost" || address is not null && host.Count(ch => ch == '.') == 3 | host.Contains(':') && !Crawl.PublicWeb.IsPublic(address);
    }

    public async Task<AnalyticsOverview> Overview(string projectId, string? start = null, string? end = null, string trend = "daily")
    {
        var (c, token) = await Open(projectId);
        var dates = ReportDates.Resolve(start, end, c.PropertyTimeZone);
        var bucket = trend == "weekly" ? "yearWeek" : "date";
        var found = await Task.WhenAll(Run(token, c.PropertyId, dates.Resolved, [], OverviewMetrics, Organic, null, [], 1), Run(token, c.PropertyId, dates.Resolved.Previous(), [], OverviewMetrics, Organic, null, [], 1),
            Run(token, c.PropertyId, dates.Resolved, [bucket], OverviewMetrics, Organic, null, [new { dimension = new { dimensionName = bucket } }], CompleteRows));
        // Google writes days as 20260131.
        if (bucket == "date") foreach (var row in found[2].Rows) if (row["date"] is string { Length: 8 } d) row["date"] = $"{d[..4]}-{d[4..6]}-{d[6..]}";
        var (now, before, limited) = (found[0].Rows.FirstOrDefault(), found[1].Rows.FirstOrDefault(), found.Any(f => f.Limited));
        var (events, old) = (AnalyticsOverview.Value(now, "keyEvents"), AnalyticsOverview.Value(before, "keyEvents"));
        return new()
        {
            Source = new(Id, c.PropertyId, c.PropertyDisplayName), Request = new(dates.Requested, dates.Resolved, dates.Resolved.Previous(), c.PropertyTimeZone, "organic_search", trend, c.PropertyCurrencyCode), Metrics = OverviewMetrics,
            Current = now, Previous = before, Trend = found[2].Rows, HasLimitedData = limited, Quota = found[2].Quota ?? found[0].Quota, Warnings = [.. dates.Warnings, .. found[2].Complete ? Array.Empty<string>() : ["trend_truncated"]],
            Diagnostics = !limited && events <= old / 2 && old >= 5 ? [new("key_events_sharp_decline", "warning", "Organic key events declined sharply compared with the previous equal-length period.", new { current = events, previous = old, percentChange = (events - old) / old })] : [],
        };
    }

    public Task<AnalyticsReport> LandingPages(string projectId, ReportPage page) => Report(projectId, new("landing_pages", page));
    public Task<AnalyticsReport> Acquisition(string projectId, ReportPage page, string breakdown = "channel_group") => Report(projectId, new("traffic_acquisition", page, "all", breakdown));
    public Task<AnalyticsReport> Conversions(string projectId, ReportPage page, string breakdown = "event", string channel = "organic_search") => Report(projectId, new("key_events", page, channel, breakdown));

    /// <summary>Whether the property is set up to measure what SEO work needs.</summary>
    public async Task<object> MeasurementHealth(string projectId)
    {
        var (c, token) = await Open(projectId);
        async Task<List<JsonNode>> List(string api, string child) => (await Request(token, $"{api}/{c.PropertyId}/{child}?pageSize=200"))[child].List().ToList();
        var streams = await List(AdminAlpha, "dataStreams");
        static string ShortId(JsonNode s) => s["name"].Text()?.Split('/').Last() ?? "";
        var web = new List<(object Shown, bool On, bool Search)>();
        foreach (var s in streams.Where(s => s["type"].Text() == "WEB_DATA_STREAM"))
        {
            var measured = await Request(token, $"{AdminAlpha}/{s["name"].Text()}/enhancedMeasurementSettings");
            web.Add((new { streamId = ShortId(s), displayName = s["displayName"].Text(), measurementId = s["webStreamData"]?["measurementId"].Text(), defaultUri = s["webStreamData"]?["defaultUri"].Text(), createTime = s["createTime"].Text(), updateTime = s["updateTime"].Text(), enhancedMeasurement = measured },
                measured["streamEnabled"].Flag() ?? false, measured["siteSearchEnabled"].Flag() ?? false));
        }
        var rest = await Task.WhenAll(List(Admin, "keyEvents"), List(Admin, "customDimensions"), List(Admin, "customMetrics"));
        var issues = new List<string>();
        if (web.Count == 0) issues.Add("no_web_stream");
        if (web.Count > 0 && web.All(w => !w.On)) issues.Add("enhanced_measurement_disabled");
        if (web.Count > 0 && web.All(w => !w.On || !w.Search)) issues.Add("site_search_measurement_disabled");
        if (rest[0].Count == 0) issues.Add("no_key_events_configured");
        return new
        {
            status = "ok", source = new AnalyticsSource("google_analytics_admin", c.PropertyId, c.PropertyDisplayName), issues, webStreams = web.Select(w => w.Shown), keyEvents = rest[0], customDefinitions = new { dimensions = rest[1], metrics = rest[2] },
            summary = new { dataStreamCount = streams.Count, webStreamCount = web.Count, keyEventCount = rest[0].Count, customDimensionCount = rest[1].Count, customMetricCount = rest[2].Count, issueCount = issues.Count },
            otherStreams = streams.Where(s => s["type"].Text() != "WEB_DATA_STREAM").Select(s => new { streamId = ShortId(s), type = s["type"].Text(), displayName = s["displayName"].Text() }),
        };
    }
}
