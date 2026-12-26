using System.Net;
using System.Net.Http.Json;
using System.Text;
using System.Text.Json.Nodes;
using Microsoft.AspNetCore.Hosting;
using Microsoft.AspNetCore.Mvc.Testing;
using Microsoft.Extensions.Configuration;
using Microsoft.Extensions.DependencyInjection;
using Seo.Api.Core;
using Seo.Api.Data;
using Seo.Api.Integrations;
using Seo.Api.Providers;

namespace Seo.Tests;

public class QuickConnectTests(App app) : IClassFixture<App>
{
    class Fake : HttpMessageHandler
    {
        public List<string> Asked { get; } = [];
        protected override async Task<HttpResponseMessage> SendAsync(HttpRequestMessage request, CancellationToken stop)
        {
            var url = request.RequestUri!.ToString();
            var body = request.Content is null ? "" : await request.Content.ReadAsStringAsync(stop);
            Asked.Add($"{url} {request.Headers.Authorization} {body}");
            var answer = url.EndsWith("/auth/keys") ? """{"key":"sk-or-v1-fromoauth0123456789"}"""
                : url.Contains("runPagespeed") ? "{}" : """{"choices":[{"message":{"content":"pong"}}]}""";
            return new(HttpStatusCode.OK) { Content = new StringContent(answer, Encoding.UTF8, "application/json") };
        }
    }

    /// <summary>The app with OpenRouter and Google's speed test played by <paramref name="fake"/>, signed in as the owner.</summary>
    async Task<HttpClient> Client(Fake fake, WebApplicationFactory<Program> factory, string email = "owner@example.com")
    {
        var client = factory.CreateClient(new() { AllowAutoRedirect = false });
        (await client.PostAsJsonAsync("/api/auth/sign-in/email", new { email, password = "correct horse battery" })).EnsureSuccessStatusCode();
        return client;
    }

    WebApplicationFactory<Program> Faked(Fake fake) => app.WithWebHostBuilder(b => b.ConfigureServices(s =>
    {
        s.AddHttpClient("openrouter").ConfigurePrimaryHttpMessageHandler(() => fake);
        s.AddHttpClient("google").ConfigurePrimaryHttpMessageHandler(() => fake);
    }));

    /// <summary>Reads as the server's own team, the only one here.</summary>
    static T Ours<T>(WebApplicationFactory<Program> factory, Func<IServiceProvider, T> read)
    {
        CostScope.Current = CostScope.For(factory.Services.GetRequiredService<SettingsStore>().ServerTeam!);
        try { return read(factory.Services); }
        finally { CostScope.Current = null; }
    }

    static async Task<JsonNode> Call(HttpClient client, string function, object input)
    {
        var response = await client.PostAsJsonAsync("/api/rpc/" + function, input);
        var text = await response.Content.ReadAsStringAsync();
        Assert.True(response.IsSuccessStatusCode, text);
        return JsonNode.Parse(text)!;
    }

    [Theory]
    [InlineData("sk-or-v1-abcdefabcdef", true, "ai:openrouter")]
    [InlineData("export GROQ_API_KEY=\"gsk_abcdefabcdefabcd\"", true, "ai:groq")]
    [InlineData("rudra_abcdefabcdefabcd", true, "ai:chithii")]
    [InlineData("tvly-abcdefabcdefabcd", true, "web-search:tavily")]
    [InlineData("opr_live_abcdefabcdef", true, "openpagerank")]
    [InlineData("AIza" + "SyA-abcdefghijklmnopqrstuvwxyz12345", true, "google-api,ai:gemini,google-maps")]
    [InlineData("123456789:" + "AAHabcdefghijklmnopqrstuvwxyz012345", true, "telegram")]
    [InlineData("https://hooks.slack.com/services/T0/B0/abc", true, "slack")]
    [InlineData("https://discord.com/api/webhooks/123/abc_-", true, "discord")]
    [InlineData("123-abc.apps.googleusercontent.com", true, "google-signin")]
    [InlineData("0123456789abcdef0123456789abcdef", false, "ai:gemini,ai:mistral,google-api,bing,serpapi,web-search:exa,context-dev")]
    [InlineData("hello there", false, "")]
    [InlineData("https://evil.example/hook", false, "")]
    public void Keys_are_recognized_by_shape(string text, bool sure, string ids)
    {
        var found = KeyShapes.Recognize(KeyShapes.Clean(text));
        Assert.Equal((sure, ids), (found.Sure, string.Join(',', found.Guesses.Select(g => g.Id))));
    }

    [Fact]
    public async Task A_key_with_several_owners_is_asked_about_and_sent_nowhere()
    {
        var fake = new Fake();
        await using var factory = Faked(fake);
        using var client = await Client(fake, factory);
        const string key = "AIza" + "SyA-abcdefghijklmnopqrstuvwxyz12345";
        var asked = await Call(client, "integrations/quick", new { text = key });
        Assert.Equal(3, asked["choices"]!.AsArray().Count);
        Assert.DoesNotContain(key, asked.ToJsonString());
        Assert.Empty(fake.Asked);
        var wrong = await client.PostAsJsonAsync("/api/rpc/integrations/quick", new { text = key, choice = "bing" });
        Assert.Equal(HttpStatusCode.BadRequest, wrong.StatusCode);
    }

    [Fact]
    public async Task A_recognized_key_is_tested_and_saved_without_coming_back()
    {
        var fake = new Fake();
        await using var factory = Faked(fake);
        using var client = await Client(fake, factory);
        const string key = "sk-or-v1-pastedpastedpasted";
        // The test server already has an AI helper, so replacing it is asked about.
        var asked = await Call(client, "integrations/quick", new { text = key });
        Assert.True((bool)asked["choices"]![0]!["replaces"]!);
        var saved = await Call(client, "integrations/quick", new { text = key, choice = "ai:openrouter" });
        Assert.True((bool)saved["ok"]!, saved.ToJsonString());
        Assert.DoesNotContain(key, saved.ToJsonString());
        Assert.Equal(key, Ours(factory, s => s.GetRequiredService<IConfiguration>()["Ai:ApiKey"]));
        Assert.All(fake.Asked, a => Assert.StartsWith("https://openrouter.ai/", a));
    }

    [Fact]
    public async Task OpenRouter_connects_in_one_click_once_and_only_for_the_session_that_asked()
    {
        var fake = new Fake();
        await using var factory = Faked(fake);
        using var client = await Client(fake, factory);
        using var other = await Client(fake, factory);

        var started = await Call(client, "integrations/openrouter", new { back = "/settings" });
        var url = new Uri((string)started["url"]!);
        var query = Microsoft.AspNetCore.WebUtilities.QueryHelpers.ParseQuery(url.Query);
        Assert.Equal("S256", query["code_challenge_method"].ToString());
        var back = $"/api/openrouter/callback?code=abc&state={query["state"]}";

        var foreign = await other.GetAsync(back);
        Assert.True(foreign.Headers.Location is not null, $"{foreign.StatusCode} {await foreign.Content.ReadAsStringAsync()}");
        Assert.Equal("/?openrouter=expired", foreign.Headers.Location!.ToString());
        Assert.Empty(fake.Asked);
        var done = await client.GetAsync(back);
        Assert.Equal("/settings?openrouter=ok", done.Headers.Location!.ToString());
        Assert.Equal("sk-or-v1-fromoauth0123456789", Ours(factory, s => s.GetRequiredService<IConfiguration>()["Ai:ApiKey"]));
        var verifier = (string)JsonNode.Parse(fake.Asked[0][fake.Asked[0].IndexOf('{')..])!["code_verifier"]!;
        Assert.Equal(query["code_challenge"].ToString(), Microsoft.AspNetCore.WebUtilities.WebEncoders.Base64UrlEncode(System.Security.Cryptography.SHA256.HashData(Encoding.ASCII.GetBytes(verifier))));
        Assert.DoesNotContain("fromoauth", (await Call(client, "integrations/list", new { })).ToJsonString());
        Assert.Equal("/?openrouter=expired", (await client.GetAsync(back)).Headers.Location!.ToString());
    }

    [Fact]
    public async Task Only_those_who_manage_integrations_may_connect()
    {
        await Role("member");
        try
        {
            foreach (var (function, input) in new (string, object)[] { ("quick", new { text = "gsk_abcdefabcdefabcd", projectId = "" }), ("openrouter", new { projectId = "" }), ("speedSignIn", new { projectId = "" }) })
                Assert.Equal(HttpStatusCode.Forbidden, (await app.Try("integrations/" + function, input)).Status);
        }
        finally { await Role("owner"); }
    }

    async Task Role(string role)
    {
        using var scope = app.Services.CreateScope();
        var db = scope.ServiceProvider.GetRequiredService<SeoDb>();
        foreach (var member in db.Members) member.Role = role;
        await db.SaveChangesAsync();
    }

    [Fact]
    public async Task Speed_tests_can_use_the_google_sign_in_instead_of_a_key()
    {
        var fake = new Fake();
        await using var factory = Faked(fake);
        using var client = await Client(fake, factory);
        Assert.False((bool)(await Call(client, "integrations/speedSignIn", new { }))["ok"]!);
        Assert.False(Ours(factory, s => s.GetRequiredService<PageSpeed>().Configured));

        using (var scope = factory.Services.CreateScope())
        {
            var db = scope.ServiceProvider.GetRequiredService<SeoDb>();
            var owner = db.Users.Single(u => u.Email == "owner@example.com");
            db.Accounts.Add(new()
            {
                Id = Guid.NewGuid().ToString(), UserId = owner.Id, ProviderId = GoogleProduct.SearchConsole.ProviderId, AccountId = "g1",
                AccessToken = scope.ServiceProvider.GetRequiredService<Secrets>().Seal("ya29.token"), AccessTokenExpiresAt = Clock.Now().AddHours(1),
                CreatedAt = Clock.Now(), UpdatedAt = Clock.Now(),
            });
            await db.SaveChangesAsync();
        }
        var connected = await Call(client, "integrations/speedSignIn", new { });
        Assert.True((bool)connected["ok"]!, connected.ToJsonString());
        Assert.Equal(("on", false), ((string)connected["item"]!["status"]!, (bool)connected["item"]!["fromFile"]!));
        Assert.Contains(fake.Asked, a => a.Contains("runPagespeed") && a.Contains("Bearer ya29.token"));
        var speed = factory.Services.GetRequiredService<PageSpeed>();
        Assert.Equal((true, false), Ours(factory, _ => (speed.Configured, speed.HasKey)));

        await Call(client, "integrations/remove", new { id = "google-api" });
        Assert.False(Ours(factory, _ => speed.Configured));
    }

    [Fact]
    public void The_free_setup_has_everything_it_shows()
    {
        var ranked = typeof(IIntegration).Assembly.GetTypes().Where(t => t.IsClass && !t.IsAbstract && t.IsAssignableTo(typeof(IIntegration)))
            .Select(t => ((IIntegration)ActivatorUtilities.CreateInstance(app.Services, t)).Info).Where(i => i.Rank is not null).ToList();
        Assert.NotEmpty(ranked);
        Assert.Equal(ranked.Count, ranked.Select(i => i.Rank).Distinct().Count());
        Assert.All(ranked, i => Assert.True(i.Cost != Cost.Paid && i.Minutes > 0 && i.KeyPage!.StartsWith("https://"), i.Id));
    }
}
