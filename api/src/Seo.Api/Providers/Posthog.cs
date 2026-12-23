using System.Text.Json.Nodes;
using Seo.Api.Core;
using Seo.Api.Crawl;
using Seo.Api.Data;

namespace Seo.Api.Providers;

public class Posthog(SeoDb db, Secrets secrets, PublicWeb web) : KeyAnalytics(db, secrets, web)
{
    const string Organic = "PostHog's Organic Search channel: sessions whose $channel_type is 'Organic Search' (a search-engine referrer with no paid click ID or paid UTM medium). It is PostHog's own grouping, so counts won't match Google Analytics exactly.";
    const string Events = "PostHog has no conversion flag, so these are the project's custom events (names not starting with $) sent from a browser session. Decide which of them are conversions.";
    static readonly string[] Sessions = ["sessions", "visitors", "pageviews", "bounceRate", "avgSessionDuration"];
    const string SessionSql = "count() AS sessions, uniq(distinct_id) AS visitors, sum($pageview_count) AS pageviews, avg($is_bounce) AS bounceRate, avg($session_duration) AS avgSessionDuration";
    const string OrganicSql = "$channel_type = 'Organic Search'";

    public override string Provider => "posthog";
    public override string Name => "PostHog";
    protected override string Noun => "project";
    protected override string ReconnectHint => "Connect PostHog again with a key that has query:read and project:read access.";
    public override HeadlineMetric[] Headline => [new("sessions", "Sessions"), new("visitors", "Visitors"), new("pageviews", "Pageviews"), new("bounceRate", "Bounce rate", "percent")];
    public override string TrendLabel => "Sessions";
    public override string TrendMetric => "sessions";
    public override string ValueMetric(IReadOnlyCollection<ReportRow> joined) => "bounceRate";

    // Dates and the zone are checked before they get here; nothing a person types freely goes into a query.
    static string Within(string column, DateSpan dates, string zone) => $"{column} >= toDateTime('{dates.StartDate} 00:00:00', '{zone}') AND {column} < toDateTime('{SearchConsole.Shift(dates.EndDate, 1)} 00:00:00', '{zone}')";

    async Task<List<ReportRow>> Query(string host, string key, string project, string sql)
    {
        var answer = await Request(key, $"{await Origin(host)}/api/projects/{Uri.EscapeDataString(project)}/query/", new { query = new { kind = "HogQLQuery", query = sql } });
        if (answer["columns"] is not JsonArray columns || answer["results"] is not JsonArray rows) throw Unreadable;
        return rows.OfType<JsonArray>().Select(r => columns.Select((c, i) => (Name: c.Text() ?? "", Value: r[i])).ToDictionary(x => x.Name, x => (object?)x.Value)).ToList();
    }

    static ReportRow Clean(ReportRow row, string[] dimensions, string[] metrics)
    {
        var clean = new ReportRow();
        foreach (var name in dimensions) clean[name] = (row.GetValueOrDefault(name) as JsonNode)?.ToString();
        foreach (var name in metrics) clean[name] = Num(row.GetValueOrDefault(name) as JsonNode);
        return clean;
    }

    public record ProjectChoice(long Id, string Name);

    public async Task<(string? Host, List<ProjectChoice>? Projects, string? Problem)> Projects(string host, string key)
    {
        var (found, problem) = await Try(async () =>
        {
            var origin = await Origin(host);
            var projects = new List<ProjectChoice>();
            for (var offset = 0; offset < 1000; offset += 100)
            {
                var answer = await Request(key, $"{origin}/api/projects/?limit=100&offset={offset}");
                if (answer["results"] is not JsonArray rows) throw Unreadable;
                projects.AddRange(rows.OfType<JsonNode>().Select(p => new ProjectChoice((long)(p["id"].Number() ?? 0), p["name"].Text() ?? "")));
                if (answer["next"].Text() is null || rows.Count < 100) break;
            }
            return Tuple.Create(origin, projects);
        });
        return (found?.Item1, found?.Item2, problem);
    }

    public async Task<string?> Connect(Ctx ctx, string host, string key, string project)
    {
        var (found, problem) = await Try(async () =>
        {
            var origin = await Origin(host);
            var details = await Request(key, $"{origin}/api/projects/{Uri.EscapeDataString(project)}/");
            await Query(origin, key, project, "SELECT 1");
            return Tuple.Create(origin, details["name"].Text() ?? project, details["timezone"].Text() ?? "UTC");
        });
        if (found is not null) await Save(ctx, found.Item1, key, project, found.Item2, found.Item3);
        return problem;
    }

    public override Task<AnalyticsOverview> Overview(string projectId, string? start, string? end, string trend) => Summary(projectId, start, end, trend, Sessions, Organic,
        async (a, dates) => Clean((await Query(a.Host, a.Key, a.Site, $"SELECT {SessionSql} FROM sessions WHERE {Within("$start_timestamp", dates, a.Zone)} AND {OrganicSql}")).FirstOrDefault() ?? new(), [], Sessions),
        async (a, dates) =>
        {
            var (name, bucket) = ("date", $"toDate(toTimeZone($start_timestamp, '{a.Zone}'))");
            if (trend == "weekly") (name, bucket) = ("weekStart", $"toStartOfWeek({bucket}, 1)");
            return (await Query(a.Host, a.Key, a.Site, $"SELECT {bucket} AS {name}, {SessionSql} FROM sessions WHERE {Within("$start_timestamp", dates, a.Zone)} AND {OrganicSql} GROUP BY {name} ORDER BY {name} LIMIT {MaxTrend + 1}")).Select(r => Clean(r, [name], Sessions)).ToList();
        });

    Task<AnalyticsReport> Grouped(string projectId, ReportPage page, string kind, string channel, string? breakdown, (string Name, string Sql)[] by, string[] metrics, string metricSql, string from, Func<DateSpan, string, string> where, string? definition)
    {
        var names = by.Select(b => b.Name).ToArray();
        return Report(projectId, page, kind, channel, breakdown, names, metrics, definition, async (a, dates) =>
        {
            var (select, group, filter) = (string.Join(", ", by.Select(b => $"{b.Sql} AS {b.Name}")), string.Join(", ", names), where(dates, a.Zone));
            var rows = Query(a.Host, a.Key, a.Site, $"SELECT {select}, {metricSql} FROM {from} WHERE {filter} GROUP BY {group} ORDER BY {metrics[0]} DESC, {group} LIMIT {page.Offset + page.Limit}");
            var total = Query(a.Host, a.Key, a.Site, $"SELECT count() AS total FROM (SELECT {select} FROM {from} WHERE {filter} GROUP BY {group} LIMIT {MaxRows + 1})");
            await Task.WhenAll(rows, total);
            var found = rows.Result.Skip(page.Offset).Select(r => Clean(r, names, metrics)).ToList();
            return new(found, (int)(Num(total.Result.FirstOrDefault()?.GetValueOrDefault("total") as JsonNode) ?? found.Count));
        });
    }

    public override Task<AnalyticsReport> LandingPages(string projectId, ReportPage page) => Grouped(projectId, page, "landing_pages", "organic_search", null, [("hostName", "$entry_hostname"), ("landingPage", "$entry_pathname")], Sessions, SessionSql, "sessions",
        (dates, zone) => $"{Within("$start_timestamp", dates, zone)} AND {OrganicSql}", Organic);

    public override Task<AnalyticsReport> Acquisition(string projectId, ReportPage page, string breakdown) => Grouped(projectId, page, "traffic_acquisition", "all", breakdown, breakdown switch
    {
        "source_medium" => [("referringDomain", "$entry_referring_domain"), ("utmSource", "$entry_utm_source"), ("utmMedium", "$entry_utm_medium")], "campaign" => [("utmCampaign", "$entry_utm_campaign")], _ => [("channel", "$channel_type")],
    }, Sessions, SessionSql, "sessions", (dates, zone) => Within("$start_timestamp", dates, zone), null);

    public override Task<AnalyticsReport> Conversions(string projectId, ReportPage page, string breakdown, string channel)
    {
        (string, string)[] by = breakdown == "event" ? [("eventName", "event")] : [("eventName", "event"), ("hostName", "session.$entry_hostname"), ("landingPage", "session.$entry_pathname")];
        var organic = channel == "organic_search";
        return Grouped(projectId, page, "conversions", channel, breakdown, by, ["eventCount", "users"], "count() AS eventCount, uniq(person_id) AS users", "events",
            (dates, zone) => $"{Within("timestamp", dates, zone)} AND NOT startsWith(event, '$') AND notEmpty($session_id){(organic ? $" AND session.{OrganicSql}" : "")}", organic ? $"{Events} {Organic}" : Events);
    }
}
