using Microsoft.AspNetCore.Builder;
using Microsoft.AspNetCore.Hosting;
using Microsoft.AspNetCore.Http;
using Seo.Api.Crawl;
using Seo.Api.Features.Tools;

namespace Seo.Tests;

public class ToolsPageTests(App app) : IClassFixture<App>
{
    const string Home = "<html lang=\"en\"><head><title>Red shoes for running and walking</title><meta name=\"viewport\" content=\"width=device-width\"></head><body><h1>Red shoes</h1><p>Red shoes are here. Buy red shoes today.</p><img src=\"/a.png\"><a href=\"/ok\">Fine</a> <a href=\"/gone\">Old page</a> <a href=\"/secret\">Members</a> <a href=\"/no-head\">No head</a> <a href=\"/hop\">Hop</a> <a href=\"mailto:a@b.test\">Mail</a></body></html>";

    static async Task<(WebApplication Site, string Url)> Site()
    {
        var builder = WebApplication.CreateSlimBuilder();
        builder.WebHost.UseUrls("http://127.0.0.1:0");
        var site = builder.Build();
        site.Map("/{**path}", (HttpContext http) =>
        {
            switch (http.Request.Path.Value)
            {
                case "/": http.Response.Headers["X-Content-Type-Options"] = "nosniff"; return Results.Content(Home, "text/html");
                case "/ok": return Results.Content("<p>ok</p>", "text/html");
                case "/secret": return Results.StatusCode(403);
                case "/no-head": return HttpMethods.IsHead(http.Request.Method) ? Results.StatusCode(404) : Results.Content("x", "text/html");
                case "/hop": return Results.Redirect("/ok", permanent: true);
                case "/loop": return Results.Redirect("/loop");
                default: return Results.NotFound();
            }
        });
        await site.StartAsync();
        return (site, site.Urls.First());
    }

    [Fact]
    public async Task The_tools_read_a_real_page()
    {
        var (site, url) = await Site();
        await using var held = site;

        var page = await app.Call("tools-page/checkPage", new { url, keyword = "red shoes" });
        Assert.True((bool)page["ok"]!, page.ToJsonString());
        Assert.InRange((int)page["score"]!, 1, 99);
        Assert.Contains(page["fixes"]!.AsArray(), f => (string)f!["id"]! == "description-missing");
        Assert.Contains(page["topPairs"]!.AsArray(), w => (string)w!["text"]! == "red shoes");
        Assert.Single(page["imagesWithoutDescription"]!.AsArray());
        Assert.True((bool)page["keyword"]![0]!["found"]!);

        var links = await app.Call("tools-page/checkLinks", new { url });
        var state = links["links"]!.AsArray().ToDictionary(l => new Uri((string)l!["url"]!).AbsolutePath, l => (string)l!["state"]!);
        Assert.Equal(5, state.Count);
        Assert.Equal("ok", state["/ok"]);
        Assert.Equal("broken", state["/gone"]);
        Assert.Equal("unsure", state["/secret"]);
        Assert.Equal("ok", state["/no-head"]);
        Assert.Equal("moved", state["/hop"]);

        var preview = await app.Call("tools-page/preview", new { url });
        Assert.Equal("Red shoes for running and walking", (string)preview["title"]!);

        var redirects = await app.Call("tools-page/checkRedirects", new { url = url + "/hop" });
        Assert.Equal(2, redirects["hops"]!.AsArray().Count);
        Assert.EndsWith("/ok", (string)redirects["final"]!);

        var loop = await app.Call("tools-page/checkRedirects", new { url = url + "/loop" });
        Assert.Null((string?)loop["final"]);
        Assert.Contains("circle", loop["findings"]!.ToJsonString());

        var missing = await app.Call("tools-page/checkPage", new { url = url + "/gone" });
        Assert.False((bool)missing["ok"]!);
        Assert.Contains("404", (string)missing["message"]!);
    }

    [Fact]
    public void A_page_hidden_from_Google_never_scores_well()
    {
        var html = "<html lang=en><head><title>A perfectly good title</title><meta name=robots content=noindex></head><body><h1>x</h1></body></html>";
        var page = PageReader.Read(html, new CrawledPage("https://a.test/", 200, "ok", 100));
        var report = PageCheck.Report(page, PageCheck.Extras(html, "https://a.test/"), []);
        Assert.True(report.Score <= 40);
        Assert.Equal("Poor", report.Band);
        Assert.Equal("critical", report.Fixes[0].Severity);
    }

    [Fact]
    public void Bangla_words_stay_whole()
    {
        var words = PageCheck.TopWords(["জুতা কিনুন। জুতা ভালো। বাংলা জুতা"]);
        Assert.Equal("জুতা", words[0][0].Text);
        Assert.Equal(3, words[0][0].Count);
    }

    [Fact]
    public void Picture_sizes_are_read_from_the_header()
    {
        var png = new byte[32];
        new byte[] { 0x89, (byte)'P', (byte)'N', (byte)'G' }.CopyTo(png, 0);
        png[18] = 4; png[19] = 0xb0; png[22] = 2; png[23] = 0x76;
        Assert.Equal((1200, 630), PageCheck.ImageSize(png));
        byte[] jpeg = [0xff, 0xd8, 0xff, 0xe0, 0, 4, 0, 0, 0xff, 0xc0, 0, 17, 8, 2, 0x76, 4, 0xb0, 3, .. new byte[20]];
        Assert.Equal((1200, 630), PageCheck.ImageSize(jpeg));
        Assert.Null(PageCheck.ImageSize(new byte[40]));
    }

    [Fact]
    public void Versions_and_headers_are_judged()
    {
        Assert.Equal(["http://a.test/x", "http://www.a.test/x", "https://a.test/x", "https://www.a.test/x"], RedirectCheck.Variants("https://www.a.test/x"));
        var headers = RedirectCheck.Headers(true, name => name == "Strict-Transport-Security" ? "max-age=63072000" : null);
        Assert.Equal("good", headers.Single(h => h.Name == "Strict-Transport-Security").State);
        Assert.Equal("warn", headers.Single(h => h.Name == "X-Content-Type-Options").State);
        var limit = new PageToolLimit();
        Assert.True(limit.Allow("u", "k", 1));
        Assert.False(limit.Allow("u", "k", 1));
        Assert.True(limit.Allow("other", "k", 1));
    }

    [Fact]
    public async Task Private_addresses_are_refused()
    {
        var web = new PublicWeb(new Microsoft.Extensions.Configuration.ConfigurationBuilder().Build());
        foreach (var address in new[] { "127.0.0.1", "http://10.0.0.5/admin", "169.254.169.254", "http://[::1]/" })
            Assert.Null((await PageFetch.Typed(web, address)).Url);
        // A link or redirect skips that first look, so the connection itself must refuse too.
        using var chain = await PageFetch.Chain(web, "http://127.0.0.1:1/", HttpMethod.Get, TimeSpan.FromSeconds(5), default);
        Assert.Equal("private", chain.Problem);
    }
}
