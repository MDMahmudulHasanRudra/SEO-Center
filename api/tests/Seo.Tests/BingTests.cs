using System.Net;
using System.Text;
using System.Text.Json.Nodes;
using Microsoft.AspNetCore.Hosting;
using Microsoft.AspNetCore.TestHost;
using Microsoft.Extensions.DependencyInjection;
using Microsoft.Extensions.Logging;
using Seo.Api.Features;
using Seo.Api.Providers;

namespace Seo.Tests;

public class BingApp : App
{
    public FakeBing Bing { get; } = new();
    public Logs Logs { get; } = new();

    protected override void ConfigureWebHost(IWebHostBuilder builder)
    {
        base.ConfigureWebHost(builder);
        builder.ConfigureLogging(l => l.AddProvider(Logs).SetMinimumLevel(LogLevel.Trace));
        builder.ConfigureTestServices(s =>
        {
            s.AddHttpClient("bing").ConfigurePrimaryHttpMessageHandler(() => Bing);
            s.AddHttpClient("indexnow").ConfigurePrimaryHttpMessageHandler(() => Bing);
        });
    }
}

public class FakeBing : HttpMessageHandler
{
    public List<string> Sources { get; set; } = [];
    public bool Refuse { get; set; }
    public HttpStatusCode IndexNow { get; set; } = HttpStatusCode.OK;
    protected override void Dispose(bool disposing) { }

    protected override Task<HttpResponseMessage> SendAsync(HttpRequestMessage request, CancellationToken stop)
    {
        var url = request.RequestUri!.ToString();
        if (url.Contains("indexnow")) return Task.FromResult(new HttpResponseMessage(IndexNow));
        object answer = url.Contains("GetUserSites") ? new[] { new { Url = "https://acme.test/", IsVerified = true }, new { Url = "http://other.test/", IsVerified = false } }
            : url.Contains("GetLinkCounts") ? new { Links = new[] { new { Url = "https://acme.test/red", Count = Sources.Count } }, TotalPages = 1 }
            : url.Contains("GetUrlLinks") ? new { Details = Sources.Select(s => new { Url = s, AnchorText = "red shoes" }), TotalPages = 1 }
            : new[] { new { Query = "shoes", Date = "/Date(1700000000000-0700)/", Clicks = 2, Impressions = 10, AvgImpressionPosition = 4 }, new { Query = "shoes", Date = "/Date(1700600000000-0700)/", Clicks = 1, Impressions = 30, AvgImpressionPosition = 8 } };
        var body = Refuse ? """{"ErrorCode":3,"Message":"ERROR!!! InvalidApiKey"}""" : System.Text.Json.JsonSerializer.Serialize(new { d = answer });
        return Task.FromResult(new HttpResponseMessage(Refuse ? HttpStatusCode.BadRequest : HttpStatusCode.OK) { Content = new StringContent(body, Encoding.UTF8, "application/json") });
    }
}

public class Logs : ILoggerProvider, ILogger
{
    public System.Collections.Concurrent.ConcurrentQueue<string> Lines { get; } = [];
    public ILogger CreateLogger(string categoryName) => this;
    public IDisposable? BeginScope<TState>(TState state) where TState : notnull { Lines.Enqueue(state.ToString() ?? ""); return null; }
    public bool IsEnabled(LogLevel logLevel) => true;
    public void Log<TState>(LogLevel logLevel, EventId eventId, TState state, Exception? exception, Func<TState, Exception?, string> formatter) => Lines.Enqueue(formatter(state, exception) + exception);
    public void Dispose() { }
}

public class BingTests(BingApp app) : IClassFixture<BingApp>
{
    const string Key = "0123456789abcdef0123456789abcdef";

    [Fact]
    public async Task Links_searches_and_indexnow_work_and_the_key_stays_out_of_logs()
    {
        app.Bing.Refuse = true;
        var refused = await app.Call("integrations/save", new { id = "bing", values = new Dictionary<string, string> { ["Bing:ApiKey"] = Key } });
        Assert.False((bool)refused["ok"]!);
        Assert.DoesNotContain(Key, refused.ToJsonString());
        app.Bing.Refuse = false;
        var saved = await app.Call("integrations/save", new { id = "bing", values = new Dictionary<string, string> { ["Bing:ApiKey"] = Key } });
        Assert.Equal("Connected. 2 websites were found, 1 verified.", (string)saved["message"]!);

        app.Bing.Sources = ["https://www.blog.example/a", "https://news.example/b", "https://shop.acme.test/own"];
        Assert.True((bool)(await app.Call("bing/refreshLinks"))["ok"]!);
        var first = (await app.Call("bing/getLinks"))["rows"]!.AsArray();
        Assert.Equal(["blog.example", "news.example"], first.Select(r => (string)r!["website"]!).Order());
        Assert.All(first, r => Assert.False((bool)r!["new"]! || (bool)r["lost"]!));

        app.Bing.Sources = ["https://www.blog.example/a", "https://fresh.example/c"];
        await app.Call("bing/refreshLinks");
        var rows = (await app.Call("bing/getLinks"))["rows"]!.AsArray();
        Assert.Equal("fresh.example", (string)rows.Single(r => (bool)r!["new"]!)!["website"]!);
        Assert.Equal("news.example", (string)rows.Single(r => (bool)r!["lost"]!)!["website"]!);

        var imported = await app.Call("bing/importLinks", new { text = "Site,Linking pages,Target pages\nforum.example,\"1,204\",3\n" });
        Assert.True((bool)imported["ok"]!);
        var forum = (await app.Call("bing/getLinks"))["rows"]!.AsArray().Single(r => (string)r!["website"]! == "forum.example")!;
        Assert.Equal(1204, (int)forum["pages"]!);

        var searches = await app.Call("bing/getSearches");
        var shoes = searches["rows"]![0]!;
        Assert.Equal(3, (int)shoes["clicks"]!);
        Assert.Equal(7, (double)shoes["position"]!);

        app.Bing.IndexNow = HttpStatusCode.UnprocessableEntity;
        await app.Call("indexnow/submitIndexNowUrls", new { urls = new[] { "https://acme.test/red" } });
        var sent = (await app.Call("indexnow/getIndexNowHistory"))["sends"]![0]!;
        Assert.False((bool)sent["ok"]!);
        Assert.Contains("do not belong", (string)sent["message"]!);

        Assert.Contains(app.Logs.Lines, l => l.Length > 0);
        Assert.DoesNotContain(app.Logs.Lines, l => l.Contains(Key));
    }

    [Theory]
    [InlineData("Linking page,Last crawled\nhttps://a.example/x,2026-01-01\n", "google-pages", "https://a.example/x", "", "")]
    [InlineData("\"Referring page URL\"\t\"Anchor\"\t\"Target URL\"\nhttps://a.example/x\t\"big, \"\"red\"\"\"\thttps://acme.test/\n", "ahrefs", "https://a.example/x", "https://acme.test/", "big, \"red\"")]
    [InlineData("﻿Source URL;Anchor Text;Target URL\r\nhttps://a.example/x;shoes;https://acme.test/\r\n", "bing-file", "https://a.example/x", "https://acme.test/", "shoes")]
    public void Exports_are_recognised(string text, string origin, string source, string target, string anchor)
    {
        var (found, links, problem) = LinkExport.Read(text);
        Assert.Null(problem);
        Assert.Equal(origin, found);
        Assert.Equal(new BingData.Link(source, target, anchor), Assert.Single(links));
    }

    [Fact]
    public void Odd_files_dates_and_looks()
    {
        Assert.NotNull(LinkExport.Read("Query,Clicks\nshoes,3\n").Problem);
        Assert.NotNull(LinkExport.Read("").Problem);
        Assert.Equal(new DateOnly(2011, 9, 25), Bing.Day("/Date(1316645995221-0700)/")!.Value.AddDays(4));
        Assert.Null(Bing.Day("yesterday"));
        var now = DateTime.UtcNow;
        BingData.Look[] looks = [new("bing", now, false, 1), new("bing", now.AddDays(-7), true, 1)];
        Assert.False(BingData.Compare(now.AddDays(-7), now.AddDays(-7), looks).Lost);
        Assert.True(BingData.Compare(now, now, looks).New);
        Assert.False(IndexNow.Explain(400, "acme.test", 1).Ok);
        Assert.True(IndexNow.Explain(202, "acme.test", 2).Ok);
    }
}
