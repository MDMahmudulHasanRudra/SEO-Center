using System.Net;
using System.Net.Http.Json;
using System.Text.Json.Nodes;
using Microsoft.AspNetCore.Hosting;
using Microsoft.EntityFrameworkCore;
using Microsoft.Extensions.Configuration;
using Microsoft.Extensions.DependencyInjection;
using Seo.Api.Alerts;
using Seo.Api.Core;
using Seo.Api.Data;
using Seo.Api.Features;
using Seo.Api.Integrations;
using Seo.Api.Jobs;
using Seo.Api.Providers;

namespace Seo.Tests;

/// <summary>Two customers on one server, with the outside services they connect played by this class.</summary>
public class CustomerApp : TenantApp
{
    public List<(string Url, string Body)> Sent { get; } = [];

    protected override void ConfigureWebHost(IWebHostBuilder builder)
    {
        base.ConfigureWebHost(builder);
        builder.UseSetting("SerpApi:ApiKey", "server-serp-key").UseSetting("SerpApi:MonthlyBudget", "3");
        builder.ConfigureServices(s =>
        {
            foreach (var name in new[] { "serpapi", "google-maps" }) s.AddHttpClient(name).ConfigurePrimaryHttpMessageHandler(() => new Handler(this));
        });
    }

    public void FakeChats() => Get<AlertWeb>().Network = new Handler(this);
    public List<(string Url, string Body)> To(string part) { lock (Sent) return Sent.Where(s => s.Url.Contains(part)).ToList(); }

    class Handler(CustomerApp app) : HttpMessageHandler
    {
        protected override async Task<HttpResponseMessage> SendAsync(HttpRequestMessage request, CancellationToken stop)
        {
            var url = request.RequestUri!.ToString();
            var body = request.Content is null ? "" : await request.Content.ReadAsStringAsync(stop);
            lock (app.Sent) app.Sent.Add((url, body));
            object answer = url.Contains("createSession") ? new { session = "session-of-" + url.Split("key=")[1], expiry = DateTimeOffset.UtcNow.AddDays(1).ToUnixTimeSeconds().ToString() }
                : url.Contains("viewport") ? new { copyright = "Map" } : new { name = "Alerts", organic_results = Array.Empty<object>() };
            return new(HttpStatusCode.OK) { Content = JsonContent.Create(answer) };
        }
    }
}

[Collection("background jobs")]
public class CustomerTests(CustomerApp app) : IClassFixture<CustomerApp>
{
    SettingsStore Store => app.Get<SettingsStore>();
    IConfiguration Config => app.Get<IConfiguration>();

    internal static async Task<(HttpStatusCode Status, string Text)> Post(HttpClient web, string function, object body)
    {
        var response = await web.PostAsJsonAsync("/api/rpc/" + function, body);
        return (response.StatusCode, await response.Content.ReadAsStringAsync());
    }

    internal static async Task<JsonNode> Ok(HttpClient web, string function, object body)
    {
        var (status, text) = await Post(web, function, body);
        Assert.True(status == HttpStatusCode.OK, $"{function}: {(int)status} {text}");
        return text is "" or "null" ? new JsonObject() : JsonNode.Parse(text)!;
    }

    static object Values(string id, params (string Key, string Value)[] values) => new { id, values = values.ToDictionary(v => v.Key, v => v.Value), anyway = true };

    /// <summary>What code working for this team reads. Restores the caller's own scope.</summary>
    T As<T>(string? organization, Func<T> read)
    {
        var before = CostScope.Current;
        CostScope.Current = organization is null ? null : CostScope.For(organization);
        try { return read(); }
        finally { CostScope.Current = before; }
    }

    static JsonNode Item(JsonNode list, string id) => list["items"]!.AsArray().Single(i => (string)i!["id"]! == id)!;

    async Task Until(Func<Task<bool>> done)
    {
        for (var i = 0; i < 150; i++) { if (await done()) return; await Task.Delay(100); }
        Assert.Fail("It did not happen in 15 seconds.");
    }

    async Task Set(string organization, string key, string? value) => await Store.Save(organization, new Dictionary<string, (string?, bool)> { [key] = (value, true) }, "test");

    [Fact]
    public async Task Each_team_uses_its_own_keys_and_nobody_elses()
    {
        var (ours, theirs) = (app.Owner.OrganizationId, app.Stranger.OrganizationId);
        // The server's own keys, from .env, are not a new customer's to spend. Nor are they for work that names no team.
        Assert.Equal("installers-bing-key", As(ours, () => Config["Bing:ApiKey"]));
        foreach (var key in new[] { "Bing:ApiKey", "DataForSeo:ApiKey", "OpenRouter:ApiKey", "SerpApi:ApiKey" })
        {
            Assert.Null(As(theirs, () => Config[key]));
            Assert.Null(As(null, () => Config[key]));
        }
        var list = await Ok(app.Stranger.Web, "integrations/list", new { });
        Assert.True((bool)list["canManage"]!);
        Assert.False((bool)list["runsServer"]!);
        Assert.Equal("off", (string)Item(list, "bing")["status"]!);

        const string mine = "sk-or-v1-0123456789abcdefSTRANGERTAIL";
        await Ok(app.Stranger.Web, "integrations/save", Values("ai", ("Ai:Provider", "openrouter"), ("Ai:ApiKey", mine)));
        try
        {
            Assert.Equal(mine, As(theirs, () => Config["Ai:ApiKey"]));
            Assert.Null(As(ours, () => Config["Ai:ApiKey"]));
            Assert.Equal("sample", As(ours, () => Config["OpenRouter:ApiKey"]));
            // Neither team sees that the other connected anything: no letters of the key, no check.
            var other = (await app.Call("integrations/list")).ToJsonString();
            Assert.DoesNotContain("TAIL", other);
            Assert.DoesNotContain("••••TAIL", Item(JsonNode.Parse(other)!, "ai").ToJsonString());
            Assert.NotEmpty(Item(await Ok(app.Stranger.Web, "integrations/list", new { }), "ai")["checks"]!.AsArray());
            Assert.Empty(Item(JsonNode.Parse(other)!, "ai")["checks"]!.AsArray());

            // A restart reads the same thing back, and the server's own set was not touched.
            await Store.Load();
            Assert.Equal(mine, As(theirs, () => Config["Ai:ApiKey"]));
            Assert.Null(As(ours, () => Config["Ai:ApiKey"]));
            Assert.Equal(0, await app.Get<SeoDb>().Database.SqlQuery<int>($"select count(*)::int as \"Value\" from app_settings where key like 'Ai:%'").SingleAsync());

            // Removing the server team's one leaves the customer's alone.
            await app.Call("integrations/remove", new { id = "ai" });
            Assert.Equal(mine, As(theirs, () => Config["Ai:ApiKey"]));
        }
        finally { foreach (var key in new[] { "Ai:Provider", "Ai:ApiKey", "OpenRouter:ApiKey" }) { await Set(ours, key, null); await Set(theirs, key, null); } }
    }

    [Fact]
    public async Task A_customer_cannot_change_what_the_server_shares_or_reach_the_server_itself()
    {
        var before = Config["Google:ClientId"];
        foreach (var (id, key) in new[] { ("google-signin", "Google:ClientId"), ("email", "Smtp:Host") })
        {
            Assert.Equal(HttpStatusCode.Forbidden, (await Post(app.Stranger.Web, "integrations/save", Values(id, (key, "evil.example.com")))).Status);
            Assert.Equal(HttpStatusCode.Forbidden, (await Post(app.Stranger.Web, "integrations/test", new { id })).Status);
            Assert.Equal(HttpStatusCode.Forbidden, (await Post(app.Stranger.Web, "integrations/remove", new { id })).Status);
        }
        Assert.Equal(before, Config["Google:ClientId"]);
        await Assert.ThrowsAsync<InvalidOperationException>(() => Set(app.Stranger.OrganizationId, "Smtp:Host", "evil.example.com"));

        // Programs on the server's own machine are for the team that runs it.
        foreach (var local in new[] { "ollama", "lmstudio" })
            Assert.Equal(HttpStatusCode.BadRequest, (await Post(app.Stranger.Web, "integrations/save", Values("ai", ("Ai:Provider", local)))).Status);
        Assert.DoesNotContain("ollama", (await Ok(app.Stranger.Web, "integrations/list", new { })).ToJsonString(), StringComparison.OrdinalIgnoreCase);
        Assert.Contains("ollama", (await app.Call("integrations/list")).ToJsonString());

        foreach (var function in new[] { "server/getSettings", "server/setOpenSignUp" })
            foreach (var who in new[] { app.Stranger, app.Member })
                Assert.Equal(HttpStatusCode.Forbidden, (await Post(who.Web, function, new { open = true })).Status);
        Assert.False(ServerSettings.OpenSignUp(Config));

        var health = await Ok(app.Stranger.Web, "system/health", new { });
        Assert.Null(health["server"]);
        Assert.NotNull((await app.Call("system/health"))["server"]);
    }

    [Fact]
    public async Task Alerts_go_to_the_chat_of_the_team_whose_website_it_is()
    {
        app.FakeChats();
        async Task Connect(TenantApp.Person who, string hook)
        {
            await Ok(who.Web, "integrations/save", Values("discord", ("Discord:WebhookUrl", "https://discord.com/api/webhooks/1/" + hook)));
        }
        await Connect(app.Owner, "ours");
        // Not connected by them, so not theirs to use.
        var channels = (await Ok(app.Stranger.Web, "alerts/get", new { projectId = app.Stranger.ProjectId })).ToJsonString();
        Assert.False((bool)JsonNode.Parse(channels)!["channels"]!.AsArray().Single(c => (string)c!["id"]! == "discord")!["connected"]!);
        await Connect(app.Stranger, "theirs");
        await Ok(app.Owner.Web, "alerts/set", new { projectId = app.Owner.ProjectId, channel = "discord", on = true });
        await Ok(app.Stranger.Web, "alerts/set", new { projectId = app.Stranger.ProjectId, channel = "discord", on = true });
        lock (app.Sent) app.Sent.Clear();

        await app.Get<AlertSender>().Raise(app.Stranger.ProjectId, new("monitor", "their site is down", "x"));
        await app.Get<AlertSender>().Raise(app.Owner.ProjectId, new("monitor", "our site is down", "x"));
        await Until(() => Task.FromResult(app.To("discord.com").Count(s => s.Body != "") >= 2));
        Assert.Contains("their site is down", Assert.Single(app.To("webhooks/1/theirs")).Body);
        Assert.Contains("our site is down", Assert.Single(app.To("webhooks/1/ours")).Body);
    }

    [Fact]
    public async Task Allowances_and_stored_answers_are_kept_per_team()
    {
        var (ours, theirs) = (app.Owner.OrganizationId, app.Stranger.OrganizationId);
        await Set(theirs, "SerpApi:ApiKey", "their-serp-key");
        await Ok(app.Stranger.Web, "projects/updateProject", new { projectId = app.Stranger.ProjectId, name = "Theirs", domain = "theirs.test" });
        async Task<JsonNode> Check(TenantApp.Person who)
        {
            await Ok(who.Web, "freeRanks/add", new { projectId = who.ProjectId, keywords = new[] { "red shoes" } });
            var id = (string)(await Ok(who.Web, "freeRanks/get", new { projectId = who.ProjectId }))["keywords"]!.AsArray()[0]!["id"]!;
            return await Ok(who.Web, "freeRanks/checkLive", new { projectId = who.ProjectId, id, device = "mobile", pages = 1 });
        }
        Assert.Equal(2, (int)(await Check(app.Owner))["left"]!);
        Assert.Equal(249, (int)(await Check(app.Stranger))["left"]!);
        Assert.Contains("server-serp-key", app.To("serpapi")[0].Url);
        Assert.Contains("their-serp-key", app.To("serpapi")[^1].Url);

        Assert.NotEqual(As(ours, () => Cache.Key("domain:overview", "a.test")), As(theirs, () => Cache.Key("domain:overview", "a.test")));
        Assert.Equal(As(ours, () => Cache.Public("wikipedia", "a")), As(theirs, () => Cache.Public("wikipedia", "a")));

        // Google ties a map session to the key that opened it.
        await Set(ours, "GoogleMaps:ApiKey", "our-map");
        await Set(theirs, "GoogleMaps:ApiKey", "their-map");
        var maps = app.Get<GoogleMaps>();
        foreach (var team in new[] { ours, theirs }) await As(team, () => maps.Copyright(3, 1, 0, 1, 0));
        Assert.All(app.To("viewport"), s => Assert.Contains($"session=session-of-{s.Url.Split("&key=")[1].Split('&')[0]}", s.Url));
        Assert.Equal(2, app.To("viewport").Count);
        await Set(ours, "GoogleMaps:ApiKey", null);
        foreach (var key in new[] { "GoogleMaps:ApiKey", "SerpApi:ApiKey" }) await Set(theirs, key, null);
    }

    [Fact]
    public async Task Work_in_the_background_uses_the_key_of_the_team_it_is_for()
    {
        var db = app.Get<SeoDb>();
        var who = app.Stranger;
        async Task<string> Run()
        {
            var id = Guid.NewGuid().ToString();
            var now = Clock.NowIso();
            db.AiTrackers.Add(new() { Id = "t" + id, ProjectId = who.ProjectId, Chatgpt = true, LocationCode = 2840, LanguageCode = "en", ScheduleInterval = "manual", CreatedAt = now });
            db.AiPrompts.Add(new() { Id = "p" + id, TrackerId = "t" + id, Topic = "x", Text = "best shoes", CreatedAt = now });
            db.AiRuns.Add(new() { Id = id, TrackerId = "t" + id, ProjectId = who.ProjectId, Trigger = "manual", Status = "running", LocationCode = 2840, LanguageCode = "en", CreatedAt = now });
            db.AiObservations.Add(new() { Id = "o" + id, RunId = id, PromptId = "p" + id, Engine = "claude", Status = "pending" });
            await db.SaveChangesAsync();
            await app.Get<IServiceScopeFactory>().CreateScope().ServiceProvider.CreateInstance<AiVisibilityJob>().Begin(id);
            var status = await db.AiObservations.AsNoTracking().Where(o => o.Id == "o" + id).Select(o => o.Status).SingleAsync();
            db.ChangeTracker.Clear();
            await db.AiTrackers.Where(t => t.Id == "t" + id).ExecuteDeleteAsync();
            return status;
        }
        // Without a key of their own nothing is asked, although the server has one.
        Assert.Equal("failed", await Run());
        await Set(who.OrganizationId, "DataForSeo:ApiKey", "sample");
        Assert.Equal("completed", await Run());
        await Set(who.OrganizationId, "DataForSeo:ApiKey", null);
    }

    [Fact]
    public async Task The_team_that_runs_the_server_stays_that_team()
    {
        Assert.Equal(app.Owner.OrganizationId, Store.ServerTeam);
        // Even an older team cannot move up into its place.
        await app.Get<SeoDb>().Organizations.Where(o => o.Id == app.Stranger.OrganizationId).ExecuteUpdateAsync(s => s.SetProperty(o => o.CreatedAt, new DateTime(2001, 1, 1, 0, 0, 0, DateTimeKind.Utc)));
        await Store.Claim(app.Stranger.OrganizationId);
        Assert.Equal(app.Owner.OrganizationId, Store.ServerTeam);
        Assert.Null(As(app.Stranger.OrganizationId, () => Config["Bing:ApiKey"]));
    }
}

/// <summary>Apart from the others, because it would take the server's owner away.</summary>
public class ServerOwnerTests(TenantApp app) : IClassFixture<TenantApp>
{
    [Fact]
    public async Task The_servers_team_cannot_be_deleted_while_others_use_the_server()
    {
        await app.Get<SeoDb>().Members.Where(m => m.OrganizationId == app.Owner.OrganizationId && m.UserId != app.Owner.UserId).ExecuteDeleteAsync();
        async Task<JsonNode> Delete() => await app.Call("account-deletion/requestAccountDeletion", new { confirmEmail = app.Owner.Email, password = "correct horse battery" });
        var refused = await Delete();
        Assert.False((bool)refused["ok"]!);
        Assert.Contains("runs this server", (string)refused["message"]!);
        await app.Get<SeoDb>().Organizations.Where(o => o.Id != app.Owner.OrganizationId).ExecuteDeleteAsync();
        Assert.True((bool)(await Delete())["ok"]!);
    }
}

/// <summary>On a server of its own, because only a few accounts a minute may be made from one address.</summary>
public class OpenSignUpTests(App app) : IClassFixture<App>
{
    [Fact]
    public async Task Anyone_can_start_a_team_of_their_own_only_while_sign_up_is_open()
    {
        const string password = "correct horse battery";
        var ours = app.Get<SettingsStore>().ServerTeam!;
        async Task<HttpStatusCode> SignUp(HttpClient web, string email)
        {
            var made = await web.PostAsJsonAsync("/api/auth/sign-up/email", new { email, password, name = email.Split('@')[0] });
            if (made.IsSuccessStatusCode) (await web.PostAsJsonAsync("/api/auth/sign-in/email", new { email, password })).EnsureSuccessStatusCode();
            return made.StatusCode;
        }
        async Task<bool> Open() => (bool)(await app.Web.GetFromJsonAsync<JsonNode>("/api/sign-up-status"))!["open"]!;
        Assert.False(await Open());
        using var web = app.CreateClient();
        Assert.False((int)await SignUp(web, "new@example.com") < 300);

        Assert.True((bool)(await app.Call("server/setOpenSignUp", new { open = true }))["openSignUp"]!);
        try
        {
            Assert.True(await Open());
            Assert.Equal(HttpStatusCode.OK, await SignUp(web, "new@example.com"));
            // The first page asks several things at once.
            var answers = await Task.WhenAll(Enumerable.Range(0, 8).Select(_ => CustomerTests.Post(web, "organization/getOrganizationContext", new { })));
            Assert.All(answers, a => Assert.Equal(HttpStatusCode.OK, a.Status));
            var team = Assert.Single(answers.Select(a => (string)JsonNode.Parse(a.Text)!["organizationId"]!).Distinct());
            var db = app.Get<SeoDb>();
            var member = await db.Members.AsNoTracking().Include(m => m.User).Where(m => m.User.Email == "new@example.com").SingleAsync();
            Assert.Equal((team, "owner"), (member.OrganizationId, member.Role));
            Assert.Equal(ours, app.Get<SettingsStore>().ServerTeam);

            // An empty place of their own: no website, no key, no person of anybody else's.
            Assert.DoesNotContain("acme.test", (await CustomerTests.Ok(web, "projects/getProjects", new { })).ToJsonString());
            Assert.Equal(HttpStatusCode.NotFound, (await CustomerTests.Post(web, "keywords/getSavedKeywords", new { projectId = app.ProjectId })).Status);
            Assert.All((await CustomerTests.Ok(web, "integrations/list", new { }))["items"]!.AsArray().Where(i => !(bool)i!["shared"]!), i => Assert.Equal("off", (string)i!["status"]!));

            // Someone who was invited joins that team and gets no other.
            var invitation = (string)(await app.Call("organization/sendTeamInvitation", new { email = "invited@example.com", projectIds = new[] { app.ProjectId } }))["invitationId"]!;
            using var invited = app.CreateClient();
            Assert.Equal(HttpStatusCode.OK, await SignUp(invited, "invited@example.com"));
            (await invited.PostAsJsonAsync("/api/auth/organization/accept-invitation", new { invitationId = invitation })).EnsureSuccessStatusCode();
            Assert.Equal(ours, (string)(await CustomerTests.Ok(invited, "organization/getOrganizationContext", new { }))["organizationId"]!);
            Assert.Equal(1, await db.Members.CountAsync(m => m.User.Email == "invited@example.com"));
        }
        finally { await app.Call("server/setOpenSignUp", new { open = false }); }
        using var late = app.CreateClient();
        Assert.False((int)await SignUp(late, "late@example.com") < 300);
        // Those who came while it was open stay.
        await CustomerTests.Ok(web, "projects/getProjects", new { });
    }
}
