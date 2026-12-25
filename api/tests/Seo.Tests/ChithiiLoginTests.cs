using System.Net;
using System.Net.Http.Json;
using System.Security.Cryptography;
using System.Text;
using System.Text.Json;
using Microsoft.AspNetCore.WebUtilities;
using Microsoft.Extensions.Configuration;
using Npgsql;

namespace Seo.Tests;

/// <summary>Opening the app from Chithii. Tokens are made here exactly as Chithii's docs/CUSTOM_APP_GUIDE.md describes.</summary>
public class ChithiiLoginTests : IAsyncLifetime
{
    const string AppId = "cmabc123def456", Secret = "cas_0123456789abcdefghijklmnopqrstuvwxyz", Owner = "owner@example.com", Password = "correct horse battery";
    readonly App app = new();

    public async Task InitializeAsync()
    {
        await app.InitializeAsync();
        var saved = await app.Call("integrations/save", new { id = "chithii", values = new Dictionary<string, string> { ["Chithii:AppId"] = AppId, ["Chithii:Secret"] = Secret } });
        Assert.True((bool)saved["ok"]!, saved.ToJsonString());
    }
    Task IAsyncLifetime.DisposeAsync() => ((IAsyncLifetime)app).DisposeAsync();

    static string Token(string sub, string? email, string path = "/", string aud = AppId, int seconds = 120, string secret = Secret, string iss = "chithii", string role = "OWNER")
    {
        var now = DateTimeOffset.UtcNow.ToUnixTimeSeconds();
        var body = WebEncoders.Base64UrlEncode(JsonSerializer.SerializeToUtf8Bytes(new { v = 1, iss, aud, sub, name = "Rahim", email, role, workspace = new { id = "w", name = "W" }, iat = now, exp = now + seconds, jti = Guid.NewGuid().ToString("N"), path }));
        return body + "." + WebEncoders.Base64UrlEncode(HMACSHA256.HashData(Encoding.UTF8.GetBytes(secret), Encoding.UTF8.GetBytes(body)));
    }

    HttpClient Browser() => app.CreateClient(new() { AllowAutoRedirect = false });
    static Task<HttpResponseMessage> Open(HttpClient web, string token) => web.GetAsync("/chithii/launch?chithii_token=" + token);
    static async Task<string> Who(HttpClient web) => await web.GetStringAsync("/api/auth/get-session");
    static Task<HttpResponseMessage> Connect(HttpClient web, string password) => web.PostAsync("/chithii/connect", new FormUrlEncodedContent([new("password", password)]));

    async Task<object?> Sql(string sql)
    {
        await using var db = NpgsqlDataSource.Create(app.Get<IConfiguration>()["ConnectionStrings:Db"]!);
        await using var command = db.CreateCommand(sql);
        return await command.ExecuteScalarAsync();
    }

    [Fact]
    public async Task A_new_person_joins_as_a_member_and_sees_no_website_yet()
    {
        using var web = Browser();
        var first = await Open(web, Token("s-new", "New@Example.com", "/settings"));
        Assert.Equal((HttpStatusCode.Redirect, "/settings"), (first.StatusCode, first.Headers.Location!.ToString()));
        Assert.Contains("new@example.com", await Who(web));
        // Running the Chithii workspace gives no power here.
        Assert.Equal("member", await Sql("select m.role from member m join \"user\" u on u.id = m.user_id where u.email = 'new@example.com'"));
        Assert.Equal(false, await Sql("select email_verified from \"user\" where email = 'new@example.com'"));
        var projects = await web.PostAsJsonAsync("/api/rpc/projects/getProjects", new { });
        Assert.DoesNotContain("acme.test", await projects.Content.ReadAsStringAsync());

        // Again, with a changed address: the same person, no second account and no second session.
        Assert.Equal(HttpStatusCode.Redirect, (await Open(web, Token("s-new", "changed@example.com"))).StatusCode);
        Assert.Equal(2L, await Sql("select count(*) from \"user\""));
        Assert.Equal(1L, await Sql("select count(*) from session s join \"user\" u on u.id = s.user_id where u.email = 'new@example.com'"));
        Assert.Equal(1L, await Sql("select count(*) from organization"));
    }

    [Fact]
    public async Task Only_a_fresh_unused_token_for_this_app_opens_the_door()
    {
        using var web = Browser();
        var good = Token("s-1", "a@example.com");
        string[] bad = ["", "x", "a.b", "a.b.c", good[..^2] + "zz", "e30." + good.Split('.')[1], Token("s-1", "a@example.com", secret: Secret + "x"), Token("s-1", "a@example.com", aud: "another-app"),
            Token("s-1", "a@example.com", seconds: -1), Token("s-1", "a@example.com", iss: "someone"), Token("", "a@example.com")];
        foreach (var token in bad) Assert.Equal(HttpStatusCode.Unauthorized, (await Open(web, token)).StatusCode);
        Assert.Equal("null", await Who(web));
        Assert.Equal(1L, await Sql("select count(*) from \"user\""));

        // Once only, also when the same link is opened many times at once.
        var tries = await Task.WhenAll(Enumerable.Range(0, 6).Select(async _ => { using var one = Browser(); return (await Open(one, good)).StatusCode; }));
        Assert.Single(tries, HttpStatusCode.Redirect);
        Assert.Equal(HttpStatusCode.Forbidden, (await Open(web, Token("s-2", null))).StatusCode);

        await app.Call("integrations/remove", new { id = "chithii" });
        Assert.Equal(HttpStatusCode.NotFound, (await Open(web, Token("s-1", "a@example.com"))).StatusCode);
    }

    [Theory]
    [InlineData("https://evil.example/x")]
    [InlineData("//evil.example")]
    [InlineData("/\\evil.example")]
    [InlineData("javascript:alert(1)")]
    public async Task It_never_sends_anyone_to_another_website(string path)
    {
        using var web = Browser();
        Assert.Equal("/", (await Open(web, Token("s-path", "p@example.com", path))).Headers.Location!.ToString());
    }

    [Fact]
    public async Task An_existing_account_opens_only_after_its_own_password()
    {
        using var web = Browser();
        var response = await Open(web, Token("s-owner", Owner, "/home"));
        Assert.Equal("/chithii/connect", response.Headers.Location!.ToString());
        Assert.Equal("null", await Who(web));
        Assert.Equal(0L, await Sql("select count(*) from account where provider_id = 'chithii'"));

        var form = await web.GetAsync("/chithii/connect");
        Assert.Contains(Owner, await form.Content.ReadAsStringAsync());
        // Another browser has nothing to connect.
        using var other = Browser();
        Assert.Equal(HttpStatusCode.Unauthorized, (await Connect(other, Password)).StatusCode);
        Assert.Equal(HttpStatusCode.Unauthorized, (await Connect(web, "a guess")).StatusCode);
        Assert.Equal("null", await Who(web));

        var connected = await Connect(web, Password);
        Assert.Equal((HttpStatusCode.Redirect, "/home"), (connected.StatusCode, connected.Headers.Location!.ToString()));
        Assert.Contains(Owner, await Who(web));
        Assert.Equal(HttpStatusCode.Unauthorized, (await Connect(web, Password)).StatusCode);

        using var later = Browser();
        Assert.Equal("/", (await Open(later, Token("s-owner", Owner))).Headers.Location!.ToString());
        Assert.Contains(Owner, await Who(later));
        // Somebody else opening it in the same browser takes over the session, not the account.
        await Open(later, Token("s-else", "else@example.com"));
        Assert.Contains("else@example.com", await Who(later));
        Assert.Equal(2L, await Sql("select count(*) from \"user\""));
    }

    [Fact]
    public async Task Guessing_the_password_is_limited()
    {
        using var web = Browser();
        await Open(web, Token("s-owner", Owner));
        var last = HttpStatusCode.OK;
        for (var i = 0; i < 12; i++) last = (await Connect(web, "guess " + i)).StatusCode;
        Assert.Equal(HttpStatusCode.TooManyRequests, last);
        // Opening the app is not password guessing, so an office on one address is not held up by it.
        for (var i = 0; i < 12; i++) { using var one = Browser(); Assert.Equal(HttpStatusCode.Redirect, (await Open(one, Token("s-" + i, $"p{i}@example.com"))).StatusCode); }
    }

    [Fact]
    public async Task Someone_removed_from_the_team_stays_out()
    {
        using var web = Browser();
        await Open(web, Token("s-gone", "gone@example.com"));
        var id = (string)(await Sql("select m.id from member m join \"user\" u on u.id = m.user_id where u.email = 'gone@example.com'"))!;
        Assert.Equal(HttpStatusCode.OK, (await app.Web.PostAsJsonAsync("/api/auth/organization/remove-member", new { memberIdOrEmail = id })).StatusCode);
        using var again = Browser();
        await Open(again, Token("s-gone", "gone@example.com"));
        Assert.Contains("NO_TEAM", await (await again.PostAsJsonAsync("/api/rpc/organization/getOrganizationContext", new { })).Content.ReadAsStringAsync());
    }

    [Fact]
    public async Task Google_does_not_join_an_account_whose_address_only_chithii_named()
    {
        using var web = Browser();
        await Open(web, Token("s-made", "made@example.com"));
        using var google = Browser();
        var start = await google.PostAsJsonAsync("/api/auth/sign-in/social", new { provider = "google", callbackURL = "/" });
        var url = (string)System.Text.Json.Nodes.JsonNode.Parse(await start.Content.ReadAsStringAsync())!["url"]!;
        app.Google.Claims = new { iss = "https://accounts.google.com", aud = "client", sub = "g-made", email = "made@example.com", email_verified = true, exp = DateTimeOffset.UtcNow.AddHours(1).ToUnixTimeSeconds() };
        var back = await google.GetAsync($"/api/auth/callback/google?code=good&state={QueryHelpers.ParseQuery(new Uri(url).Query)["state"]}");
        Assert.Contains("account_not_linked", back.Headers.Location!.ToString());
    }

    [Fact]
    public async Task Only_the_connected_chithii_may_show_the_app_in_its_page()
    {
        async Task<string> Frame() => (await app.Web.GetAsync("/api/health")).Headers.GetValues("Content-Security-Policy").Single().Split("frame-ancestors ")[1];
        Assert.Equal("'self' https://app.chithii.com", await Frame());
        var saved = await app.Call("integrations/save", new { id = "chithii", values = new Dictionary<string, string> { ["Chithii:Address"] = "https://work.example.com/" } });
        Assert.True((bool)saved["ok"]!, saved.ToJsonString());
        Assert.Equal("'self' https://work.example.com", await Frame());
        Assert.False((bool)(await app.Call("integrations/save", new { id = "chithii", values = new Dictionary<string, string> { ["Chithii:Address"] = "https://a.example; script-src *" } }))["ok"]!);
        app.Get<IConfiguration>()["Chithii:Address"] = "https://a.example *";
        Assert.Equal("'self'", await Frame());
        await app.Call("integrations/remove", new { id = "chithii" });
        Assert.Equal("'self'", await Frame());
    }
}
