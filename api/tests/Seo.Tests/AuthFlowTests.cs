using System.Net;
using System.Net.Http.Json;
using System.Text.Json.Nodes;
using System.Text.RegularExpressions;
using Microsoft.AspNetCore.WebUtilities;
using Microsoft.Extensions.Configuration;
using Npgsql;

namespace Seo.Tests;

/// <summary>One app per test: the sign-in rate limit is shared by everyone on one address.</summary>
public class AuthFlowTests : IAsyncLifetime
{
    const string Owner = "owner@example.com", Password = "correct horse battery";
    readonly App app = new();

    public Task InitializeAsync() => app.InitializeAsync();
    Task IAsyncLifetime.DisposeAsync() => ((IAsyncLifetime)app).DisposeAsync();

    static async Task<(HttpStatusCode Status, string Body)> Post(HttpClient web, string path, object body)
    {
        var response = await web.PostAsJsonAsync("/api/auth/" + path, body);
        return (response.StatusCode, await response.Content.ReadAsStringAsync());
    }

    static async Task<bool> SignedIn(HttpClient web) => await web.GetStringAsync("/api/auth/get-session") != "null";

    async Task<object?> Sql(string sql)
    {
        await using var db = NpgsqlDataSource.Create(app.Get<IConfiguration>()["ConnectionStrings:Db"]!);
        await using var command = db.CreateCommand(sql);
        return await command.ExecuteScalarAsync();
    }

    /// <summary>The newest reset link's token, once the mail job has run.</summary>
    async Task<string> ResetToken(int messages = 1) => Regex.Match(await Mail(messages), "http://localhost/reset-password\\?token=([0-9a-f]{64})").Groups[1].Value;

    /// <summary>The text of the n-th mail, waiting for the job that sends it.</summary>
    async Task<string> Mail(int number)
    {
        for (var i = 0; i < 200 && app.Mail.Messages.Count < number; i++) await Task.Delay(100);
        var mail = app.Mail.Messages[number - 1];
        var encoded = Regex.Match(mail, @"(?:\r?\n){2}([A-Za-z0-9+/=\r\n]+)$").Groups[1].Value;
        return mail.Contains("base64") ? System.Text.Encoding.UTF8.GetString(Convert.FromBase64String(encoded)) : mail.Replace("=\r\n", "").Replace("=\n", "").Replace("=3D", "=");
    }

    [Fact]
    public async Task An_invitation_is_emailed_and_falls_back_to_a_link()
    {
        await Sql("update organization set name = 'Shoes <b>& Co'");
        var sent = await app.Call("organization/sendTeamInvitation", new { email = "new@example.com" });
        Assert.True((bool)sent["emailSent"]!);
        var mail = await Mail(1);
        Assert.Contains($"href=\"{sent["inviteUrl"]}\"", mail);
        Assert.StartsWith("http://localhost/accept-invitation/", (string)sent["inviteUrl"]!);
        Assert.Contains("Shoes &lt;b&gt;&amp; Co", mail);

        app.Get<IConfiguration>()["Smtp:Port"] = "1";
        Assert.False((bool)(await app.Call("organization/sendTeamInvitation", new { email = "new@example.com" }))["emailSent"]!);
        app.Get<IConfiguration>()["Smtp:Host"] = "";
        var link = await app.Call("organization/sendTeamInvitation", new { email = "new@example.com" });
        Assert.False((bool)link["emailSent"]!);
        Assert.Equal((string)link["invitationId"]!, await Sql("select id from invitation where status = 'pending'"));

        await Sql("insert into invitation (id, organization_id, email, status, created_at, expires_at, inviter_id) select 'x' || n, i.organization_id, 'a@example.com', 'canceled', now(), now(), i.inviter_id from generate_series(1, 50) n, (select * from invitation limit 1) i");
        Assert.Equal((HttpStatusCode)429, (await app.Try("organization/sendTeamInvitation", new { email = "new@example.com" })).Status);
    }

    [Fact]
    public async Task A_reset_link_works_once_and_ends_every_session()
    {
        using var visitor = app.CreateClient();
        Assert.Equal(HttpStatusCode.OK, (await Post(visitor, "request-password-reset", new { email = Owner })).Status);
        var token = await ResetToken();
        Assert.Equal(64, token.Length);
        Assert.Equal(0L, await Sql($"select count(*) from verification where identifier like '%{token}%' or value like '%{token}%'"));

        var wrong = await Post(visitor, "reset-password", new { token = new string('0', 64), newPassword = "another long one" });
        Assert.Contains("INVALID_TOKEN", wrong.Body);
        // A refused password leaves the link usable.
        Assert.Contains("PASSWORD_TOO_SHORT", (await Post(visitor, "reset-password", new { token, newPassword = "short" })).Body);
        Assert.True(await SignedIn(app.Web));

        Assert.Equal(HttpStatusCode.OK, (await Post(visitor, "reset-password", new { token, newPassword = "another long one" })).Status);
        Assert.False(await SignedIn(app.Web));
        Assert.Contains("INVALID_TOKEN", (await Post(visitor, "reset-password", new { token, newPassword = "a third long one" })).Body);
        Assert.Equal(HttpStatusCode.Unauthorized, (await Post(visitor, "sign-in/email", new { email = Owner, password = Password })).Status);
        Assert.Equal(HttpStatusCode.OK, (await Post(visitor, "sign-in/email", new { email = Owner, password = "another long one" })).Status);
    }

    [Fact]
    public async Task Unknown_addresses_look_the_same_and_old_links_expire()
    {
        using var visitor = app.CreateClient();
        var unknown = await Post(visitor, "request-password-reset", new { email = "nobody@example.com" });
        var known = await Post(visitor, "request-password-reset", new { email = Owner });
        Assert.Equal(unknown, known);
        var token = await ResetToken();
        await Task.Delay(2000);
        Assert.Single(app.Mail.Messages);

        await Sql("update verification set expires_at = now() - interval '1 second' where identifier like 'reset:%'");
        Assert.Contains("INVALID_TOKEN", (await Post(visitor, "reset-password", new { token, newPassword = "another long one" })).Body);
        Assert.True(await SignedIn(app.Web));

        app.Get<IConfiguration>()["Smtp:Host"] = "";
        Assert.Contains("EMAIL_NOT_CONFIGURED", (await Post(visitor, "request-password-reset", new { email = Owner })).Body);
    }

    [Fact]
    public async Task Changing_the_password_needs_the_old_one_and_signs_other_devices_out()
    {
        using var other = app.CreateClient();
        await Post(other, "sign-in/email", new { email = Owner, password = Password });
        Assert.Equal(2, JsonNode.Parse(await app.Web.GetStringAsync("/api/auth/security"))!["sessions"]!.AsArray().Count);
        Assert.Contains("INVALID_PASSWORD", (await Post(app.Web, "change-password", new { currentPassword = "guess", newPassword = "another long one" })).Body);
        Assert.Equal(HttpStatusCode.OK, (await Post(app.Web, "change-password", new { currentPassword = Password, newPassword = "another long one" })).Status);
        Assert.False(await SignedIn(other));
        Assert.True(await SignedIn(app.Web));
    }

    /// <summary>The whole round trip to Google and back. Returns where the browser is sent.</summary>
    async Task<string> Google(HttpClient web, string email, string subject, bool verified = true)
    {
        var (_, body) = await Post(web, "sign-in/social", new { provider = "google", callbackURL = "http://localhost/home" });
        var query = QueryHelpers.ParseQuery(new Uri((string)JsonNode.Parse(body)!["url"]!).Query);
        Assert.Equal("S256", query["code_challenge_method"]);
        Assert.Equal("http://localhost/api/auth/callback/google", query["redirect_uri"]);
        app.Google.Claims = new { iss = "https://accounts.google.com", aud = "client", sub = subject, email, email_verified = verified, exp = DateTimeOffset.UtcNow.AddHours(1).ToUnixTimeSeconds() };
        var response = await web.GetAsync($"/api/auth/callback/google?code=good&state={query["state"]}");
        return response.Headers.Location!.ToString();
    }

    HttpClient Browser() => app.CreateClient(new() { AllowAutoRedirect = false });

    [Fact]
    public async Task Google_lets_in_only_verified_known_or_invited_people()
    {
        using var web = Browser();
        Assert.Contains("email_not_verified", await Google(web, Owner, "g-owner", verified: false));
        Assert.Contains("signup_closed", await Google(web, "stranger@example.com", "g-stranger"));
        // The owner's address was typed, never proved: the password must be used first.
        Assert.Contains("account_not_linked", await Google(web, Owner, "g-owner"));
        Assert.False(await SignedIn(web));

        await app.Call("organization/sendTeamInvitation", new { email = "new@example.com" });
        Assert.Equal("/home", await Google(web, "new@example.com", "g-new"));
        Assert.True(await SignedIn(web));
        Assert.Equal(2L, await Sql("select count(*) from \"user\""));

        // A state from another browser is refused.
        var (_, body) = await Post(web, "sign-in/social", new { provider = "google" });
        var state = QueryHelpers.ParseQuery(new Uri((string)JsonNode.Parse(body)!["url"]!).Query)["state"];
        using var thief = Browser();
        Assert.Contains("state_mismatch", (await thief.GetAsync($"/api/auth/callback/google?code=good&state={state}")).Headers.Location!.ToString());
    }

    [Fact]
    public async Task A_signed_in_person_can_connect_google_and_then_use_it()
    {
        Assert.Equal("/home", await Google(app.Web, Owner, "g-owner"));
        using var later = Browser();
        Assert.Equal("/home", await Google(later, Owner, "g-owner"));
        Assert.True(await SignedIn(later));
    }

    /// <summary>Otherwise they would get an organization of their own and go on using the server's paid keys.</summary>
    [Fact]
    public async Task Someone_removed_from_the_team_can_do_nothing_until_invited_again()
    {
        async Task<(HttpStatusCode Status, string Body)> Context(HttpClient web)
        {
            var response = await web.PostAsJsonAsync("/api/rpc/organization/getOrganizationContext", new { });
            return (response.StatusCode, await response.Content.ReadAsStringAsync());
        }
        async Task<string> Invite() => (string)(await app.Call("organization/sendTeamInvitation", new { email = "member@example.com" }))["invitationId"]!;

        var first = await Invite();
        using var member = Browser();
        await Post(member, "sign-up/email", new { email = "member@example.com", password = Password });
        await Post(member, "sign-in/email", new { email = "member@example.com", password = Password });
        // Signed up, but the invitation is not accepted yet.
        var waiting = await Context(member);
        Assert.Equal(HttpStatusCode.Forbidden, waiting.Status);
        Assert.Contains("NO_TEAM", waiting.Body);
        Assert.Equal(HttpStatusCode.OK, (await Post(member, "organization/accept-invitation", new { invitationId = first })).Status);
        Assert.Equal(HttpStatusCode.OK, (await Context(member)).Status);

        var id = (string)(await Sql("select m.id from member m join \"user\" u on u.id = m.user_id where u.email = 'member@example.com'"))!;
        var removed = await Post(app.Web, "organization/remove-member", new { memberIdOrEmail = id });
        Assert.True(removed.Status == HttpStatusCode.OK, removed.Body);
        Assert.Contains("NO_TEAM", (await Context(member)).Body);
        using var again = Browser();
        await Post(again, "sign-in/email", new { email = "member@example.com", password = Password });
        Assert.Contains("NO_TEAM", (await Context(again)).Body);
        Assert.Equal(1L, await Sql("select count(*) from organization"));

        var second = await Invite();
        Assert.Equal(HttpStatusCode.OK, (await Post(again, "organization/accept-invitation", new { invitationId = second })).Status);
        Assert.Equal(HttpStatusCode.OK, (await Context(again)).Status);
    }

    [Fact]
    public async Task The_last_owner_cannot_leave_and_a_member_takes_only_their_own_data()
    {
        var invitation = await app.Call("organization/sendTeamInvitation", new { email = "member@example.com" });
        var id = (string)(await Sql("select id from invitation where email = 'member@example.com'"))!;
        using var member = Browser();
        await Post(member, "sign-up/email", new { email = "member@example.com", password = Password });
        await Post(member, "sign-in/email", new { email = "member@example.com", password = Password });
        Assert.Equal(HttpStatusCode.OK, (await Post(member, "organization/accept-invitation", new { invitationId = id })).Status);

        async Task<JsonNode> Delete(HttpClient web, string email, string password)
        {
            var response = await web.PostAsJsonAsync("/api/rpc/account-deletion/requestAccountDeletion", new { confirmEmail = email, password });
            return JsonNode.Parse(await response.Content.ReadAsStringAsync())!;
        }

        var refused = await Delete(app.Web, Owner, Password);
        Assert.False((bool)refused["ok"]!);
        Assert.Contains("only owner", (string)refused["message"]!);
        Assert.False((bool)(await Delete(member, Owner, Password))["ok"]!);
        Assert.False((bool)(await Delete(member, "member@example.com", "wrong password"))["ok"]!);
        Assert.True((bool)(await Delete(member, "member@example.com", Password))["ok"]!);
        Assert.False(await SignedIn(member));
        Assert.Equal(0L, await Sql("select (select count(*) from \"user\" where email = 'member@example.com') + (select count(*) from invitation where email = 'member@example.com')"));
        Assert.Equal(1L, await Sql("select count(*) from projects"));

        await Sql("insert into stored_files (key, content, content_type) select 'site-audit/' || id || '/a/1.json', ''::bytea, 'application/json' from projects union all select 'site-audit/another/a/1.json', ''::bytea, 'application/json'");

        // Alone now, the owner may go, and the workspace nobody else uses goes too.
        var alone = await Delete(app.Web, Owner, Password);
        Assert.True((bool)alone["ok"]!, alone.ToJsonString());
        Assert.Equal(0L, await Sql("select (select count(*) from \"user\") + (select count(*) from organization) + (select count(*) from projects)"));
        Assert.Equal("site-audit/another/a/1.json", await Sql("select string_agg(key, ',') from stored_files where key like 'site-audit/%'"));
    }

    [Fact]
    public async Task Only_the_signed_in_owner_can_confirm_an_email()
    {
        using var web = Browser();
        await Post(web, "sign-in/email", new { email = Owner, password = Password });
        Assert.Equal(HttpStatusCode.OK, (await Post(web, "send-verification-email", new { })).Status);
        var mail = Assert.Single(app.Mail.Messages).Replace("=\r\n", "").Replace("=\n", "").Replace("=3D", "=");
        var token = Regex.Match(mail, "token=([0-9a-f]{64})").Groups[1].Value;
        if (token == "") token = Regex.Match(System.Text.Encoding.UTF8.GetString(Convert.FromBase64String(Regex.Match(mail, @"(?:\r?\n){2}([A-Za-z0-9+/=\r\n]+)$").Groups[1].Value)), "token=([0-9a-f]{64})").Groups[1].Value;
        var path = "/api/auth/verify-email?token=" + token;
        using var stranger = Browser();
        Assert.Contains("sign_in_first", (await stranger.GetAsync(path)).Headers.Location!.ToString());
        Assert.Equal("/settings", (await web.GetAsync(path)).Headers.Location!.ToString());
        Assert.Equal(true, await Sql("select email_verified from \"user\""));
        Assert.Contains("link_expired", (await web.GetAsync(path)).Headers.Location!.ToString());
    }

    [Fact]
    public async Task Without_a_password_a_fresh_google_sign_in_is_the_proof()
    {
        await app.Call("organization/sendTeamInvitation", new { email = "new@example.com" });
        using var web = Browser();
        await Google(web, "new@example.com", "g-new");
        await Sql("update session set created_at = now() - interval '1 hour'");
        Assert.Contains("FORBIDDEN", (await Post(web, "change-password", new { newPassword = "another long one" })).Body);
        await Google(web, "new@example.com", "g-new");
        Assert.Equal(HttpStatusCode.OK, (await Post(web, "change-password", new { newPassword = "another long one" })).Status);

        using var other = app.CreateClient();
        await Post(other, "sign-in/email", new { email = "new@example.com", password = "another long one" });
        Assert.Equal(HttpStatusCode.OK, (await Post(web, "revoke-other-sessions", new { })).Status);
        Assert.False(await SignedIn(other));
        Assert.True(await SignedIn(web));
    }
}
