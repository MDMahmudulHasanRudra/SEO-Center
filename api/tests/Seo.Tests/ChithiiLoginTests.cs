using System.Net;
using System.Net.Http.Json;
using System.Security.Cryptography;
using System.Text;
using System.Text.Json;
using System.Text.Json.Nodes;
using Microsoft.AspNetCore.WebUtilities;
using Microsoft.Extensions.Configuration;
using Npgsql;

namespace Seo.Tests;

/// <summary>Opening the app from Chithii. Requests are signed here exactly as Chithii's server signs them.</summary>
public class ChithiiLoginTests : IAsyncLifetime
{
    const string Secret = "a-shared-secret-of-at-least-32-characters", Owner = "owner@example.com", Password = "correct horse battery", Home = "cust-home";
    static long clock;
    readonly App app = new();

    public async Task InitializeAsync()
    {
        await app.InitializeAsync();
        var config = app.Get<IConfiguration>();
        config["Chithii:Secret"] = Secret;
        config["Chithii:Origins"] = "https://chithii.com, https://*.chithii.com";
        config["Chithii:HomeCustomerId"] = Home;
    }
    Task IAsyncLifetime.DisposeAsync() => ((IAsyncLifetime)app).DisposeAsync();

    static string Sign(string secret, long at, string body) => Convert.ToHexStringLower(HMACSHA256.HashData(Encoding.UTF8.GetBytes(secret), Encoding.UTF8.GetBytes($"{at}.{body}")));

    async Task<(int Status, JsonNode Body)> Send(string path, string body, long at, string signature)
    {
        using var server = app.CreateClient();
        using var request = new HttpRequestMessage(HttpMethod.Post, "/api/v1/integrations" + path) { Content = new StringContent(body, Encoding.UTF8, "application/json") };
        request.Headers.Add("X-GetAssist-Timestamp", at.ToString());
        request.Headers.TryAddWithoutValidation("X-GetAssist-Signature", signature);
        var response = await server.SendAsync(request);
        return ((int)response.StatusCode, JsonNode.Parse(await response.Content.ReadAsStringAsync())!);
    }

    Task<(int Status, JsonNode Body)> Ask(string path, object payload)
    {
        // Every request has its own second, as Chithii makes sure of: the same signature is refused the second time.
        var at = DateTimeOffset.UtcNow.ToUnixTimeSeconds() - 200 + Interlocked.Increment(ref clock) % 400;
        var body = JsonSerializer.Serialize(payload);
        return Send(path, body, at, Sign(Secret, at, body));
    }

    Task<(int Status, JsonNode Body)> Provision(string project, string customer = Home, string contract = "v1") =>
        Ask("/provision", new { hostPlatform = "Get Assist", hostCustomerId = customer, hostProjectId = project, projectName = "Shop " + project, contractVersion = contract });

    Task<(int Status, JsonNode Body)> Launch(string project, string person, string? email, string role = "OWNER", string path = "/", string customer = Home) =>
        Ask("/sso/launch", new { hostPlatform = "Get Assist", hostCustomerId = customer, hostProjectId = project, subject = person.PadRight(32, '0'), displayName = "Rahim", email, role, returnPath = path });

    HttpClient Browser() => app.CreateClient(new() { AllowAutoRedirect = false });

    async Task<HttpResponseMessage> Open(HttpClient web, string project, string person, string? email, string role = "OWNER", string path = "/", string customer = Home)
    {
        var (status, body) = await Launch(project, person, email, role, path, customer);
        Assert.True(status == 200, body.ToJsonString());
        return await web.GetAsync((string)body["launchPath"]!);
    }

    static async Task<string> Who(HttpClient web) => await web.GetStringAsync("/api/auth/get-session");
    static Task<HttpResponseMessage> Connect(HttpClient web, string password) => web.PostAsync("/chithii/connect", new FormUrlEncodedContent([new("password", password)]));
    static async Task<JsonNode> Team(HttpClient web) => JsonNode.Parse(await (await web.PostAsJsonAsync("/api/rpc/organization/getOrganizationContext", new { })).Content.ReadAsStringAsync())!;

    async Task<object?> Sql(string sql)
    {
        await using var db = NpgsqlDataSource.Create(app.Get<IConfiguration>()["ConnectionStrings:Db"]!);
        await using var command = db.CreateCommand(sql);
        return await command.ExecuteScalarAsync();
    }
    Task<object?> Role(string email) => Sql($"select string_agg(m.role, ',') from member m join \"user\" u on u.id = m.user_id where u.email = '{email}'");

    [Fact]
    public async Task The_home_customers_first_project_opens_the_first_team_and_every_other_project_its_own()
    {
        var first = (string)(await Sql("select id from organization"))!;
        // Being first is not enough: another customer never gets the team that runs the server.
        var (status, other) = await Provision("p-other", "cust-other");
        Assert.Equal((200, "Active", "v1"), (status, (string)other["status"]!, (string)other["apiContractVersion"]!));
        Assert.NotEqual(first, (string)other["workspaceId"]!);

        var home = (await Provision("p-home")).Body;
        Assert.Equal(first, (string)home["workspaceId"]!);
        var second = (await Provision("p-second")).Body;
        Assert.NotEqual(first, (string)second["workspaceId"]!);
        // Asking again changes nothing, also many times at once.
        var again = await Task.WhenAll(Enumerable.Range(0, 5).Select(_ => Provision("p-second")));
        Assert.All(again, a => Assert.Equal((string)second["workspaceId"]!, (string)a.Body["workspaceId"]!));
        Assert.Equal(3L, await Sql("select count(*) from organization"));

        Assert.Equal(409, (await Provision("p-home", "cust-other")).Status);
        Assert.Equal("UNSUPPORTED_CONTRACT", (string)(await Provision("p-new", contract: "v2")).Body["error"]!["code"]!);
        Assert.Equal(400, (await Provision("")).Status);
    }

    [Fact]
    public async Task Nobody_connects_before_the_server_has_an_administrator()
    {
        await Sql("delete from organization");
        Assert.Equal(409, (await Provision("p-home")).Status);
        Assert.Equal(0L, await Sql("select count(*) from organization"));
    }

    [Fact]
    public async Task Only_a_fresh_request_signed_with_the_shared_secret_is_heard_and_only_once()
    {
        var now = DateTimeOffset.UtcNow.ToUnixTimeSeconds();
        var body = JsonSerializer.Serialize(new { hostCustomerId = Home, hostProjectId = "p" });
        (long, string)[] bad = [(now, ""), (now, "zz"), (now, Sign(Secret + "x", now, body)), (now, Sign(Secret, now, body + " ")), (now + 1, Sign(Secret, now, body)), (now - 400, Sign(Secret, now - 400, body)), (now + 400, Sign(Secret, now + 400, body))];
        foreach (var (at, signature) in bad) Assert.Equal(401, (await Send("/provision", body, at, signature)).Status);
        var large = body[..^1] + ",\"x\":\"" + new string('x', 70_000) + "\"}";
        Assert.Equal(401, (await Send("/provision", large, now, Sign(Secret, now, large))).Status);
        Assert.Equal(401, (await Send("/provision", "[]", now, Sign(Secret, now, "[]"))).Status);
        Assert.Equal(0L, await Sql("select count(*) from chithii_connections"));

        var tries = await Task.WhenAll(Enumerable.Range(0, 6).Select(_ => Send("/provision", body, now, Sign(Secret, now, body))));
        Assert.Single(tries, t => t.Status == 200);

        foreach (var none in new[] { "", "too-short" })
        {
            app.Get<IConfiguration>()["Chithii:Secret"] = none;
            Assert.Equal(503, (await Send("/provision", body, now, Sign(none, now, body))).Status);
        }
    }

    [Fact]
    public async Task Whoever_runs_the_workspace_runs_its_team_and_a_member_sees_no_website_yet()
    {
        await Provision("p-home");
        using var web = Browser();
        var opened = await Open(web, "p-home", "boss", "Boss@Example.com", "OWNER", "/settings");
        Assert.Equal((HttpStatusCode.Redirect, "/settings"), (opened.StatusCode, opened.Headers.Location!.ToString()));
        Assert.Contains("boss@example.com", await Who(web));
        // The first team already has an owner; its administrator sees the websites that are there.
        Assert.Equal("admin", await Role("boss@example.com"));
        Assert.Contains("acme.test", await (await web.PostAsJsonAsync("/api/rpc/projects/getProjects", new { })).Content.ReadAsStringAsync());

        using var staff = Browser();
        await Open(staff, "p-home", "staff", "staff@example.com", "MEMBER");
        Assert.Equal("member", await Role("staff@example.com"));
        Assert.DoesNotContain("acme.test", await (await staff.PostAsJsonAsync("/api/rpc/projects/getProjects", new { })).Content.ReadAsStringAsync());

        // Again, with a changed address: the same person, no second account and no second session.
        await Open(staff, "p-home", "staff", "changed@example.com", "MEMBER");
        Assert.Equal(3L, await Sql("select count(*) from \"user\""));
        Assert.Equal(1L, await Sql("select count(*) from session s join \"user\" u on u.id = s.user_id where u.email = 'staff@example.com'"));
        // A new team gets its owner from Chithii, and that owner has no power over what the server shares, only over their own keys.
        await Provision("p-other", "cust-other");
        using var other = Browser();
        await Open(other, "p-other", "stranger", "stranger@example.com", customer: "cust-other");
        Assert.Equal("owner", await Role("stranger@example.com"));
        Assert.DoesNotContain("acme.test", await (await other.PostAsJsonAsync("/api/rpc/projects/getProjects", new { })).Content.ReadAsStringAsync());
        Assert.NotEqual(HttpStatusCode.OK, (await other.PostAsJsonAsync("/api/rpc/integrations/save", new { id = "email", values = new Dictionary<string, string>() })).StatusCode);
        Assert.True((bool)System.Text.Json.Nodes.JsonNode.Parse(await (await other.PostAsJsonAsync("/api/rpc/integrations/list", new { })).Content.ReadAsStringAsync())!["canManage"]!);
    }

    [Fact]
    public async Task Someone_without_an_email_gets_in_and_keeps_one_account()
    {
        await Provision("p-home");
        foreach (var email in new[] { null, "", "not an address", "later@example.com" })
        {
            using var web = Browser();
            Assert.Equal("/", (await Open(web, "p-home", "quiet", email)).Headers.Location!.ToString());
            Assert.Contains("@chithii.invalid", await Who(web));
        }
        using var second = Browser();
        await Open(second, "p-home", "other", null, "MEMBER");
        Assert.Equal(2L, await Sql("select count(*) from \"user\" where email like '%@chithii.invalid'"));
        Assert.Equal("admin,member", await Sql("select string_agg(m.role, ',' order by m.role) from member m join \"user\" u on u.id = m.user_id where u.email like '%@chithii.invalid'"));
        var mail = app.Get<Seo.Api.Core.Mailer>();
        await mail.Send("quiet@chithii.invalid", "x", "x");
        await mail.Send("real@example.com", "x", "x");
        for (var i = 0; i < 50 && app.Mail.Messages.Count == 0; i++) await Task.Delay(100);
        Assert.Contains("real@example.com", Assert.Single(app.Mail.Messages));
    }

    [Fact]
    public async Task A_sign_in_code_works_once()
    {
        await Provision("p-home");
        var code = (string)(await Launch("p-home", "one", "one@example.com")).Body["launchPath"]!;
        Assert.Matches("^/chithii/open\\?code=[A-Za-z0-9_-]{43}$", code);
        var tries = await Task.WhenAll(Enumerable.Range(0, 6).Select(async _ => { using var web = Browser(); return (await web.GetAsync(code)).StatusCode; }));
        Assert.Single(tries, HttpStatusCode.Redirect);

        var late = (string)(await Launch("p-home", "one", "one@example.com")).Body["launchPath"]!;
        await Sql("update verification set expires_at = now() - interval '1 second' where identifier like 'chithii-code:%'");
        using var closed = Browser();
        foreach (var bad in new[] { late, "/chithii/open", "/chithii/open?code=", "/chithii/open?code=x" }) Assert.Equal(HttpStatusCode.Unauthorized, (await closed.GetAsync(bad)).StatusCode);
        Assert.Equal("null", await Who(closed));
    }

    [Fact]
    public async Task Only_a_connected_project_that_is_turned_on_opens()
    {
        Assert.Equal(404, (await Launch("p-home", "one", "one@example.com")).Status);
        await Provision("p-home");
        Assert.Equal(404, (await Launch("p-home", "one", "one@example.com", customer: "cust-other")).Status);
        Assert.Equal(400, (await Ask("/sso/launch", new { hostCustomerId = Home, hostProjectId = "p-home", subject = "short", email = "one@example.com" })).Status);

        Assert.Equal("Disabled", (string)(await Ask("/connection/pause", new { hostCustomerId = Home, hostProjectId = "p-home" })).Body["status"]!);
        Assert.Equal("INTEGRATION_DISABLED", (string)(await Launch("p-home", "one", "one@example.com")).Body["error"]!["code"]!);
        Assert.Equal("Disabled", (string)(await Provision("p-home")).Body["status"]!);
        Assert.Equal("Active", (string)(await Ask("/connection/resume", new { hostCustomerId = Home, hostProjectId = "p-home" })).Body["status"]!);
        Assert.Equal(200, (await Launch("p-home", "one", "one@example.com")).Status);
    }

    [Theory]
    [InlineData("https://evil.example/x")]
    [InlineData("//evil.example")]
    [InlineData("/\\evil.example")]
    [InlineData("javascript:alert(1)")]
    public async Task It_never_sends_anyone_to_another_website(string path)
    {
        await Provision("p-home");
        using var web = Browser();
        Assert.Equal("/", (await Open(web, "p-home", "path", "p@example.com", path: path)).Headers.Location!.ToString());
    }

    [Fact]
    public async Task An_existing_account_opens_only_after_its_own_password()
    {
        await Provision("p-home");
        using var web = Browser();
        Assert.Equal("link", (string)(await Launch("p-home", "rudra", Owner)).Body["mode"]!);
        Assert.Equal("/chithii/connect", (await Open(web, "p-home", "rudra", Owner, path: "/home")).Headers.Location!.ToString());
        Assert.Equal("null", await Who(web));
        Assert.Equal(0L, await Sql("select count(*) from account where provider_id = 'chithii'"));

        Assert.Contains(Owner, await (await web.GetAsync("/chithii/connect")).Content.ReadAsStringAsync());
        // Another browser has nothing to connect.
        using var other = Browser();
        Assert.Equal(HttpStatusCode.Unauthorized, (await Connect(other, Password)).StatusCode);
        Assert.Equal(HttpStatusCode.Unauthorized, (await Connect(web, "a guess")).StatusCode);
        Assert.Equal("null", await Who(web));

        var connected = await Connect(web, Password);
        Assert.Equal((HttpStatusCode.Redirect, "/home"), (connected.StatusCode, connected.Headers.Location!.ToString()));
        Assert.Contains(Owner, await Who(web));
        Assert.Equal("owner", await Role(Owner));
        Assert.Equal(HttpStatusCode.Unauthorized, (await Connect(web, Password)).StatusCode);

        using var later = Browser();
        Assert.Equal("/", (await Open(later, "p-home", "rudra", Owner)).Headers.Location!.ToString());
        Assert.Contains(Owner, await Who(later));
        // Somebody else opening it in the same browser takes over the session, not the account.
        await Open(later, "p-home", "else", "else@example.com");
        Assert.Contains("else@example.com", await Who(later));
        Assert.Equal(2L, await Sql("select count(*) from \"user\""));
    }

    [Fact]
    public async Task One_person_moves_between_their_companys_projects_but_another_company_cannot_name_them()
    {
        await Provision("p-a", "cust-a");
        await Provision("p-b", "cust-a");
        await Provision("p-x", "cust-x");
        using var web = Browser();
        await Open(web, "p-a", "personA", "person@example.com", customer: "cust-a");
        var a = (string)(await Team(web))["organizationId"]!;
        // The same company's second project: the same account, in the other team.
        await Open(web, "p-b", "personB", "person@example.com", customer: "cust-a");
        var b = await Team(web);
        Assert.NotEqual(a, (string)b["organizationId"]!);
        Assert.Equal(2, b["organizations"]!.AsArray().Count);
        await Open(web, "p-a", "personA", "person@example.com", customer: "cust-a");
        Assert.Equal(a, (string)(await Team(web))["organizationId"]!);

        var refused = await Launch("p-x", "personX", "person@example.com", customer: "cust-x");
        Assert.Equal((403, "FORBIDDEN"), (refused.Status, (string)refused.Body["error"]!["code"]!));
        Assert.Equal(2L, await Sql("select count(*) from account where provider_id = 'chithii'"));
    }

    [Fact]
    public async Task Guessing_the_password_is_limited()
    {
        await Provision("p-home");
        using var web = Browser();
        await Open(web, "p-home", "rudra", Owner);
        var last = HttpStatusCode.OK;
        for (var i = 0; i < 12; i++) last = (await Connect(web, "guess " + i)).StatusCode;
        Assert.Equal(HttpStatusCode.TooManyRequests, last);
        // Opening the app is not password guessing, so an office on one address is not held up by it.
        for (var i = 0; i < 12; i++) { using var one = Browser(); Assert.Equal(HttpStatusCode.Redirect, (await Open(one, "p-home", "s" + i, $"p{i}@example.com")).StatusCode); }
    }

    [Fact]
    public async Task Someone_removed_from_the_team_stays_out()
    {
        await Provision("p-home");
        using var web = Browser();
        await Open(web, "p-home", "gone", "gone@example.com", "MEMBER");
        var id = (string)(await Sql("select m.id from member m join \"user\" u on u.id = m.user_id where u.email = 'gone@example.com'"))!;
        Assert.Equal(HttpStatusCode.OK, (await app.Web.PostAsJsonAsync("/api/auth/organization/remove-member", new { memberIdOrEmail = id })).StatusCode);
        Assert.Contains("removed", (string)(await Launch("p-home", "gone", "gone@example.com")).Body["error"]!["message"]!);
        // Nor through another project of the same company.
        await Provision("p-second");
        Assert.Equal(403, (await Launch("p-second", "gone2", "gone@example.com")).Status);
    }

    [Fact]
    public async Task Google_does_not_join_an_account_whose_address_only_chithii_named()
    {
        await Provision("p-home");
        using var web = Browser();
        await Open(web, "p-home", "made", "made@example.com");
        using var google = Browser();
        var start = await google.PostAsJsonAsync("/api/auth/sign-in/social", new { provider = "google", callbackURL = "/" });
        var url = (string)JsonNode.Parse(await start.Content.ReadAsStringAsync())!["url"]!;
        app.Google.Claims = new { iss = "https://accounts.google.com", aud = "client", sub = "g-made", email = "made@example.com", email_verified = true, exp = DateTimeOffset.UtcNow.AddHours(1).ToUnixTimeSeconds() };
        var back = await google.GetAsync($"/api/auth/callback/google?code=good&state={QueryHelpers.ParseQuery(new Uri(url).Query)["state"]}");
        Assert.Contains("account_not_linked", back.Headers.Location!.ToString());
    }

    [Fact]
    public async Task Only_chithiis_own_addresses_may_show_the_app_in_a_page()
    {
        async Task<string> Frame() => (await app.Web.GetAsync("/api/health")).Headers.GetValues("Content-Security-Policy").Single().Split("frame-ancestors ")[1];
        var config = app.Get<IConfiguration>();
        Assert.Equal("'self' https://chithii.com https://*.chithii.com", await Frame());
        config["Chithii:Origins"] = "https://a.example; script-src *, http://b.example, *, https://good.example";
        Assert.Equal("'self' https://good.example", await Frame());
        config["Chithii:Secret"] = "";
        Assert.Equal("'self'", await Frame());
    }
}
