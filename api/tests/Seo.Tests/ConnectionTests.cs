using System.Net;
using System.Text.Json.Nodes;
using Microsoft.EntityFrameworkCore;
using Seo.Api.Data;
using Seo.Api.Jobs;
using Seo.Api.Providers;

namespace Seo.Tests;

public class ConnectionTests(App app) : IClassFixture<App>
{
    static string Day(int back) => DateTime.UtcNow.Date.AddDays(-back).ToString("yyyy-MM-dd");

    [Fact]
    public async Task The_weekly_report_is_mailed_once_to_people_who_asked()
    {
        app.Google.Answer = (url, body) => SearchConsole(url, body) ?? Analytics(url, body);
        await app.ConnectGoogle("gsc");
        await app.Call("gsc/setGscSite", new { accountId = "g-1", siteUrl = "sc-domain:acme.test" });
        await app.Get<WeeklyReport>().Send();
        Assert.Empty(app.Mail.Messages);
        await app.Call("product-updates/setProductUpdatesOptIn", new { optIn = true });
        await app.Get<WeeklyReport>().Send();
        Assert.Equal("sent", app.Get<SeoDb>().WeeklyReportSends.Single().Status);
        var message = Assert.Single(app.Mail.Messages);
        Assert.Contains("owner@example.com", message);
        await app.Get<WeeklyReport>().Send();
        Assert.Single(app.Mail.Messages);
    }

    object? SearchConsole(string url, JsonNode? body)
    {
        if (url.EndsWith("/sites")) return new { siteEntry = new object[] { new { siteUrl = "sc-domain:acme.test", permissionLevel = "siteOwner" }, new { siteUrl = "https://other.com/", permissionLevel = "siteUnverifiedUser" } } };
        if (!url.Contains("searchAnalytics")) return null;
        var by = string.Join(",", body!["dimensions"]!.AsArray().Select(d => (string)d!));
        var recent = string.CompareOrdinal((string)body["endDate"]!, Day(10)) > 0;
        return new
        {
            rows = by switch
            {
                "date" => Enumerable.Range(3, 60).Select(i => Day(i)).Where(d => string.CompareOrdinal(d, (string)body["startDate"]!) >= 0 && string.CompareOrdinal(d, (string)body["endDate"]!) <= 0).Select(d => Row(recent ? 10 : 5, 100, 4, d)).ToArray(),
                "country" => [Row(8, 80, 3, "usa")],
                "query,page" => [Row(120, 900, 5.2, "red shoes", "https://acme.test/red"), Row(1, 10, 9, "red shoes", "https://acme.test/other"), Row(3, 400, 14, "shoe shop", "https://acme.test/"), Row(3, 400, 2, "acme", "https://acme.test/")],
                "query" => recent ? [Row(20, 200, 3, "gained"), Row(0, 50, 9, "faded")] : [Row(5, 100, 5, "gained"), Row(30, 60, 4, "lost")],
                "page" => [Row(50, 900, 6, "https://www.acme.test/red/"), Row(10, 300, 12, "https://acme.test/blue"), Row(5, 5000, 1.5, "https://acme.test/")],
                _ => Array.Empty<object>(),
            },
        };
    }
    static object Row(double clicks, double impressions, double position, params string[] keys) => new { keys, clicks, impressions, ctr = clicks / impressions, position };

    object? Analytics(string url, JsonNode? body)
    {
        if (url.Contains("accountSummaries")) return new { accountSummaries = new[] { new { displayName = "Acme Inc", propertySummaries = new[] { new { property = "properties/7", displayName = "Acme site" } } } } };
        if (url.EndsWith("/properties/7")) return new { name = "properties/7", displayName = "Acme site", timeZone = "Asia/Dhaka", currencyCode = "BDT" };
        if (url.Contains("enhancedMeasurementSettings")) return new { streamEnabled = true, siteSearchEnabled = false };
        if (url.Contains("dataStreams")) return new { dataStreams = new[] { new { name = "properties/7/dataStreams/9", type = "WEB_DATA_STREAM", displayName = "Web" } } };
        if (url.Contains("properties/7/")) return new { };
        if (!url.EndsWith(":runReport")) return null;
        var dimensions = body!["dimensions"]!.AsArray().Select(d => (string)d!["name"]!).ToArray();
        var metrics = body["metrics"]!.AsArray().Select(d => (string)d!["name"]!).ToArray();
        var keys = dimensions.Select(d => d switch { "date" => Day(2).Replace("-", ""), "hostName" => "acme.test", "landingPage" => "/red", "sessionSourceMedium" => "(not set)", _ => "x" });
        return new { rows = new[] { new { dimensionValues = keys.Select(value => new { value }), metricValues = metrics.Select(m => new { value = m == "engagementRate" ? "0.5" : "40" }) } }, rowCount = 1, metadata = new { } };
    }

    [Fact]
    public async Task Google_connects_reports_and_disconnects()
    {
        app.Google.Answer = (url, body) => SearchConsole(url, body) ?? Analytics(url, body);
        Assert.Equal("/back?x=1", await app.ConnectGoogle("gsc"));
        Assert.Equal("/auth-error?error=state_mismatch", (await app.Web.GetAsync("/api/gsc/oauth/callback?code=x&state=made-up")).Headers.Location!.ToString());

        var account = (await app.Call("gsc/listGscSites"))["accounts"]![0]!;
        Assert.Equal("person@example.com", (string)account["email"]!);
        Assert.False((bool)account["sites"]![1]!["selectable"]!);
        Assert.Equal(HttpStatusCode.Forbidden, (await app.Try("gsc/setGscSite", new { accountId = "g-1", siteUrl = "https://other.com/" })).Status);
        await app.Call("gsc/setGscSite", new { accountId = "g-1", siteUrl = "sc-domain:acme.test" });
        Assert.True((bool)(await app.Call("gsc/getGscConnection"))["connected"]!);

        var report = await app.Call("searchPerformance/getSearchPerformanceReport", new { dateRange = "last_7_days" });
        Assert.Equal(70, (double)report["totals"]!["clicks"]!);
        Assert.Equal(35, (double)report["prevTotals"]!["clicks"]!);
        Assert.Equal(7, report["trend"]!.AsArray().Count);
        Assert.False((bool)report["brandClassified"]!);

        // The better-ranked page stands for the search, and position 2 is no opportunity.
        var found = (await app.Call("searchPerformance/getSearchPerformanceOpportunities"))["rows"]!.AsArray();
        Assert.Equal(["https://acme.test/red", "https://acme.test/"], found.Select(r => (string)r!["page"]!));

        var changes = await app.Call("searchPerformance/getSearchPerformanceChanges", new { dateRange = "last_7_days" });
        Assert.Equal("gained", (string)changes["gained"]![0]!["key"]!);
        Assert.Equal("lost", (string)changes["lost"]![0]!["key"]!);
        Assert.Equal(2, (int)(await app.Call("searchPerformance/getSearchPerformanceTable", new { dateRange = "last_7_days" }))["totalCount"]!);
        await app.Call("searchPerformance/getSearchPerformanceDetail", new { key = "gained" });
        Assert.Equal(2, (await app.Call("searchPerformance/exportSearchPerformanceTable", new { dateRange = "last_7_days" }))["rows"]!.AsArray().Count);

        var ideas = await app.Call("keywords/getKeywordSuggestions");
        Assert.Equal("red shoes", (string)ideas["goalKeyword"]!["keyword"]!);
        Assert.Equal(["close_to_top_three", "close_to_page_one"], ideas["suggestions"]!.AsArray().Select(s => (string)s!["reason"]!));

        Assert.Equal("/back?x=1", await app.ConnectGoogle("ga4"));
        Assert.Equal("Acme site", (string)(await app.Call("ga4/listGa4Properties"))["accounts"]![0]!["properties"]![0]!["displayName"]!);
        await app.Call("ga4/setGa4Property", new { accountId = "g-1", propertyId = "properties/7" });
        var visits = await app.Call("analytics/getAnalyticsDashboardReport");
        Assert.Equal((28, 40d, "google_analytics"), (visits["trend"]!.AsArray().Count, (double)visits["headline"]!, (string)visits["provider"]!));
        Assert.Equal(40, visits["trend"]!.AsArray().Sum(d => (double)d!["value"]!));

        var ga4 = app.Get<Ga4>();
        foreach (var kind in new[] { "landing_pages", "page_performance", "key_events", "traffic_acquisition", "ecommerce_performance", "site_search", "audience_breakdown" }) Assert.Equal(1, (await ga4.Report(app.ProjectId, new(kind, new()))).TotalRowCount);
        Assert.Contains((await ga4.Report(app.ProjectId, new("traffic_acquisition", new(), "all", "source_medium"))).Diagnostics, d => d.Code == "attribution_not_set_share_high");
        Assert.NotNull((await ga4.Report(app.ProjectId, new("key_events", new(), ComparePrevious: true))).Comparison);
        await Assert.ThrowsAsync<AnalyticsError>(() => ga4.Report(app.ProjectId, new("landing_pages", new(), ComparePrevious: true)));
        Assert.Equal(["site_search_measurement_disabled", "no_key_events_configured"], JsonNode.Parse(Seo.Api.Core.Json.Write(await ga4.MeasurementHealth(app.ProjectId)))!["issues"]!.AsArray().Select(i => (string)i!));
        var pages = JsonNode.Parse(Seo.Api.Core.Json.Write(await app.Get<Seo.Api.Features.Analytics>().Opportunities(app.ProjectId, null, null)))!;
        Assert.Equal(2, (int)pages["totalCandidateRows"]!);

        await app.Get<SearchAlerts>().Run();
        await using (var db = app.Get<SeoDb>()) Assert.Equal("watching", (await db.SearchNotificationStates.SingleAsync()).Decline);

        // Once the person withdraws access at Google, pages offer to connect again instead of failing.
        await using (var db = app.Get<SeoDb>()) await db.Accounts.Where(a => a.ProviderId.StartsWith("google")).ExecuteUpdateAsync(s => s.SetProperty(a => a.AccessTokenExpiresAt, DateTime.UtcNow.AddMinutes(-5)));
        app.Google.Revoked = true;
        Assert.False((bool)(await app.Call("searchPerformance/getSearchPerformanceReport"))["connected"]!);
        Assert.False((bool)(await app.Call("analytics/getAnalyticsDashboardReport"))["connected"]!);
        Assert.True((bool)(await app.Call("gsc/listGscSites"))["accounts"]![0]!["requiresReconnect"]!);
        app.Google.Revoked = false;

        Assert.Equal(1, (int)(await app.Call("googleAccounts/getGoogleAccountRemovalImpact", new { provider = "gsc", accountId = "g-1" }))["projectCount"]!);
        await app.Call("googleAccounts/removeGoogleAccount", new { provider = "gsc", accountId = "g-1", confirmed = true });
        Assert.False((bool)(await app.Call("gsc/getGscConnection"))["connected"]!);
        Assert.DoesNotContain(app.Google.Asked, u => u.Contains("/revoke")); // Analytics still uses this account.
        await app.Call("googleAccounts/removeGoogleAccount", new { provider = "ga4", accountId = "g-1", confirmed = true });
        Assert.Contains(app.Google.Asked, u => u.Contains("/revoke"));
    }

    [Fact]
    public async Task Tools_with_a_key_connect_and_report()
    {
        app.Tools = (request, body) => request.Path.Value switch
        {
            "/api/v2/query" => new { results = new[] { new { dimensions = body!["dimensions"]!.AsArray().Select(d => (string)d! switch { "time:day" => Day(2), "event:hostname" => "acme.test", _ => "/red" }), metrics = body["metrics"]!.AsArray().Select(_ => 50) } }, meta = new { total_rows = 1 } },
            "/api/projects/" => new { results = new[] { new { id = 5, name = "Shop" } }, next = (string?)null },
            "/api/projects/5/" => new { id = 5, name = "Shop", timezone = "UTC" },
            "/api/projects/5/query/" => Hog((string)body!["query"]!["query"]!),
            "/api/websites" => new { data = new[] { Site }, count = 1 },
            var p when p!.EndsWith("/metrics/expanded") => new[] { new { name = request.Query["type"] == "channel" ? "organicSearch" : request.Query["type"] == "hostname" ? "acme.test" : "/red", pageviews = "30", visitors = "9", visits = "10", bounces = "4", totaltime = "600" } },
            var p when p!.EndsWith("/pageviews") => new { sessions = new[] { new { x = Day(2) + " 00:00:00", y = 9 } } },
            var p when p!.StartsWith("/api/websites/") => Site,
            _ => null,
        };
        var (host, key) = (app.ToolsUrl, "phx_goodkey12345");
        Assert.Equal("key_rejected", (string)(await app.Call("plausible/connectPlausible", new { host, apiKey = "a-wrong-key-123", siteDomain = "acme.test", timeZone = "UTC" }))["problem"]!);
        Assert.Equal("unreachable", (string)(await app.Call("plausible/connectPlausible", new { host = "http://127.0.0.1:9", apiKey = key, siteDomain = "acme.test", timeZone = "UTC" }))["problem"]!);

        Assert.True((bool)(await app.Call("plausible/connectPlausible", new { host, apiKey = key, siteDomain = "Acme.test", timeZone = "Asia/Dhaka" }))["ok"]!);
        await Check("plausible", 50, ["Visits", "Visitors", "Pageviews", "Bounce rate"]);
        Assert.Equal("Shop", (string)(await app.Call("posthog/listPosthogProjects", new { host, apiKey = key }))["projects"]![0]!["name"]!);
        Assert.True((bool)(await app.Call("posthog/connectPosthog", new { host, apiKey = key, posthogProjectId = "5" }))["ok"]!);
        await Check("posthog", 12, ["Sessions", "Visitors", "Pageviews", "Bounce rate"]);
        Assert.Equal("Acme", (string)(await app.Call("umami/listUmamiWebsites", new { host, apiKey = key }))["websites"]![0]!["name"]!);
        Assert.True((bool)(await app.Call("umami/connectUmami", new { host, apiKey = key, websiteId = Site.id, timeZone = "UTC" }))["ok"]!);
        await Check("umami", 10, ["Visits", "Visitors", "Pageviews", "Bounce rate"]);

        foreach (IVisitorAnalytics tool in new IVisitorAnalytics[] { app.Get<Plausible>(), app.Get<Posthog>(), app.Get<Umami>() })
        {
            var landing = await tool.LandingPages(app.ProjectId, new());
            Assert.Equal(("acme.test", "/red"), (landing.Rows[0]["hostName"]?.ToString(), landing.Rows[0]["landingPage"]?.ToString()));
            foreach (var breakdown in new[] { "channel_group", "source_medium", "campaign" }) Assert.Single((await tool.Acquisition(app.ProjectId, new(), breakdown)).Rows);
            Assert.Single((await tool.Conversions(app.ProjectId, new(), channel: "all")).Rows);
        }

        Assert.Equal("5", (string)(await app.Call("posthog/getPosthogConnection"))["apiKeyHint"]!.ToString()[^1..]);
        await app.Call("analytics/setActiveAnalyticsProvider", new { provider = "plausible" });
        Assert.Equal("plausible", (string)(await app.Call("analytics/getProjectAnalyticsSources"))["active"]!);
        foreach (var name in new[] { "Plausible", "Posthog", "Umami" }) await app.Call($"{name.ToLower()}/disconnect{name}");
        Assert.Empty((await app.Call("analytics/getProjectAnalyticsSources"))["connected"]!.AsArray());
    }

    static readonly (string id, string name, string domain) SiteFacts = ("0b8f6c1e-4b7a-4a57-9a42-0d6d0a5f1c11", "Acme", "acme.test");
    static readonly dynamic Site = new { SiteFacts.id, SiteFacts.name, SiteFacts.domain };

    static object Hog(string sql)
    {
        if (sql.Contains("AS total")) return new { columns = new[] { "total" }, results = new object[] { new object[] { 1 } } };
        if (sql == "SELECT 1") return new { columns = new[] { "1" }, results = new object[] { new object[] { 1 } } };
        var names = System.Text.RegularExpressions.Regex.Matches(sql, @" AS (\w+)").Select(m => m.Groups[1].Value).Distinct().ToArray();
        return new { columns = names, results = new[] { names.Select(n => (object)(n switch { "date" => Day(2), "hostName" => "acme.test", "landingPage" => "/red", "eventName" or "channel" or "referringDomain" or "utmSource" or "utmMedium" or "utmCampaign" => "x", _ => "12" })) } };
    }

    async Task Check(string provider, double headline, string[] labels)
    {
        var report = await app.Call("analytics/getAnalyticsDashboardReport");
        Assert.Equal((provider, headline), ((string)report["provider"]!, (double)report["headline"]!));
        Assert.Equal(labels, report["metrics"]!.AsArray().Select(m => (string)m!["label"]!));
        Assert.True(report["trend"]!.AsArray().Any(d => (double)d!["value"]! > 0));
    }

    [Fact]
    public void Alerts_wait_for_a_second_bad_day_and_do_not_repeat()
    {
        Dictionary<string, double> Weeks(double now, double last, double older) => Enumerable.Range(0, 28).ToDictionary(i => Seo.Api.Providers.SearchConsole.Shift("2026-05-10", -i), i => i < 7 ? now : i < 14 ? last : older);
        var bad = Weeks(5, 20, 20);
        var first = SearchAlerts.Compare(bad, "2026-05-10", null)!.Value;
        Assert.Equal(("pending", null), (first.Next.Decline, first.Notice?.Kind));
        var second = SearchAlerts.Compare(bad, "2026-05-10", first.Next with { EndDate = "2026-05-09" })!.Value;
        Assert.Equal(("active", "decline"), (second.Next.Decline, second.Notice?.Kind));
        Assert.Null(SearchAlerts.Compare(bad, "2026-05-10", second.Next with { EndDate = "2026-05-09" })!.Value.Notice);
        Assert.Equal("win", SearchAlerts.Compare(Weeks(40, 20, 20), "2026-05-10", null)!.Value.Notice?.Kind);
        Assert.Null(SearchAlerts.Compare(Weeks(40, 20, 45), "2026-05-10", null)!.Value.Notice);
        Assert.Null(SearchAlerts.Compare(new Dictionary<string, double> { ["2026-05-10"] = 1 }, "2026-05-10", null));
    }
}
