using System.IO.Compression;
using System.Text;
using System.Text.Json.Nodes;
using Microsoft.AspNetCore.Builder;
using Microsoft.AspNetCore.Hosting;
using Microsoft.AspNetCore.Http;
using Seo.Api.Crawl;
using Seo.Api.Features.Tools;

namespace Seo.Tests;

public class ToolsSiteTests(App app) : IClassFixture<App>
{
    static byte[] Bytes(string text) => Encoding.UTF8.GetBytes(text);
    static string Map(string inner, string root = "urlset") => $"<?xml version=\"1.0\"?><{root} xmlns=\"http://www.sitemaps.org/schemas/sitemap/0.9\">{inner}</{root}>";

    [Fact]
    public void Robots_takes_the_group_named_for_the_bot_and_keeps_the_line()
    {
        var text = "\uFEFFUser-agent: *\nDisallow: /private\n\nUser-agent: GPTBot\nUser-agent: ClaudeBot*\nDisallow: /\nAllow: /open\nSitemap: https://a.test/s.xml";
        var rows = RobotsCheck.Judge(text, "https://a.test/", "https://a.test/private/x").ToDictionary(r => r.Name);
        Assert.True(rows["Googlebot"].Home.Allowed);
        Assert.Equal((false, "Disallow: /private", 2, "*"), (rows["Googlebot"].Page!.Allowed, rows["Googlebot"].Page!.Line, rows["Googlebot"].Page!.LineNumber, rows["Googlebot"].Page!.Group));
        Assert.Equal((false, "Disallow: /", 6), (rows["GPTBot"].Home.Allowed, rows["GPTBot"].Home.Line, rows["GPTBot"].Home.LineNumber));
        Assert.False(rows["ClaudeBot"].Home.Allowed);
        // A bot with its own group does not also follow the rules for everyone.
        Assert.True(rows["GPTBot"].Page!.Allowed == false && rows["GPTBot"].Page!.Line == "Disallow: /");
        var robots = new Robots(text, "GPTBot");
        Assert.True(robots.Allows("https://a.test/open"));
        Assert.Equal("https://a.test/s.xml", Assert.Single(robots.Sitemaps));
        // Our own crawler behaves as before.
        Assert.False(new Robots(text).Allows("https://a.test/private"));
    }

    [Fact]
    public void Sitemaps_are_read_packed_or_not_and_bad_ones_are_explained()
    {
        var good = Map("<url><loc>https://a.test/</loc><lastmod>2026-01-31</lastmod></url><url><loc>https://a.test/b?x=1&amp;y=2</loc></url>");
        var packed = new MemoryStream();
        using (var zip = new GZipStream(packed, CompressionLevel.Optimal, true)) zip.Write(Bytes(good));
        foreach (var data in new[] { Bytes(good), packed.ToArray() })
        {
            var read = SitemapTool.Read(data);
            Assert.Equal(("urlset", 2, 0), (read.Kind, read.Urls.Count, read.Problems.Count));
        }
        Assert.Contains("bigger", Assert.Single(SitemapTool.Read(packed.ToArray(), maxUnpacked: 10).Problems).Text);
        Assert.Contains("DOCTYPE", Assert.Single(SitemapTool.Read(Bytes("<?xml version=\"1.0\"?><!DOCTYPE urlset [<!ENTITY x SYSTEM \"file:///etc/passwd\">]><urlset><url><loc>&x;</loc></url></urlset>")).Problems).Text);
        Assert.Contains("line 1", Assert.Single(SitemapTool.Read(Bytes(Map("<url><loc>https://a.test/?a&b</loc></url>"))).Problems).Text);
        Assert.Contains("web page", Assert.Single(SitemapTool.Read(Bytes("<html><body></body></html>")).Problems).Text);
        var poor = SitemapTool.Read(Bytes(Map("<url><loc>/relative</loc><lastmod>yesterday</lastmod></url>")));
        Assert.Equal(3, poor.Problems.Count);
        Assert.Equal("sitemapindex", SitemapTool.Read(Bytes(Map("<sitemap><loc>https://a.test/1.xml</loc></sitemap>", "sitemapindex"))).Kind);
        var written = SitemapTool.Write([("https://a.test/?a=1&b=<2>", new DateTimeOffset(2026, 3, 4, 0, 0, 0, TimeSpan.Zero))]);
        Assert.Contains("&amp;b=&lt;2&gt;", written);
        Assert.Equal("https://a.test/?a=1&b=<2>", Assert.Single(SitemapTool.Read(Bytes(written)).Urls));
    }

    [Fact]
    public void Schema_names_what_is_missing()
    {
        var report = SchemaTool.Read([
            """{"@context":"https://schema.org","@graph":[{"@type":"Restaurant","name":"Cafe"},{"@type":"Product","name":"Pen","offers":{"@type":"Offer"}},{"@type":["FAQPage"],"mainEntity":[{}]}]}""",
            """{"@context":"https://schema.org","@type":"BreadcrumbList","itemListElement":[{"@type":"ListItem","position":1,"name":"Home"},{"@type":"ListItem","position":2,"name":"Here"}]}""",
            "{\"@type\":\"Event\",}",
        ]);
        Assert.Equal("address", Assert.Single(report.Items.Single(i => i.Type == "Restaurant").Missing));
        Assert.Equal("offers.price", Assert.Single(report.Items.Single(i => i.Type == "Product").Missing));
        Assert.Contains("no longer shows FAQ", Assert.Single(report.Items.Single(i => i.Type == "FAQPage").Notes));
        Assert.Equal("step 1: item (the address)", Assert.Single(report.Items.Single(i => i.Type == "BreadcrumbList").Missing));
        Assert.Contains("broken at line 1", Assert.Single(report.Errors).Message);
        Assert.Single(SchemaTool.Scripts("<script type=\"application/ld+json\">{}</script><script>x</script>"));
    }

    [Fact]
    public void Language_tags_are_checked()
    {
        Assert.Null(Hreflang.CodeProblem("en-GB"));
        Assert.Null(Hreflang.CodeProblem("zh-Hant-TW"));
        Assert.Null(Hreflang.CodeProblem("x-default"));
        Assert.Contains("en-GB", Hreflang.CodeProblem("en-UK"));
        Assert.Contains("country", Hreflang.CodeProblem("US"));
        var tags = Hreflang.Tags("<link rel=alternate hreflang=bn href='/bn'>", "<https://a.test/fr>; rel=\"alternate\"; hreflang=\"fr\", <https://a.test/x>; rel=preload");
        Assert.Equal(["bn", "fr"], tags.Select(t => t.Lang));
        var problems = Hreflang.Own(tags, "https://a.test/");
        Assert.Contains(problems, p => p.Text.Contains("in full"));
        Assert.Contains(problems, p => p.Text.Contains("does not list itself"));
    }

    [Fact]
    public void Each_person_has_their_own_limit()
    {
        var limit = new ToolsSiteLimit();
        for (var i = 0; i < ToolsSiteLimit.PerMinute; i++) Assert.True(limit.Take("a"));
        Assert.False(limit.Take("a"));
        Assert.True(limit.Take("b"));
    }

    [Fact]
    public void Llms_draft_has_the_name_and_puts_small_print_under_optional()
    {
        var text = LlmsTxt.Draft("Acme", "We sell\nshoes", [new("https://a.test/shop", "Shop [new]", "All shoes"), new("https://a.test/privacy", "Privacy", "")]);
        Assert.Equal("# Acme\n\n> We sell shoes\n\n## Pages\n\n- [Shop (new)](https://a.test/shop): All shoes\n\n## Optional\n\n- [Privacy](https://a.test/privacy)\n", text);
    }

    [Fact]
    public async Task The_tools_read_a_real_site()
    {
        var builder = WebApplication.CreateSlimBuilder();
        builder.WebHost.UseUrls("http://127.0.0.1:0");
        await using var site = builder.Build();
        var origin = "";
        IResult Html(string head, string body = "") => Results.Content($"<html><head>{head}</head><body>{body}</body></html>", "text/html");
        site.MapGet("/robots.txt", () => $"User-agent: GPTBot\nDisallow: /\n\nSitemap: {origin}/map.xml");
        site.MapGet("/map.xml", () => Results.Content(Map($"<sitemap><loc>{origin}/pages.xml</loc></sitemap>", "sitemapindex"), "application/xml"));
        site.MapGet("/pages.xml", () => Results.Content(Map($"<url><loc>{origin}/</loc></url><url><loc>{origin}/gone</loc></url><url><loc>{origin}/hidden</loc></url>"), "application/xml"));
        site.MapGet("/", () => Html($"<title>Home</title><link rel=alternate hreflang=en href='{origin}/'><link rel=alternate hreflang=bn href='{origin}/bn'>", "<a href=/bn>Bangla</a><a href=/hidden>x</a><a href=/gone>y</a>"));
        site.MapGet("/bn", () => Html("<title>Bangla</title>"));
        site.MapGet("/hidden", () => Html("<meta name=robots content=noindex>"));
        await site.StartAsync();
        origin = site.Urls.First();

        var robots = await app.Call("tools-site/checkRobots", new { url = origin });
        Assert.Equal("found", (string)robots["state"]!);
        Assert.False((bool)robots["rows"]!.AsArray().Single(r => (string)r!["name"]! == "GPTBot")!["home"]!["allowed"]!);

        var map = await app.Call("tools-site/checkSitemap", new { url = origin });
        Assert.True((bool)map["found"]!);
        Assert.Equal(3, (int)map["totalUrls"]!);
        Assert.Equal(2, map["sample"]!.AsArray().Count(s => s!["problem"] is not null));

        var made = await app.Call("tools-site/makeSitemap", new { url = origin });
        Assert.Equal("crawl", (string)made["source"]!);
        Assert.Equal(2, (int)made["count"]!);
        Assert.DoesNotContain("/hidden", (string)made["xml"]!);

        var languages = await app.Call("tools-site/checkHreflang", new { url = origin });
        var bangla = languages["tags"]!.AsArray().Single(t => (string)t!["lang"]! == "bn")!;
        Assert.Contains("link back", (string)bangla["problems"]![0]!);

        var llms = await app.Call("tools-site/draftLlms", new { url = origin });
        Assert.Contains("[Bangla](", (string)llms["text"]!);

        var schema = await app.Call("tools-site/checkSchema", new { code = "{\"@context\":\"https://schema.org\",\"@type\":\"Organization\"}" });
        Assert.True((bool)schema["ok"]!);

        var nowhere = await app.Call("tools-site/checkRobots", new { url = "no spaces allowed" });
        Assert.False((bool)nowhere["ok"]!);
        Assert.NotEqual("", (string)nowhere["message"]!);
    }
}
