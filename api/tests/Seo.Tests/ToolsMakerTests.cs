using Microsoft.AspNetCore.Builder;
using Microsoft.AspNetCore.Hosting;
using Microsoft.AspNetCore.Http;
using Seo.Api.Features.Tools;

namespace Seo.Tests;

public class ToolsMakerTests(App app) : IClassFixture<App>
{
    const string Mine = "<html><head><title>Red shoes</title></head><body><h1>Red shoes</h1><p>We sell red shoes.</p><img src=\"/a.jpg\"><img src=\"/b.webp\" alt=\"Boots\"><img src=\"/a.jpg\" alt=\"Shoe\"></body></html>";
    const string Theirs = "<html><head><title>Running shoes</title></head><body><h1>Running shoes</h1><h2>Free delivery</h2><p>Free delivery on leather boots. Leather boots with free delivery.</p></body></html>";

    static async Task<(WebApplication Site, string Url)> Site()
    {
        var builder = WebApplication.CreateSlimBuilder();
        builder.WebHost.UseUrls("http://127.0.0.1:0");
        var site = builder.Build();
        site.Map("/{**path}", (HttpContext http) => http.Request.Path.Value switch
        {
            "/" => Results.Content(Mine, "text/html"),
            "/theirs" => Results.Content(Theirs, "text/html"),
            "/a.jpg" => Results.Bytes(new byte[400_000], "image/jpeg"),
            "/b.webp" => Results.Bytes(new byte[1000], "image/webp"),
            _ => Results.NotFound(),
        });
        await site.StartAsync();
        return (site, site.Urls.First());
    }

    [Fact]
    public async Task Pictures_are_listed_with_size_format_and_missing_description()
    {
        var (site, url) = await Site();
        await using var held = site;
        var got = await app.Call("tools-page/checkImages", new { url });
        Assert.True((bool)got["ok"]!, got.ToJsonString());
        Assert.Equal(2, (int)got["total"]!);
        var first = got["images"]![0]!;
        // One use of the same file has no alt at all, so it is still flagged.
        Assert.Null(first["alt"]);
        Assert.Equal("JPEG", (string)first["format"]!);
        Assert.True((bool)first["oldFormat"]!);
        Assert.True((bool)first["big"]!);
        Assert.False((bool)got["images"]![1]!["oldFormat"]!);
        Assert.False((bool)got["images"]![1]!["big"]!);
    }

    [Fact]
    public async Task Comparing_shows_the_terms_you_miss_and_survives_one_bad_page()
    {
        var (site, url) = await Site();
        await using var held = site;
        var got = await app.Call("tools-page/comparePages", new { url, other = url + "/theirs" });
        Assert.True((bool)got["ok"]!, got.ToJsonString());
        Assert.Equal("Red shoes", (string)got["mine"]!["title"]!);
        Assert.Equal("Free delivery", (string)got["theirs"]!["headings"]![1]!["text"]!);
        var missing = got["missing"]!.AsArray().Select(w => (string)w!["text"]!).ToList();
        Assert.Contains("leather boots", missing);
        Assert.Contains("delivery", missing);
        Assert.DoesNotContain("shoes", missing);

        var half = await app.Call("tools-page/comparePages", new { url, other = url + "/nothing" });
        Assert.True((bool)half["mine"]!["ok"]!);
        Assert.False((bool)half["theirs"]!["ok"]!);
        Assert.Contains("404", (string)half["theirs"]!["message"]!);
        Assert.Empty(half["missing"]!.AsArray());
    }

    [Fact]
    public void Bangla_words_stay_whole_and_the_danda_ends_them()
    {
        var missing = PageCheck.Missing("আমরা জুতা বিক্রি করি।", ["চামড়ার ব্যাগ। চামড়ার ব্যাগ।", "জুতা জুতা"]);
        Assert.Contains(missing, w => w.Text == "চামড়ার ব্যাগ");
        Assert.DoesNotContain(missing, w => w.Text == "জুতা");
        Assert.DoesNotContain(missing, w => w.Text.Contains('।'));
    }

    [Theory]
    [InlineData("image/svg+xml", "https://a.com/x", "SVG")]
    [InlineData(null, "https://a.com/x.PNG?w=1", "PNG")]
    [InlineData("text/html", "https://a.com/x", null)]
    public void The_format_comes_from_the_server_or_the_address(string? type, string url, string? expected) => Assert.Equal(expected, PageCheck.Format(type, url));
}
