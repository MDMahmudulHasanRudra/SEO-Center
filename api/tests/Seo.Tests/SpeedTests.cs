using System.Net;
using System.Net.Http.Json;
using System.Text.Json.Nodes;
using Seo.Api.Providers;

namespace Seo.Tests;

public class SpeedTests(App app) : IClassFixture<App>
{
    static HttpResponseMessage Refuse(HttpStatusCode status, string message, string reason) =>
        new(status) { Content = JsonContent.Create(new { error = new { code = (int)status, message, details = new[] { new { reason } } } }) };

    static object Lighthouse(string url) => new
    {
        lighthouseResult = new
        {
            requestedUrl = url, finalUrl = url, lighthouseVersion = "13.0.0",
            categories = new Dictionary<string, object>
            {
                ["performance"] = new { score = 0.62, auditRefs = new[] { new { id = "image-delivery-insight" }, new { id = "cls-culprits-insight" } } },
                ["accessibility"] = new { score = 0.9, auditRefs = Array.Empty<object>() },
                ["best-practices"] = new { score = 1, auditRefs = Array.Empty<object>() },
                ["seo"] = new { score = 1, auditRefs = Array.Empty<object>() },
            },
            audits = new Dictionary<string, object>
            {
                ["largest-contentful-paint"] = new { score = 0.4, displayValue = "3.9 s", numericValue = 3900 },
                ["image-delivery-insight"] = new
                {
                    title = "Improve image delivery", description = "Smaller images.", score = 0, scoreDisplayMode = "metricSavings", metricSavings = new { LCP = 150, FCP = 0 },
                    details = new { type = "list", items = new[] { new { type = "table", items = new[] { new { url = "https://acme.test/big.png", wastedBytes = 9000 } } } } },
                },
                ["cls-culprits-insight"] = new
                {
                    title = "Layout shift culprits", description = "Things move.", score = 0, scoreDisplayMode = "numeric",
                    details = new { type = "checklist", items = new Dictionary<string, object> { ["a"] = new { label = "Has size", value = false }, ["b"] = new { label = "Fine", value = true } } },
                },
            },
        },
    };

    [Fact]
    public void Lighthouse_13_insights_are_read()
    {
        var node = System.Text.Json.JsonSerializer.SerializeToNode(Lighthouse("https://acme.test/"))!["lighthouseResult"]!;
        var report = LighthouseReport.Parse(node, "https://acme.test/", "mobile", "pagespeed-insights", null, null);
        Assert.Equal(62, report.Scores["performance"]);
        Assert.Null(report.Metrics["serverResponseTime"].NumericValue);
        var image = report.Issues.Single(i => i.AuditKey == "image-delivery-insight");
        Assert.Equal((150d, "warning"), (image.ImpactMs!.Value, image.Severity));
        Assert.Contains("big.png", Assert.Single(image.Items));
        Assert.Contains("Has size", Assert.Single(report.Issues.Single(i => i.AuditKey == "cls-culprits-insight").Items));
    }

    [Theory]
    [InlineData(400, "API key not valid. Please pass a valid API key.", "API_KEY_INVALID", GoogleRefusal.BadKey)]
    [InlineData(403, "PageSpeed Insights API has not been used in project 1 before or it is disabled.", "SERVICE_DISABLED", GoogleRefusal.NotEnabled)]
    [InlineData(403, "Requests to this API are blocked.", "API_KEY_SERVICE_BLOCKED", GoogleRefusal.NotAllowed)]
    [InlineData(429, "Quota exceeded.", "RATE_LIMIT_EXCEEDED", GoogleRefusal.Quota)]
    [InlineData(500, "Lighthouse returned error: FAILED_DOCUMENT_REQUEST.", "lighthouseError", GoogleRefusal.Other)]
    public void Refusals_are_told_apart(int status, string message, string reason, GoogleRefusal expected)
    {
        var body = System.Text.Json.JsonSerializer.SerializeToNode(new { error = new { message, errors = new[] { new { reason } } } });
        Assert.Equal(expected, PageSpeed.Why((HttpStatusCode)status, body));
    }

    [Fact]
    public void Visitor_numbers_are_rated_and_gaps_kept()
    {
        var current = JsonNode.Parse("""{"record":{"metrics":{"largest_contentful_paint":{"percentiles":{"p75":2400}},"cumulative_layout_shift":{"percentiles":{"p75":"0.30"}}}}}""");
        var history = JsonNode.Parse("""{"record":{"collectionPeriods":[{"lastDate":{"year":2026,"month":12,"day":5}},{"lastDate":{"year":2026,"month":12,"day":12}}],"metrics":{"largest_contentful_paint":{"percentilesTimeseries":{"p75s":[null,2400]}}}}}""");
        var data = PageSpeed.ReadVitals("site", current, history);
        Assert.Equal(["good", "poor"], data.Vitals.Select(v => v.Rating));
        Assert.Equal([null, 2400d], data.Vitals[0].History.Select(p => p.Value));
        Assert.Equal("2026-12-12", data.Vitals[0].History[1].Date);
    }

    [Fact]
    public async Task A_key_is_tested_saved_and_a_page_is_tested()
    {
        var enabled = false;
        app.Google.Answer = (url, body) =>
        {
            if (url.Contains("chromeuxreport")) return new HttpResponseMessage(HttpStatusCode.NotFound) { Content = new StringContent("{}") };
            if (!url.Contains("runPagespeed")) return null;
            if (!enabled) return Refuse(HttpStatusCode.Forbidden, "PageSpeed Insights API has not been used in project 1 before or it is disabled.", "SERVICE_DISABLED");
            if (url.Contains("broken")) return Refuse(HttpStatusCode.InternalServerError, "Lighthouse returned error: FAILED_DOCUMENT_REQUEST.", "lighthouseError");
            return Lighthouse("http://127.0.0.1/");
        };
        object save = new { id = "google-api", values = new Dictionary<string, string> { ["Google:ApiKey"] = "AIzaTestTestTestTestTestTestTestTest123" } };
        var refused = await app.Call("integrations/save", save);
        Assert.False((bool)refused["ok"]!);
        Assert.Contains("pagespeedonline", (string)refused["fix"]!);

        enabled = true;
        Assert.True((bool)(await app.Call("integrations/save", save))["ok"]!);

        async Task<JsonNode> Finished(string url)
        {
            Assert.True((bool)(await app.Call("speed/run", new { url }))["ok"]!);
            for (var i = 0; ; i++)
            {
                var overview = await app.Call("speed/overview");
                if (i > 150 || overview["runs"]!.AsArray().All(r => (string)r!["status"]! != "running")) return overview;
                await Task.Delay(200);
            }
        }

        var done = await Finished("http://127.0.0.1/");
        Assert.Equal("google", (string)done["source"]!);
        var runs = done["runs"]!.AsArray();
        Assert.Equal(2, runs.Count);
        Assert.All(runs, r => Assert.Equal(("done", 62), ((string)r!["status"]!, (int)r["performance"]!)));
        var report = await app.Call("speed/report", new { id = (string)runs[0]!["id"]! });
        Assert.NotEmpty(report["issues"]!.AsArray());

        var vitals = await app.Call("speed/vitals", new { url = "http://127.0.0.1/" });
        Assert.True((bool)vitals["ok"]!);
        Assert.Null(vitals["mobile"]);

        var failed = (await Finished("http://127.0.0.1/broken"))["runs"]!.AsArray().First(r => ((string)r!["url"]!).Contains("broken"))!;
        Assert.Equal("failed", (string)failed["status"]!);
        Assert.Contains("could not load", (string)failed["error"]!);
    }
}
