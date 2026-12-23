using System.Net.Http.Json;
using Microsoft.Extensions.Configuration;
using Seo.Api.Core;
using Seo.Api.Jobs;

namespace Seo.Tests;

public class EasyTests(App app) : IClassFixture<App>
{
    [Theory]
    [InlineData("https://seo.example.com", "seo.example.com", "https://seo.example.com")]
    [InlineData("http://localhost:8080", "localhost:8080", "http://localhost:8080")]
    [InlineData("https://evil.test", "seo.example.com", null)]
    [InlineData("https://localhost:9999", "localhost:8080", null)]
    [InlineData("ftp://seo.example.com", "seo.example.com", null)]
    [InlineData("https://a@seo.example.com", "seo.example.com", null)]
    [InlineData("null", "seo.example.com", null)]
    [InlineData(null, "seo.example.com", null)]
    public void Only_the_address_the_browser_really_used_is_kept(string? origin, string host, string? expected) =>
        Assert.Equal(expected, AppAddress.Used(origin, host));

    [Fact]
    public async Task The_last_used_address_is_remembered_for_scheduled_mail()
    {
        var owner = app.Get<Seo.Api.Data.SeoDb>().Users.Single().Id;
        // The test server has PublicUrl set, which wins; without it the remembered address is used.
        var config = app.Get<IConfiguration>();
        Assert.Equal(config["PublicUrl"], await app.Get<AppAddress>().For(owner));
        config["PublicUrl"] = "";
        Assert.Null(await app.Get<AppAddress>().For(owner));
        var request = new HttpRequestMessage(HttpMethod.Post, "/api/rpc/onboarding/getOnboardingAnswers") { Content = JsonContent.Create(new { }) };
        var origin = app.Web.BaseAddress!.GetLeftPart(UriPartial.Authority);
        request.Headers.Add("Origin", origin);
        (await app.Web.SendAsync(request)).EnsureSuccessStatusCode();
        Assert.Equal(origin, await app.Get<AppAddress>().For(owner));
        // Someone without an address of their own gets the installer's.
        Assert.Equal(origin, await app.Get<AppAddress>().For("someone-else"));
    }

    [Fact]
    public async Task The_getting_started_list_can_be_dismissed()
    {
        var project = (string)(await app.Call("projects/getProjects"))[0]!["id"]!;
        await app.Call("dashboard/setDashboardStepDismissed", new { projectId = project, step = "getting_started", dismissed = true });
        var activation = await app.Call("dashboard/getDashboardActivation", new { projectId = project });
        Assert.Contains("getting_started", activation["dismissedSteps"]!.AsArray().Select(s => (string)s!));
    }
}
