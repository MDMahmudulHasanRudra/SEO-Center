using System.Text.Json.Nodes;
using Microsoft.AspNetCore.WebUtilities;
using Seo.Api.Core;
using Seo.Api.Crawl;
using Seo.Api.Data;

namespace Seo.Api.Providers;

public class Umami(SeoDb db, Secrets secrets, PublicWeb web) : KeyAnalytics(db, secrets, web)
{
    const string Cloud = "https://api.umami.is";
    const string Organic = "Umami's Organic Search channel: visits from a search engine (Google, Bing, DuckDuckGo, Ecosia, Baidu, MSN, Brave Search or Yandex) with no paid click ID or paid UTM medium. It is Umami's own grouping, so counts won't match Google Analytics exactly.";
    const string FromSearch = "Umami can't filter by channel, so these count visits that arrived from the search engines of its Organic Search channel, leaving out URLs with a paid click ID. They can differ slightly from the Organic Search totals, and Umami reports no bounce rate or time on site for them.";
    static readonly string[] Visits = ["visits", "visitors", "pageviews", "bounceRate", "avgVisitDuration"], Counts = ["visits", "visitors"];
    static readonly Dictionary<string, string?> SearchOnly = new()
    {
        ["referrer"] = @"re.baidu\.com|bing\.com|duckduckgo\.com|ecosia\.org|google\.|msn\.com|search\.brave\.com|yandex\.",
        ["query"] = "nre.ad_id=|aid=|dclid=|epik=|gclid=|li_fat_id=|msclkid=|ob_click_id=|pc_id=|rdt_cid=|scid=|ttclid=|twclid=|utm_medium=cpc|utm_medium=paid|utm_medium=paid_social|utm_source=google",
    };

    public override string Provider => "umami";
    public override string Name => "Umami";
    protected override string Noun => "website";
    protected override string ReconnectHint => "Connect Umami again with an API key from a user who can view this website.";
    public override HeadlineMetric[] Headline => [new("visits", "Visits"), new("visitors", "Visitors"), new("pageviews", "Pageviews"), new("bounceRate", "Bounce rate", "percent")];
    public override string TrendLabel => "Visitors";
    public override string TrendMetric => "visitors";
    public override string ValueMetric(IReadOnlyCollection<ReportRow> joined) => "visits";

    async Task<JsonNode> Get(string host, string key, string path, Dictionary<string, string?>? query = null)
    {
        var origin = await Origin(host);
        return await Request(key, QueryHelpers.AddQueryString(origin + (origin == Cloud ? "/v1" : "/api") + path, query ?? []));
    }

    static Dictionary<string, string?> Range(DateSpan dates, string zone)
    {
        long At(string day) => new DateTimeOffset(DateTime.Parse(day), TimeZoneInfo.FindSystemTimeZoneById(zone).GetUtcOffset(DateTime.Parse(day))).ToUnixTimeMilliseconds();
        return new() { ["startAt"] = At(dates.StartDate).ToString(), ["endAt"] = (At(SearchConsole.Shift(dates.EndDate, 1)) - 1).ToString(), ["timezone"] = zone };
    }

    static Dictionary<string, string?> With(Dictionary<string, string?> a, Dictionary<string, string?>? b) => b is null ? a : a.Concat(b).ToDictionary(x => x.Key, x => x.Value);

    async Task<List<JsonNode>> Metrics(Access a, DateSpan dates, string type, int limit = MaxRows + 1, Dictionary<string, string?>? filters = null) =>
        (await Get(a.Host, a.Key, $"/websites/{Uri.EscapeDataString(a.Site)}/metrics/expanded", With(With(Range(dates, a.Zone), new() { ["type"] = type, ["limit"] = limit.ToString() }), filters)) as JsonArray ?? throw Unreadable).OfType<JsonNode>().ToList();

    static ReportRow Full(JsonNode? row)
    {
        var visits = Num(row?["visits"]) ?? 0;
        return new() { ["visits"] = visits, ["visitors"] = Num(row?["visitors"]) ?? 0, ["pageviews"] = Num(row?["pageviews"]) ?? 0, ["bounceRate"] = visits > 0 ? Num(row?["bounces"]) / visits : null, ["avgVisitDuration"] = visits > 0 ? Num(row?["totaltime"]) / visits : null };
    }
    static ReportRow Short(JsonNode row) => new() { ["visits"] = Num(row["visits"]), ["visitors"] = Num(row["visitors"]) };
    static ReportRow Named(string dimension, JsonNode row, ReportRow values) { values[dimension] = row["name"].Text(); return values; }

    public record Website(string Id, string Name, string? Domain);
    static Website Site(JsonNode w) => new(w["id"].Text() ?? "", w["name"].Text() ?? "", w["domain"].Text());

    public async Task<(string? Host, List<Website>? Websites, string? Problem)> Websites(string host, string key)
    {
        var (found, problem) = await Try(async () =>
        {
            var sites = new List<Website>();
            for (var page = 1; page <= 10; page++)
            {
                var answer = await Get(host, key, "/websites", new() { ["includeTeams"] = "true", ["page"] = page.ToString(), ["pageSize"] = "100" });
                if (answer["data"] is not JsonArray rows) throw Unreadable;
                sites.AddRange(rows.OfType<JsonNode>().Select(Site));
                if (rows.Count == 0 || sites.Count >= answer["count"].Int()) break;
            }
            return Tuple.Create(await Origin(host), sites);
        });
        return (found?.Item1, found?.Item2, problem);
    }

    public async Task<string?> Connect(Ctx ctx, string host, string key, string website, string zone)
    {
        var (found, problem) = await Try(async () => Tuple.Create(await Origin(host), Site(await Get(host, key, $"/websites/{Uri.EscapeDataString(website)}"))));
        if (found is not null) await Save(ctx, found.Item1, key, found.Item2.Id, found.Item2.Name, zone);
        return problem;
    }

    public override Task<AnalyticsOverview> Overview(string projectId, string? start, string? end, string trend)
    {
        if (trend == "weekly") throw Unsupported("Umami reports organic visits by day only. Call again with trend=daily.");
        return Summary(projectId, start, end, trend, Visits, $"{Organic} The daily trend counts visitors from those search engines: {FromSearch}",
            async (a, dates) => Full((await Metrics(a, dates, "channel")).FirstOrDefault(r => r["name"].Text() == "organicSearch")),
            async (a, dates) => (await Get(a.Host, a.Key, $"/websites/{Uri.EscapeDataString(a.Site)}/pageviews", With(With(Range(dates, a.Zone), new() { ["unit"] = "day" }), SearchOnly)))["sessions"].List()
                .Select(p => new ReportRow { ["date"] = p["x"].Text()?[..10], ["visitors"] = Num(p["y"]) }).ToList());
    }

    static Found Cut(List<ReportRow> rows, ReportPage page, params string[] warnings) => new(rows.Skip(page.Offset).Take(page.Limit).ToList(), rows.Count, warnings);

    public override Task<AnalyticsReport> LandingPages(string projectId, ReportPage page) => Report(projectId, page, "landing_pages", "organic_search", null, ["hostName", "landingPage"], Counts, FromSearch, async (a, dates) =>
    {
        var hosts = (await Metrics(a, dates, "hostname", MaxHosts + 1, SearchOnly)).Select(h => h["name"].Text() ?? "").ToList();
        var found = await Task.WhenAll(hosts.Take(MaxHosts).Select(async host => (await Metrics(a, dates, "entry", filters: With(SearchOnly, new() { ["hostname"] = "eq." + host }))).Select(e => { var row = Named("landingPage", e, Short(e)); row["hostName"] = host; return row; })));
        return Cut(found.SelectMany(f => f).OrderByDescending(r => r["visits"] as double? ?? 0).ThenBy(r => r["hostName"] as string, StringComparer.Ordinal).ThenBy(r => r["landingPage"] as string, StringComparer.Ordinal).ToList(), page, hosts.Count > MaxHosts ? ["hostnames_truncated"] : []);
    });

    public override Task<AnalyticsReport> Acquisition(string projectId, ReportPage page, string breakdown)
    {
        var (type, name, metrics, note) = breakdown switch
        {
            "source_medium" => ("referrer", "referringDomain", Counts, "Umami counts the visits each referring domain brought, and reports no bounce rate or time on site for them. Direct visits have no referrer and aren't listed."),
            "campaign" => ("utmCampaign", "utmCampaign", Counts, "Umami counts the visits each UTM campaign brought, and reports no bounce rate or time on site for them. Visits without a campaign aren't listed."),
            _ => ("channel", "channel", Visits, (string?)null),
        };
        return Report(projectId, page, "traffic_acquisition", "all", breakdown, [name], metrics, note, async (a, dates) => Cut((await Metrics(a, dates, type)).Select(r => Named(name, r, type == "channel" ? Full(r) : Short(r))).ToList(), page));
    }

    public override Task<AnalyticsReport> Conversions(string projectId, ReportPage page, string breakdown, string channel)
    {
        if (channel == "organic_search") throw Unsupported("Umami can't split custom events by channel. Call again with channel=all.");
        if (breakdown != "event") throw Unsupported("Umami can't split custom events by landing page. Call again with breakdown=event.");
        return Report(projectId, page, "conversions", "all", "event", ["eventName"], ["eventCount", "visitors"], "Umami has no conversion flag, so these are the website's custom events, from every channel. Decide which of them are conversions.",
            async (a, dates) => Cut((await Metrics(a, dates, "event")).Select(r => Named("eventName", r, new() { ["eventCount"] = Num(r["pageviews"]), ["visitors"] = Num(r["visitors"]) })).ToList(), page));
    }
}
