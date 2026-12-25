using System.Net;
using System.Net.Http.Json;
using System.Text.Json.Nodes;
using Microsoft.AspNetCore.Builder;
using Microsoft.AspNetCore.Hosting;
using Microsoft.AspNetCore.Http;
using Microsoft.AspNetCore.TestHost;
using Microsoft.Extensions.DependencyInjection;
using Seo.Api.Core;
using Seo.Api.Data;
using Seo.Api.Data.Entities;

namespace Seo.Tests;

/// <summary>Whole runs, start to end: a website check of a tiny site with known faults, and an AI visibility check on sample data.</summary>
public class AuditFlowTests(App app) : IClassFixture<App>
{
    // Every page is healthy except for the one fault its name says.
    static string Html(string name, string? title = null, string? description = null, string extra = "", string links = "", string head = "") => $"""
        <!doctype html><html lang="en"><head>{(title == "" ? "" : $"<title>{title ?? $"The {name} page of the shop"}</title>")}
        {(description == "" ? "" : $"""<meta name="description" content="{description ?? $"Everything about {name}: this sentence describes the page well enough for any search result list."}">""")}{head}</head>
        <body><h1>{name}</h1><p>{string.Join(' ', Enumerable.Range(0, 200).Select(i => $"{name}{(char)('a' + i % 26)}{(char)('a' + i / 26)}"))}</p>{extra}<a href="/">Home</a>{links}</body></html>
        """;

    static readonly string[] Linked = ["clean", "no-title", "twin-a", "twin-b", "no-desc", "has-broken-link", "no-alt", "hidden", "old", "hop1"];

    static async Task<WebApplication> Site()
    {
        var builder = WebApplication.CreateSlimBuilder();
        builder.WebHost.UseUrls("http://127.0.0.1:0");
        var site = builder.Build();
        void Page(string path, string html) => site.MapGet(path, () => Results.Content(html, "text/html"));
        Page("/", Html("home", links: string.Concat(Linked.Select(p => $"""<a href="/{p}">{p}</a>"""))));
        Page("/clean", Html("clean", extra: """<img src="/pic.png" alt="A red shoe">"""));
        Page("/no-title", Html("untitled", title: ""));
        Page("/twin-a", Html("alpha", title: "Two pages share this title"));
        Page("/twin-b", Html("bravo", title: "Two pages share this title"));
        Page("/no-desc", Html("plain", description: ""));
        Page("/has-broken-link", Html("linker", links: """<a href="/gone">Gone</a>"""));
        Page("/no-alt", Html("picture", extra: """<img src="/pic.png">"""));
        Page("/hidden", Html("secret", head: """<meta name="robots" content="noindex">"""));
        Page("/new", Html("moved"));
        Page("/final", Html("landing"));
        site.MapGet("/old", () => Results.Redirect("/new", permanent: true));
        site.MapGet("/hop1", () => Results.Redirect("/hop2", permanent: true));
        site.MapGet("/hop2", () => Results.Redirect("/final", permanent: true));
        site.MapGet("/gone", () => Results.NotFound());
        await site.StartAsync();
        return site;
    }

    const string SpeedIssue = "Improve image delivery";

    static object Lighthouse(string url) => new
    {
        lighthouseResult = new
        {
            requestedUrl = url, finalUrl = url, lighthouseVersion = "13.0.0",
            categories = new Dictionary<string, object>
            {
                ["performance"] = new { score = 0.62, auditRefs = new[] { new { id = "image-delivery-insight" } } },
                ["accessibility"] = new { score = 0.9, auditRefs = Array.Empty<object>() },
                ["best-practices"] = new { score = 1, auditRefs = Array.Empty<object>() },
                ["seo"] = new { score = 1, auditRefs = Array.Empty<object>() },
            },
            audits = new Dictionary<string, object>
            {
                ["image-delivery-insight"] = new
                {
                    title = SpeedIssue, description = "Smaller images.", score = 0, scoreDisplayMode = "metricSavings", metricSavings = new { LCP = 150 },
                    details = new { type = "table", items = new[] { new { url = "https://acme.test/big.png", wastedBytes = 9000 } } },
                },
            },
        },
    };

    async Task<JsonNode> Until(string function, object input, Func<JsonNode, bool> done)
    {
        for (var i = 0; ; i++)
        {
            var answer = await app.Call(function, input);
            if (done(answer)) return answer;
            Assert.True(i < 600, $"{function} did not finish: {answer.ToJsonString()}");
            await Task.Delay(200);
        }
    }

    [Fact]
    public async Task A_website_check_reports_every_planted_fault_and_its_speed_results()
    {
        app.Google.Answer = (url, _) => url.Contains("runPagespeed") ? Lighthouse("http://127.0.0.1/") : null;
        Assert.True((bool)(await app.Call("integrations/save", new { id = "google-api", values = new Dictionary<string, string> { ["Google:ApiKey"] = "not-a-real-key-only-for-this-test" } }))["ok"]!);
        await using var site = await Site();
        var root = site.Urls.First();

        var auditId = (string)(await app.Call("audit/startAudit", new { startUrl = root, maxPages = 30 }))["auditId"]!;
        // While it crawls, the screen lists the pages read so far.
        for (var i = 0; (await app.Call("audit/getCrawlProgress", new { auditId })).AsArray().Count == 0; i++) { Assert.True(i < 600); await Task.Delay(50); }
        var status = await Until("audit/getAuditStatus", new { auditId }, s => (string)s["status"]! != "running");
        Assert.Equal("completed", (string)status["status"]!);
        Assert.Equal((15, 15), ((int)status["pagesCrawled"]!, (int)status["pagesTotal"]!));
        // Ten page shapes, phone and computer.
        Assert.Equal((20, 20, 0), ((int)status["lighthouseTotal"]!, (int)status["lighthouseCompleted"]!, (int)status["lighthouseFailed"]!));

        string Path(JsonNode? url) => new Uri((string)url!).AbsolutePath;
        var pages = (await app.Call("audit/getAuditPages", new { auditId, pageSize = 2000 }))["rows"]!.AsArray().ToDictionary(p => Path(p!["url"]), p => p!);
        Assert.Equal(Linked.Select(p => "/" + p).Concat(["/", "/gone", "/new", "/hop2", "/final"]).Order(), pages.Keys.Order());
        Assert.Equal(404, (int)pages["/gone"]["statusCode"]!);
        // One redirect is listed with where it goes; only a chain is a problem.
        Assert.Equal((301, "/new"), ((int)pages["/old"]["statusCode"]!, Path(pages["/old"]["redirectUrl"])));
        Assert.Equal((1, 1), ((int)pages["/no-alt"]["imagesMissingAlt"]!, (int)pages["/no-alt"]["imagesTotal"]!));
        Assert.Equal((0, 1), ((int)pages["/clean"]["imagesMissingAlt"]!, (int)pages["/clean"]["imagesTotal"]!));
        Assert.True((bool)pages["/no-title"]["missingTitle"]!);
        Assert.False((bool)pages["/hidden"]["isIndexable"]!);

        // The issue list is what the CSV, JSON and Sheets downloads are built from in the browser.
        var issues = (await app.Call("audit/getAuditIssues", new { auditId, pageSize = 2000 })).AsArray();
        Assert.Equal(new[]
        {
            "/gone broken-page", "/has-broken-link broken-internal-link", "/hidden noindex-page", "/hop1 redirect-chain", "/no-alt images-missing-alt",
            "/no-desc missing-meta-description", "/no-title missing-title", "/twin-a duplicate-title", "/twin-b duplicate-title",
        }, issues.Select(i => $"{Path(i!["pageUrl"])} {(string)i["issueType"]!}").Order(StringComparer.Ordinal));
        JsonNode Details(string type) => JsonNode.Parse((string)issues.First(i => (string)i!["issueType"]! == type)!["detailsJson"]!)!;
        Assert.Equal(("/gone", 404), (Path(Details("broken-internal-link")["targetUrl"]), (int)Details("broken-internal-link")["targetStatus"]!));
        Assert.Equal("/final", Path(Details("redirect-chain")["finalUrl"]));

        var summary = await app.Call("audit/getAuditSummary", new { auditId });
        Assert.Equal((15, 9), ((int)summary["pageCount"]!, (int)summary["issueCount"]!));
        var results = summary["lighthouse"]!.AsArray();
        Assert.Equal(20, results.Count);
        Assert.All(results, r => Assert.Equal(62, (int)r!["performanceScore"]!));

        var resultId = (string)results[0]!["id"]!;
        var report = await app.Call("lighthouse/getAuditLighthouseIssues", new { resultId });
        Assert.Equal(SpeedIssue, (string)Assert.Single(report["issues"]!.AsArray())!["title"]!);
        foreach (var mode in new[] { "issues", "full", "category" })
        {
            var export = await app.Call("lighthouse/exportAuditLighthouseIssues", new { resultId, mode, category = "performance" });
            Assert.EndsWith(".json", (string)export["filename"]!);
            Assert.Equal(SpeedIssue, (string)Assert.Single(JsonNode.Parse((string)export["content"]!)!["issues"]!.AsArray())!["title"]!);
        }
    }

    [Fact]
    public async Task An_ai_visibility_check_on_sample_data_fills_answers_sources_and_the_export()
    {
        const string prompt = "Which shop sells the best running shoes?";
        await app.Call("ai-visibility/saveAiVisibilityTracker", new { engines = new[] { "chatgpt", "gemini" }, locationCode = 2840, languageCode = "en", prompts = new[] { new { text = prompt, topic = "shoes" } } });
        var runId = (string)(await app.Call("ai-visibility/runAiVisibilityCheck", new { maxCostUsd = 10.0 }))["id"]!;
        var run = await Until("ai-visibility/getAiVisibilityRun", new { runId }, r => (string)r["status"]! is not ("queued" or "running"));
        Assert.Equal("completed", (string)run["status"]!);

        var rows = (await app.Call("ai-visibility/getAiVisibilityResults", new { runId }))["rows"]!.AsArray();
        Assert.Equal(2, rows.Count);
        Assert.All(rows, r => Assert.Equal((prompt, "completed"), ((string)r!["prompt"]!, (string)r["status"]!)));
        var answer = await app.Call("ai-visibility/getAiVisibilityAnswer", new { observationId = (string)rows[0]!["id"]! });
        var text = (string)answer["answerText"]!;
        Assert.NotEmpty(text);
        var url = (string)answer["sources"]!.AsArray()[0]!["url"]!;
        var sources = await app.Call("ai-visibility/getAiVisibilitySources", new { runId });
        Assert.Contains(url, sources.ToJsonString());

        // Turning the schedule on starts the first counted run, which the trend charts are made from.
        var turnedOn = await app.Call("ai-visibility/setAiVisibilitySchedule", new { enabled = true, scheduleInterval = "weekly", maxBaselineCostUsd = 10.0 });
        var baseline = (string)turnedOn["run"]!["id"]!;
        await Until("ai-visibility/getAiVisibilityRun", new { runId = baseline }, r => (string)r["status"]! == "completed");
        var trend = await app.Call("ai-visibility/getAiVisibilityTrend", new { days = 7 });
        Assert.NotEqual("no_data", (string)trend["comparison"]!);
        var breakdown = await app.Call("ai-visibility/getAiVisibilityTrendBreakdown", new { end = DateTime.UtcNow.AddMinutes(1).ToString("o"), days = 7 });
        Assert.NotEmpty(breakdown["pages"]!.AsArray());

        await app.Call("ai-visibility/researchAiVisibilityPrompts", new { keyword = "running shoes" });
        var research = await Until("ai-visibility/researchAiVisibilityPrompts", new { keyword = "running shoes", poll = true }, r => !(bool)r["running"]!);
        Assert.NotEmpty(research["prompts"]!.AsArray());

        foreach (var format in new[] { "json", "csv" })
        {
            var export = await app.Call("ai-visibility/exportAiVisibilityData", new { runId, format });
            var response = await app.Web.GetAsync((string)export["url"]!);
            Assert.Equal(HttpStatusCode.OK, response.StatusCode);
            var file = await response.Content.ReadAsStringAsync();
            Assert.Contains(prompt, file);
            Assert.Contains(url, file);
        }
    }
}

public class AuditFlowScreenTests(App app) : IClassFixture<App>
{
    [Fact]
    public async Task A_chat_reply_is_rated_and_the_dashboard_shows_search_console_numbers()
    {
        var id = Guid.NewGuid();
        var sent = await app.Web.PostAsJsonAsync("/api/rpc/agent/sendMessage", new { projectId = app.ProjectId, id, text = "How is my website doing?" });
        // The answer comes in pieces, one line each, cut wherever the clock says.
        var lines = (await sent.Content.ReadAsStringAsync()).Split('\n', StringSplitOptions.RemoveEmptyEntries);
        Assert.Contains("sample answer", string.Concat(lines.Select(l => (string?)JsonNode.Parse(l)!["answer"])));
        await app.Call("agent/rateAgentReply", new { id, rating = "up" });
        var history = await app.Call("agent/getChatHistory", new { });
        Assert.Equal("up", (string)history["turns"]![0]!["rating"]!);

        app.Google.Answer = (url, _) => url.EndsWith("/sites") ? new { siteEntry = new[] { new { siteUrl = "sc-domain:acme.test", permissionLevel = "siteOwner" } } }
            : url.Contains("searchAnalytics") ? new { rows = new[] { new { keys = new[] { "red shoes" }, clicks = 20, impressions = 900, ctr = 0.02, position = 5.0 } } } : null;
        await app.ConnectGoogle("gsc");
        await app.Call("gsc/setGscSite", new { accountId = "g-1", siteUrl = "sc-domain:acme.test" });
        foreach (var function in new[] { "dashboard/getDashboardKeywords", "dashboard/getDashboardEmergingQueries" })
            Assert.True((bool)(await app.Call(function))["value"]!["connected"]!, function);
        Assert.Contains("red shoes", (await app.Call("dashboard/getDashboardKeywords")).ToJsonString());
        Assert.False((bool)(await app.Call("gsc/disconnectGsc"))["connected"]!);
        Assert.False((bool)(await app.Call("gsc/getGscConnection"))["connected"]!);
    }
}

public class AuditFlowIndexNowTests(BingApp app) : IClassFixture<BingApp>
{
    // The key file is fetched over https from the project's own website, which a test can't play: only "could not be reached" is covered.
    [Fact]
    public async Task Key_files_are_checked_and_pages_of_this_website_are_sent()
    {
        Assert.Empty((await app.Call("indexnow/checkIndexNowKeyFiles"))["hosts"]!.AsArray());
        var key = (string)(await app.Call("indexnow/setUpIndexNow"))["key"]!;
        var hosts = (await app.Call("indexnow/checkIndexNowKeyFiles"))["hosts"]!.AsArray();
        Assert.Equal([("acme.test", "unreachable"), ("www.acme.test", "unreachable")], hosts.Select(h => ((string)h!["host"]!, (string)h["status"]!)));

        app.Bing.IndexNow = HttpStatusCode.OK;
        var sent = await app.Call("indexnow/submitIndexNowUrls", new { urls = new[] { "https://acme.test/red#top", "https://acme.test/red", "https://elsewhere.test/x" } });
        Assert.Equal(key, (string)sent["key"]!);
        var host = Assert.Single(sent["hosts"]!.AsArray())!;
        Assert.Equal(("acme.test", 1, "submitted", "Submitted 1 URL."), ((string)host["host"]!, (int)host["urlCount"]!, (string)host["status"]!, (string)host["message"]!));
        Assert.Equal("https://elsewhere.test/x", (string)Assert.Single(sent["skipped"]!.AsArray())!);
    }
}

public class MapsApp : App
{
    protected override void ConfigureWebHost(IWebHostBuilder builder)
    {
        base.ConfigureWebHost(builder);
        builder.UseSetting("GoogleMaps:ApiKey", "not-a-real-key");
        builder.ConfigureTestServices(s => s.AddHttpClient("google-maps").ConfigurePrimaryHttpMessageHandler(() => new FakeMaps()));
    }
}

public class FakeMaps : HttpMessageHandler
{
    protected override Task<HttpResponseMessage> SendAsync(HttpRequestMessage request, CancellationToken stop) => Task.FromResult(new HttpResponseMessage
    {
        Content = new StringContent(request.RequestUri!.AbsolutePath.EndsWith("createSession") ? """{"session":"s","expiry":"4102444800"}""" : """{"copyright":"Map data (test)"}"""),
    });
}

public class AuditFlowMapsTests(MapsApp app) : IClassFixture<MapsApp>
{
    [Fact]
    public async Task The_map_credit_line_is_read_from_google()
    {
        var answer = await app.Web.PostAsJsonAsync("/api/rpc/google-maps/getLocalMapCopyright", new { projectId = app.ProjectId, viewport = new { zoom = 12, north = 23.9, south = 23.7, east = 90.5, west = 90.3 } });
        Assert.Equal((HttpStatusCode.OK, "\"Map data (test)\""), (answer.StatusCode, await answer.Content.ReadAsStringAsync()));
    }
}

public class AuditFlowRankTests(App app) : IClassFixture<App>
{
    [Fact]
    public async Task Trend_and_grid_show_real_positions_oldest_and_newest_first_and_what_was_not_found()
    {
        await app.Call("rank-tracking/createRankTrackingConfig", new { domain = "acme.test", serpDepth = 100, scheduleInterval = "manual" });
        var configId = (string)(await app.Call("rank-tracking/getRankTrackingConfigs")).AsArray()[0]!["id"]!;

        var (first, second) = (Clock.Iso(DateTime.UtcNow.AddDays(-2)), Clock.Iso(DateTime.UtcNow.AddDays(-1)));
        using (var scope = app.Services.CreateScope())
        {
            var db = scope.ServiceProvider.GetRequiredService<SeoDb>();
            // "late" is added between the two checks and neither one looks at it.
            foreach (var name in new[] { "climber", "absent", "faller", "late" })
                db.RankTrackingKeywords.Add(new RankTrackingKeyword { Id = name, ConfigId = configId, Keyword = name, CreatedAt = name == "late" ? Clock.Iso(DateTime.UtcNow.AddHours(-36)) : Clock.Iso(DateTime.UtcNow.AddDays(-3)) });
            void Run(string id, string at, int total, params (string Keyword, int? Position)[] found)
            {
                db.RankCheckRuns.Add(new RankCheckRun { Id = id, ConfigId = configId, ProjectId = app.ProjectId, Status = "completed", KeywordsTotal = total, KeywordsChecked = found.Length, StartedAt = at, CompletedAt = at });
                foreach (var (keyword, position) in found)
                    db.RankSnapshots.Add(new RankSnapshot { RunId = id, TrackingKeywordId = keyword, Keyword = keyword, Device = "desktop", Position = position, CheckedAt = at });
            }
            // Saved newest first, so the order has to come from the query.
            Run("second", second, 4, ("climber", 5), ("absent", null), ("faller", 25));
            Run("first", first, 3, ("climber", 12), ("absent", null), ("faller", 2));
            await db.SaveChangesAsync();
        }

        var trend = (await app.Call("rank-tracking/getRankConfigTrend", new { configId, device = "desktop" })).AsArray();
        // Run, top 3, 4 to 10, 11 to 20, below 20 or not found, not checked.
        Assert.Equal([("first", 1, 0, 1, 1, 0), ("second", 0, 1, 0, 2, 1)], trend.Select(t => ((string)t!["runId"]!, (int)t["top3"]!, (int)t["top4to10"]!, (int)t["top11to20"]!, (int)t["notRanking"]!, (int)t["notChecked"]!)));

        var grid = (await app.Call("rank-tracking/getRankPositionMatrix", new { configId, device = "desktop" })).AsArray();
        Assert.Equal(["second", "first"], grid.Select(c => (string)c!["runId"]!).Distinct());
        Assert.Equal(new[] { "first absent - True", "first climber 12 True", "first faller 2 True", "second absent - True", "second climber 5 True", "second faller 25 True", "second late - False" },
            grid.Select(c => $"{c!["runId"]} {c["trackingKeywordId"]} {c["position"]?.ToString() ?? "-"} {(bool)c["checked"]!}").Order(StringComparer.Ordinal));
    }
}

public class SlowAiApp : App
{
    public TaskCompletionSource Asked { get; } = new(TaskCreationOptions.RunContinuationsAsynchronously);
    public bool Slow { get; set; } = true;

    protected override void ConfigureWebHost(IWebHostBuilder builder)
    {
        base.ConfigureWebHost(builder);
        builder.UseSetting("OpenRouter:ApiKey", "not-a-real-key");
        builder.ConfigureTestServices(s => s.AddHttpClient("openrouter").ConfigurePrimaryHttpMessageHandler(() => new SlowAi(this)));
    }
}

/// <summary>An AI server that starts an answer and, while <see cref="SlowAiApp.Slow"/>, never finishes it.</summary>
public class SlowAi(SlowAiApp app) : HttpMessageHandler
{
    protected override async Task<HttpResponseMessage> SendAsync(HttpRequestMessage request, CancellationToken stop)
    {
        if (!request.RequestUri!.AbsolutePath.EndsWith("/chat/completions")) return new(HttpStatusCode.NotFound);
        var pipe = new System.IO.Pipelines.Pipe();
        var finish = app.Slow ? "" : "data: {\"choices\":[{\"delta\":{},\"finish_reason\":\"stop\"}]}\n\ndata: [DONE]\n\n";
        await pipe.Writer.WriteAsync(System.Text.Encoding.UTF8.GetBytes("data: {\"choices\":[{\"delta\":{\"content\":\"Half an answer\"}}]}\n\n" + finish), stop);
        if (app.Slow) app.Asked.TrySetResult();
        else await pipe.Writer.CompleteAsync();
        var content = new StreamContent(pipe.Reader.AsStream());
        content.Headers.ContentType = new("text/event-stream");
        return new() { Content = content };
    }
}

public class AuditFlowStopTests(SlowAiApp app) : IClassFixture<SlowAiApp>
{
    Task<HttpResponseMessage> Send(Guid id, Guid? parentId, string text) => app.Web.PostAsJsonAsync("/api/rpc/agent/sendMessage", new { projectId = app.ProjectId, id, parentId, text });
    async Task<JsonNode> Turn(int index) => (await app.Call("agent/getChatHistory", new { }))["turns"]![index]!;

    [Fact]
    public async Task A_reply_being_written_is_stopped_and_the_next_question_is_answered()
    {
        var first = Guid.NewGuid();
        var writing = Send(first, null, "Tell me everything");
        await app.Asked.Task.WaitAsync(TimeSpan.FromSeconds(30));
        Assert.Equal("running", (string)(await Turn(0))["status"]!);

        await app.Call("agent/stopReply", new { id = first });
        var streamed = await (await writing.WaitAsync(TimeSpan.FromSeconds(30))).Content.ReadAsStringAsync();
        Assert.Contains("Half an answer", streamed);
        Assert.Equal("stopped", (string)(await Turn(0))["status"]!);

        app.Slow = false;
        await (await Send(Guid.NewGuid(), first, "And now?")).Content.ReadAsStringAsync();
        var next = await Turn(1);
        Assert.Equal(("complete", "Half an answer"), ((string)next["status"]!, (string)next["answer"]!));
        Assert.Equal("stopped", (string)(await Turn(0))["status"]!);
    }
}
