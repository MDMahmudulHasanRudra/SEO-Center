using System.Text.Json.Nodes;
using Seo.Api.Core;
using Seo.Api.Crawl;
using Seo.Api.Data;

namespace Seo.Api.Providers;

public class Plausible(SeoDb db, Secrets secrets, PublicWeb web) : KeyAnalytics(db, secrets, web)
{
    const string Organic = "Plausible's Organic Search channel: visits from a search engine with no paid click ID or paid UTM medium. It is Plausible's own grouping, so counts won't match Google Analytics exactly.";
    const string Goals = "Plausible's goals: the custom events and page visits set up as goals for the site. Conversion rate is the share of visitors who completed each goal.";
    static readonly object[] OrganicOnly = ["is", "visit:channel", new[] { "Organic Search" }];
    static readonly string[] Visits = ["visitors", "visits", "pageviews", "bounce_rate", "visit_duration"], Landing = ["visitors", "visits", "bounce_rate", "visit_duration"], Converted = ["visitors", "events", "conversion_rate"];
    static readonly Dictionary<string, string> Renamed = new() { ["bounce_rate"] = "bounceRate", ["visit_duration"] = "visitDuration", ["conversion_rate"] = "conversionRate" };
    static string[] Names(string[] metrics) => metrics.Select(m => Renamed.GetValueOrDefault(m, m)).ToArray();

    public override string Provider => "plausible";
    public override string Name => "Plausible";
    protected override string Noun => "site";
    protected override string ReconnectHint => "Connect Plausible again with a Stats API key that can read this site.";
    public override HeadlineMetric[] Headline => [new("visits", "Visits"), new("visitors", "Visitors"), new("pageviews", "Pageviews"), new("bounceRate", "Bounce rate", "percent")];
    public override string TrendLabel => "Visits";
    public override string TrendMetric => "visits";
    public override string ValueMetric(IReadOnlyCollection<ReportRow> joined) => "bounceRate";
    public override bool IgnoresWww => true;

    async Task<(List<ReportRow> Rows, int? Total)> Query(string host, string key, string site, DateSpan dates, string[] metrics, (string Field, string Name)[] by, object[]? filters = null, object[]? order = null, int? limit = null, int offset = 0)
    {
        var body = new Dictionary<string, object> { ["site_id"] = site, ["metrics"] = metrics, ["date_range"] = new[] { dates.StartDate, dates.EndDate }, ["dimensions"] = by.Select(d => d.Field).ToArray(), ["filters"] = filters is null ? [] : new object[] { filters } };
        if (filters is not null && filters[0] is object[]) body["filters"] = filters;
        if (order is not null) body["order_by"] = order;
        if (limit is not null) { body["pagination"] = new { limit, offset }; body["include"] = new { total_rows = true }; }
        var answer = await Request(key, await Origin(host) + "/api/v2/query", body);
        if (answer["results"] is not JsonArray results) throw Unreadable;
        return (results.OfType<JsonNode>().Select(r =>
        {
            var row = new ReportRow();
            for (var i = 0; i < by.Length; i++) row[by[i].Name] = r["dimensions"]?[i]?.ToString() ?? "";
            for (var i = 0; i < metrics.Length; i++) { var v = r["metrics"]?[i].Number(); row[Renamed.GetValueOrDefault(metrics[i], metrics[i])] = metrics[i] is "bounce_rate" or "conversion_rate" ? v / 100 : v; }
            return row;
        }).ToList(), answer["meta"]?["total_rows"].Int());
    }

    public async Task<string?> Connect(Ctx ctx, string host, string key, string site, string zone)
    {
        var today = ReportDates.Today(zone);
        var (origin, problem) = await Try(async () => { var o = await Origin(host); await Query(o, key, site, new(today, today), ["visitors"], []); return o; });
        if (problem is null) await Save(ctx, origin!, key, site, site, zone);
        return problem;
    }

    public override Task<AnalyticsOverview> Overview(string projectId, string? start, string? end, string trend) => Summary(projectId, start, end, trend, Names(Visits), Organic,
        async (a, dates) => (await Query(a.Host, a.Key, a.Site, dates, Visits, [], OrganicOnly)).Rows.FirstOrDefault() ?? new(),
        async (a, dates) => (await Query(a.Host, a.Key, a.Site, dates, Visits, [trend == "weekly" ? ("time:week", "weekStart") : ("time:day", "date")], OrganicOnly)).Rows);

    // Plausible can't list a page's host next to it, so each host is asked about separately.
    public override Task<AnalyticsReport> LandingPages(string projectId, ReportPage page) => Report(projectId, page, "landing_pages", "organic_search", null, ["hostName", "landingPage"], Names(Landing), Organic, async (a, dates) =>
    {
        var hosts = (await Query(a.Host, a.Key, a.Site, dates, ["visitors"], [("event:hostname", "host")], OrganicOnly)).Rows.Select(r => (string)r["host"]!).ToList();
        var found = await Task.WhenAll(hosts.Take(MaxHosts).Select(async host =>
        {
            var (rows, total) = await Query(a.Host, a.Key, a.Site, dates, Landing, [("visit:entry_page", "landingPage")], [OrganicOnly, new object[] { "is", "event:hostname", new[] { host } }], [new[] { "visitors", "desc" }, new[] { "visit:entry_page", "asc" }], page.Offset + page.Limit);
            foreach (var row in rows) row["hostName"] = host;
            return (rows, total: total ?? throw Unreadable);
        }));
        var all = found.SelectMany(f => f.rows).OrderByDescending(r => r["visitors"] as double? ?? 0).ThenBy(r => (string)r["landingPage"]!, StringComparer.Ordinal).ThenBy(r => (string)r["hostName"]!, StringComparer.Ordinal);
        return new(all.Skip(page.Offset).Take(page.Limit).ToList(), found.Sum(f => f.total), hosts.Count > MaxHosts ? ["hostnames_truncated"] : []);
    });

    async Task<Found> Grouped(Access a, DateSpan dates, ReportPage page, string[] metrics, (string, string)[] by, object[]? filters)
    {
        var (rows, total) = await Query(a.Host, a.Key, a.Site, dates, metrics, by, filters, null, page.Limit, page.Offset);
        return new(rows, total ?? throw Unreadable);
    }

    public override Task<AnalyticsReport> Acquisition(string projectId, ReportPage page, string breakdown)
    {
        (string, string Name)[] by = breakdown switch { "source_medium" => [("visit:source", "source"), ("visit:utm_medium", "utmMedium")], "campaign" => [("visit:utm_campaign", "utmCampaign")], _ => [("visit:channel", "channel")] };
        return Report(projectId, page, "traffic_acquisition", "all", breakdown, by.Select(b => b.Name).ToArray(), Names(Visits), null, (a, dates) => Grouped(a, dates, page, Visits, by, null));
    }

    public override Task<AnalyticsReport> Conversions(string projectId, ReportPage page, string breakdown, string channel)
    {
        if (breakdown != "event") throw Unsupported("Plausible's Stats API can't split goals by landing page. Call again with breakdown=event.");
        var organic = channel == "organic_search";
        return Report(projectId, page, "conversions", channel, "event", ["goal"], Names(Converted), organic ? $"{Goals} {Organic}" : Goals, (a, dates) => Grouped(a, dates, page, Converted, [("event:goal", "goal")], organic ? OrganicOnly : null));
    }
}
