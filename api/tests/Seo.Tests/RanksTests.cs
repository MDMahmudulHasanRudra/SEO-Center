using System.Net;
using System.Net.Http.Json;
using System.Text.Json.Nodes;
using Microsoft.AspNetCore.Hosting;
using Microsoft.Extensions.DependencyInjection;
using Seo.Api.Features;
using Seo.Api.Jobs;

namespace Seo.Tests;

public class RanksApp : App
{
    public FakeSerpApi Serp { get; } = new();
    protected override void ConfigureWebHost(IWebHostBuilder builder)
    {
        base.ConfigureWebHost(builder);
        builder.UseSetting("SerpApi:ApiKey", "test-key").UseSetting("SerpApi:MonthlyBudget", "3");
        builder.ConfigureServices(s => s.AddHttpClient("serpapi").ConfigurePrimaryHttpMessageHandler(() => Serp));
    }
}

public class FakeSerpApi : HttpMessageHandler
{
    public HttpStatusCode Status { get; set; } = HttpStatusCode.OK;
    public List<string> Asked { get; } = [];
    protected override void Dispose(bool disposing) { }
    protected override Task<HttpResponseMessage> SendAsync(HttpRequestMessage request, CancellationToken stop)
    {
        var url = request.RequestUri!.ToString();
        Asked.Add(url);
        object body = new { search_metadata = new { status = "Success" }, organic_results = new[] { new { position = 1, link = "https://other.com/", title = "Other" }, new { position = 2, link = url.Contains("start=10") ? "https://www.acme.test/red" : "https://notacme.test/", title = "Page" } } };
        return Task.FromResult(new HttpResponseMessage(Status) { Content = JsonContent.Create(body) });
    }
}

public class RanksTests(RanksApp app) : IClassFixture<RanksApp>
{
    [Fact]
    public void Changes_compare_weighted_averages_and_missing_days_stay_empty()
    {
        var end = new DateOnly(2026, 12, 20);
        var numbers = FreeRanks.Summarize([new("k", end, 4, 1, 30), new("k", end.AddDays(-1), 8, 0, 10), new("k", end.AddDays(-8), 9, 2, 5)], end);
        Assert.Equal(5, numbers.Position);
        Assert.Equal(4, numbers.Change7);
        Assert.Null(numbers.Change28);
        Assert.Equal((3, 45), (numbers.Clicks, numbers.Impressions));
        Assert.Equal(4, numbers.Chart[^1]);
        Assert.Null(numbers.Chart[^3]);
        var nothing = FreeRanks.Summarize([], end);
        Assert.Null(nothing.Position);
        Assert.Null(nothing.LatestDay);
    }

    [Fact]
    public void Keywords_become_exact_expressions_within_the_size_limit()
    {
        Assert.Equal([@"^(?:c\+\+ tips|a\.b \(x\))$"], SearchConsoleRanks.Patterns(["c++ tips", "a.b (x)"]));
        var many = SearchConsoleRanks.Patterns(Enumerable.Range(0, 250).Select(i => new string('x', 100) + i));
        Assert.True(many.Count > 1 && many.All(p => p.Length <= 4096));
        Assert.Equal("red shoes", FreeRanks.Clean("  Red \t Shoes "));
    }

    [Fact]
    public async Task Positions_history_and_live_checks()
    {
        var day = DateTime.UtcNow.Date.AddDays(-3).ToString("yyyy-MM-dd");
        app.Google.Answer = (url, body) =>
        {
            if (url.EndsWith("/sites")) return new { siteEntry = new[] { new { siteUrl = "sc-domain:acme.test", permissionLevel = "siteOwner" } } };
            if (!url.Contains("searchAnalytics")) return null;
            var by = string.Join(",", body!["dimensions"]!.AsArray().Select(d => (string)d!));
            object Row(double position, params string[] keys) => new { keys, clicks = 2, impressions = 40, ctr = 0.05, position };
            return new
            {
                rows = by switch
                {
                    "date,query" => (string.CompareOrdinal((string)body["endDate"]!, day) >= 0 ? new[] { Row(6.4, day, "red shoes") } : []),
                    "query,page" => [Row(6, "red shoes", "https://acme.test/red")],
                    _ => new[] { Row(6, "red shoes"), Row(3, "blue shoes") },
                },
            };
        };

        // Keywords can be added before Google is connected.
        Assert.Equal(2, (int)(await app.Call("freeRanks/add", new { keywords = new[] { "Red  Shoes", "red shoes", "never seen" } }))["added"]!);
        Assert.False((bool)(await app.Call("freeRanks/get"))["connected"]!);
        await app.ConnectGoogle("gsc");
        await app.Call("gsc/setGscSite", new { accountId = "g-1", siteUrl = "sc-domain:acme.test" });
        await app.Get<SearchConsoleRanks>().Sync(app.ProjectId);

        var page = await app.Call("freeRanks/get");
        var words = page["keywords"]!.AsArray().ToDictionary(w => (string)w!["keyword"]!, w => w!);
        var red = words["red shoes"];
        Assert.Equal(6.4, (double)red["numbers"]!["position"]!);
        Assert.Equal("https://acme.test/red", (string)red["page"]!);
        Assert.False((bool)red["pending"]!);
        Assert.Null(words["never seen"]["numbers"]!["position"]);
        Assert.Equal("blue shoes", (string)(await app.Call("freeRanks/suggestions"))["items"]![0]!["keyword"]!);
        Assert.Single((await app.Call("freeRanks/history")).AsArray());

        // Found on the second page: two checks of the three allowed this month.
        var id = (string)red["id"]!;
        var check = await app.Call("freeRanks/checkLive", new { id, device = "mobile", pages = 2 });
        Assert.Equal(12, (int)check["position"]!);
        Assert.Equal(1, (int)check["left"]!);
        // A refused search is not counted.
        app.Serp.Status = HttpStatusCode.TooManyRequests;
        check = await app.Call("freeRanks/checkLive", new { id, device = "desktop", pages = 1 });
        Assert.False((bool)check["ok"]!);
        Assert.Equal(1, (int)check["left"]!);
        app.Serp.Status = HttpStatusCode.OK;
        await app.Call("freeRanks/checkLive", new { id, device = "desktop", pages = 1 });
        var asked = app.Serp.Asked.Count;
        check = await app.Call("freeRanks/checkLive", new { id, device = "desktop", pages = 1 });
        Assert.False((bool)check["ok"]!);
        Assert.Equal(asked, app.Serp.Asked.Count);

        await app.Call("freeRanks/remove", new { ids = new[] { id } });
        Assert.Single((await app.Call("freeRanks/get"))["keywords"]!.AsArray());
    }
}
