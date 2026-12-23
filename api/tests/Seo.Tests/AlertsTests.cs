using System.Net;
using System.Net.Http.Json;
using System.Text.Json.Nodes;
using Microsoft.AspNetCore.Builder;
using Microsoft.AspNetCore.Hosting;
using Microsoft.AspNetCore.Http;
using Microsoft.EntityFrameworkCore;
using Seo.Api.Alerts;
using Seo.Api.Data;
using Seo.Api.Features;
using Seo.Api.Jobs;

namespace Seo.Tests;

// Hangfire keeps its storage in one static for the whole process, so a test that waits for background jobs runs alone.
[CollectionDefinition("background jobs", DisableParallelization = true)]
public class BackgroundJobs;

/// <summary>The app with chat services played by this class, so nothing real is ever sent.</summary>
public class AlertApp : App
{
    public List<(string Url, string Body)> Sent { get; } = [];
    public bool Written { get; set; }
    public bool DiscordBroken { get; set; }

    protected override void ConfigureWebHost(IWebHostBuilder builder)
    {
        base.ConfigureWebHost(builder);
        builder.UseSetting("Monitor:ControlUrl", ToolsUrl);
    }

    public void Fake() => Get<AlertWeb>().Network = new Handler(this);

    class Handler(AlertApp app) : HttpMessageHandler
    {
        protected override async Task<HttpResponseMessage> SendAsync(HttpRequestMessage request, CancellationToken stop)
        {
            var url = request.RequestUri!.ToString();
            var body = request.Content is null ? "" : await request.Content.ReadAsStringAsync(stop);
            lock (app.Sent) app.Sent.Add((url, body));
            static HttpResponseMessage Say(object answer, HttpStatusCode status = HttpStatusCode.OK) => new(status) { Content = JsonContent.Create(answer) };
            if (url.StartsWith("https://rdap.org/")) return request.Headers.UserAgent.Count == 0 ? new(HttpStatusCode.Forbidden) : new(HttpStatusCode.Redirect) { Headers = { Location = new("https://registry.test/domain") } };
            if (url == "https://registry.test/domain") return Say(new { events = new object[] { new { eventAction = "registration", eventDate = "2016-06-28T20:26:52Z" }, new { eventAction = "expiration", eventDate = "2099-06-28T20:26:52Z" } } });
            if (url.Contains("/getMe")) return Say(new { ok = true, result = new { username = "acme_bot" } });
            if (url.Contains("/getUpdates")) return Say(new { ok = true, result = app.Written ? new object[] { new { message = new { chat = new { id = 4242, first_name = "Sam" } } } } : [] });
            if (url.Contains("/getChat")) return Say(new { ok = true });
            if (url.Contains("discord.com")) return app.DiscordBroken && request.Method == HttpMethod.Post ? Say(new { }, HttpStatusCode.InternalServerError) : Say(new { name = "Alerts" });
            if (url.Contains("hooks.slack.com")) return body == "{}" ? new(HttpStatusCode.BadRequest) { Content = new StringContent("no_text") } : Say(new { });
            return Say(new { ok = true });
        }
    }
}

[Collection("background jobs")]
public class AlertsTests(AlertApp app) : IClassFixture<AlertApp>
{
    const string Token = "123456:AAAAAAAAAAAAAAAAAAAAAAAAAAAAAAAAAAA";

    [Fact]
    public void Down_needs_two_failures_and_recovery_is_announced_once()
    {
        Assert.Equal(("up", 1, null), SiteMonitor.Step("up", 0, false));
        Assert.Equal(("down", 2, "down"), SiteMonitor.Step("up", 1, false));
        Assert.Equal(("down", 3, null), SiteMonitor.Step("down", 2, false));
        Assert.Equal(("up", 0, "up"), SiteMonitor.Step("down", 3, true));
        Assert.Equal(("up", 0, null), SiteMonitor.Step("unknown", 1, true));
    }

    [Fact]
    public async Task The_domain_end_date_comes_from_the_registry()
    {
        app.Fake();
        Assert.Equal(new DateTime(2099, 6, 28, 20, 26, 52), await app.Get<SiteMonitor>().Expiry("acme.test"));
    }

    [Fact]
    public void Warnings_come_once_per_limit_and_names_are_read_correctly()
    {
        int[] limits = [21, 7, 1];
        Assert.Equal((null, false), SiteMonitor.Due(40, limits, 7));
        Assert.Equal((21, true), SiteMonitor.Due(20, limits, null));
        Assert.Equal((21, false), SiteMonitor.Due(19, limits, 21));
        Assert.Equal((7, true), SiteMonitor.Due(6, limits, 21));
        Assert.Equal("example.com", SiteMonitor.Registrable("www.example.com"));
        Assert.Equal("example.com.bd", SiteMonitor.Registrable("shop.example.com.bd"));
        Assert.True(SiteMonitor.NoIndex("<meta name='robots' content='noindex, follow'>", null));
        Assert.True(SiteMonitor.NoIndex("", "noindex"));
        Assert.False(SiteMonitor.NoIndex("<!-- <meta name=robots content=noindex> --><meta name=robots content='index, max-image-preview:large'>", null));
    }

    async Task<JsonNode> Save(string id, object values) => await app.Call("integrations/save", new { id, values });

    async Task Until(Func<Task<bool>> done)
    {
        for (var i = 0; i < 150; i++) { if (await done()) return; await Task.Delay(100); }
        Assert.Fail("It did not happen in 15 seconds.");
    }

    List<(string Url, string Body)> Posted(string part) { lock (app.Sent) return app.Sent.Where(s => s.Url.Contains(part) && s.Body != "" && s.Body != "{}").ToList(); }

    [Fact]
    public async Task Channels_connect_and_alerts_reach_them()
    {
        app.Fake();
        var token = new Dictionary<string, string> { ["Telegram:BotToken"] = Token };
        var waiting = await Save("telegram", token);
        Assert.False((bool)waiting["ok"]!);
        Assert.Contains("https://t.me/acme_bot", (string)waiting["fix"]!);
        app.Written = true;
        var found = await Save("telegram", token);
        Assert.True((bool)found["ok"]!, found.ToJsonString());
        Assert.Contains("Sam", (string)found["message"]!);

        Assert.True((bool)(await Save("discord", new Dictionary<string, string> { ["Discord:WebhookUrl"] = "https://discord.com/api/webhooks/1/abc" }))["ok"]!);
        Assert.True((bool)(await Save("slack", new Dictionary<string, string> { ["Slack:WebhookUrl"] = "https://hooks.slack.com/services/T0/B0/xyz" }))["ok"]!);
        var ntfy = await Save("ntfy", new Dictionary<string, string>());
        Assert.Contains("seocenter-", (string)ntfy["message"]!);
        Assert.Empty(Posted(""));

        // Email signs in without sending, and refuses a password the server does not take.
        var smtp = new Dictionary<string, string> { ["Smtp:Provider"] = "other", ["Smtp:Host"] = "127.0.0.1", ["Smtp:Port"] = app.Mail.Port.ToString(), ["Smtp:From"] = "seo@example.com" };
        var signed = await Save("email", smtp);
        Assert.True((bool)signed["ok"]!, signed.ToJsonString());
        smtp["Smtp:User"] = "me"; smtp["Smtp:Password"] = "wrong";
        Assert.False((bool)(await Save("email", smtp))["ok"]!);
        Assert.Empty(app.Mail.Messages);

        // Nothing goes anywhere until a channel is switched on.
        var sender = app.Get<AlertSender>();
        await sender.Raise(app.ProjectId, new("monitor", "quiet", "quiet"));
        Assert.Empty((await app.Call("alerts/get"))["log"]!.AsArray());

        app.DiscordBroken = true;
        foreach (var channel in new[] { "telegram", "discord", "email" }) await app.Call("alerts/set", new { channel, on = true });
        await app.Call("alerts/set", new { channel = "slack", on = true, kinds = new[] { "audit" } });
        await app.Get<AlertSender>().Raise(app.ProjectId, new("monitor", "site is down", "Two checks <failed>."));
        await Until(async () => (await app.Call("alerts/get"))["log"]!.AsArray().Count(e => (string)e!["status"]! != "waiting") == 3);
        var log = (await app.Call("alerts/get"))["log"]!.AsArray().ToDictionary(e => (string)e!["channel"]!, e => (string)e!["status"]!);
        Assert.Equal("sent", log["telegram"]);
        Assert.Equal("failed", log["discord"]);
        Assert.Equal("sent", log["email"]);
        Assert.False(log.ContainsKey("slack"));
        Assert.Contains("4242", Posted("sendMessage").Single().Body);
        Assert.Contains("owner@example.com", Assert.Single(app.Mail.Messages));

        var test = await app.Call("alerts/test", new { channel = "discord" });
        Assert.False((bool)test["ok"]!);
        Assert.DoesNotContain("webhooks", (string)test["message"]!);

        // The monitor: two failed checks make the site down, one good one brings it back.
        var status = 200;
        var page = "<html></html>";
        var builder = WebApplication.CreateSlimBuilder();
        builder.WebHost.UseUrls("http://127.0.0.1:0");
        await using var site = builder.Build();
        site.MapGet("/", () => Results.Content(page, "text/html", statusCode: status));
        await site.StartAsync();
        var url = site.Urls.First();
        var db = app.Get<SeoDb>();
        await db.Database.ExecuteSqlAsync($"update projects set domain = {url} where id = {app.ProjectId}");
        await app.Call("monitor/start");
        await Until(async () => (await app.Call("monitor/get"))["checkedAt"] is not null);

        async Task<JsonNode> Check()
        {
            await db.Database.ExecuteSqlAsync($"update monitor_sites set checked_at = null");
            await app.Get<SiteMonitor>().Run();
            return await app.Call("monitor/get");
        }
        status = 500;
        Assert.Equal("up", (string)(await Check())["state"]!);
        Assert.Equal("down", (string)(await Check())["state"]!);
        status = 200;
        page = "<meta name=\"robots\" content=\"noindex\">";
        var after = await Check();
        Assert.Equal("up", (string)after["state"]!);
        Assert.True((bool)after["noindex"]!);
        var events = after["events"]!.AsArray().Select(e => (string)e!["text"]!).ToList();
        Assert.Equal(3, events.Count);
        Assert.Contains(events, e => e.Contains("is down"));
        Assert.Contains(events, e => e.Contains("is back up"));
        await Until(async () => { await Task.CompletedTask; return Posted("sendMessage").Count == 4; });

        // Monday's short text goes to chats once.
        app.Google.Answer = (address, body) => address.EndsWith("/sites") ? new { siteEntry = new[] { new { siteUrl = "sc-domain:acme.test", permissionLevel = "siteOwner" } } }
            : !address.Contains("searchAnalytics") ? null
            : new { rows = new[] { new { keys = new[] { "x" }, clicks = 7, impressions = 90, ctr = 0.07, position = 4.0 } } };
        await app.ConnectGoogle("gsc");
        await app.Call("gsc/setGscSite", new { accountId = "g-1", siteUrl = "sc-domain:acme.test" });
        await app.Get<WeeklyReport>().Send();
        await app.Get<WeeklyReport>().Send();
        await Until(async () => { await Task.CompletedTask; return Posted("sendMessage").Count == 5; });
        Assert.Contains("Clicks 7", Posted("sendMessage").Last().Body);

        await app.Call("monitor/stop");
        Assert.False((bool)(await app.Call("monitor/get"))["on"]!);
    }
}
