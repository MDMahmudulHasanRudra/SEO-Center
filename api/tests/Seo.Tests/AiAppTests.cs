using System.Net;
using System.Net.Http.Headers;
using System.Net.Http.Json;
using System.Security.Cryptography;
using System.Text;
using System.Text.Json.Nodes;
using Microsoft.AspNetCore.Mvc.Testing;
using Microsoft.AspNetCore.WebUtilities;
using Microsoft.EntityFrameworkCore;
using Seo.Api.Core;
using Seo.Api.Data;

namespace Seo.Tests;

/// <summary>An AI app such as Claude connecting to /mcp, the way the app itself does it.</summary>
public class AiAppTests(App app) : IClassFixture<App>
{
    const string Redirect = "https://claude.ai/api/mcp/auth_callback", Verifier = "a-verifier-that-is-long-enough-to-be-allowed-here";
    static string Challenge => WebEncoders.Base64UrlEncode(SHA256.HashData(Encoding.ASCII.GetBytes(Verifier)));

    // No cookie: the AI app is not the person's browser.
    readonly HttpClient outside = app.CreateClient(new WebApplicationFactoryClientOptions { HandleCookies = false, AllowAutoRedirect = false });

    async Task<(HttpStatusCode Status, JsonNode Body)> Token(params (string Key, string Value)[] form)
    {
        var response = await outside.PostAsync("/api/auth/oauth2/token", new FormUrlEncodedContent(form.ToDictionary(f => f.Key, f => f.Value)));
        return (response.StatusCode, (await response.Content.ReadFromJsonAsync<JsonNode>())!);
    }

    async Task<(HttpStatusCode Status, string Body)> Tools(string access)
    {
        var request = new HttpRequestMessage(HttpMethod.Post, "/mcp") { Content = JsonContent.Create(new { jsonrpc = "2.0", id = 1, method = "tools/list" }) };
        request.Headers.Authorization = new AuthenticationHeaderValue("Bearer", access);
        request.Headers.Accept.ParseAdd("application/json, text/event-stream");
        var response = await outside.SendAsync(request);
        return (response.StatusCode, await response.Content.ReadAsStringAsync());
    }

    async Task<string> Register() => (string)(await (await outside.PostAsJsonAsync("/api/auth/oauth2/register", new { client_name = "Claude", redirect_uris = new[] { Redirect } })).Content.ReadFromJsonAsync<JsonNode>())!["client_id"]!;

    static string Query(string client, string redirect = Redirect) => $"?response_type=code&client_id={client}&redirect_uri={Uri.EscapeDataString(redirect)}&code_challenge={Challenge}&code_challenge_method=S256&state=s1&scope=mcp";

    [Fact]
    public async Task A_person_lets_an_ai_app_in_and_takes_it_back()
    {
        var client = await Register();
        var opened = await outside.GetAsync("/api/auth/oauth2/authorize" + Query(client));
        Assert.StartsWith("/oauth-consent?", opened.Headers.Location!.ToString());

        var asked = await app.Call("mcp-connections/getMcpConsentRequest", new { query = Query(client) });
        Assert.Equal(("Claude", Redirect, true), ((string)asked["clientName"]!, (string)asked["redirectUri"]!, (bool)asked["hasMcpScope"]!));
        Assert.Equal(HttpStatusCode.BadRequest, (await app.Try("mcp-connections/getMcpConsentRequest", new { query = Query(client, "https://evil.example/cb") })).Status);

        // Only the signed-in person can say yes.
        Assert.Equal(HttpStatusCode.Unauthorized, (await outside.PostAsJsonAsync("/api/oauth/consent", new { accept = true, query = Query(client) })).StatusCode);
        async Task<Dictionary<string, Microsoft.Extensions.Primitives.StringValues>> Decide(bool accept)
        {
            var answer = await (await app.Web.PostAsJsonAsync("/api/oauth/consent", new { accept, query = Query(client) })).Content.ReadFromJsonAsync<JsonNode>();
            var back = (string)answer!["redirectTo"]!;
            Assert.StartsWith(Redirect + "?", back);
            return QueryHelpers.ParseQuery(new Uri(back).Query);
        }
        Assert.Equal("access_denied", (await Decide(false))["error"]);
        var said = await Decide(true);
        Assert.Equal("s1", said["state"]);
        var code = said["code"].ToString();

        var (status, tokens) = await Token(("grant_type", "authorization_code"), ("client_id", client), ("code", code), ("redirect_uri", Redirect), ("code_verifier", Verifier));
        Assert.Equal(HttpStatusCode.OK, status);
        var (access, refresh) = ((string)tokens["access_token"]!, (string)tokens["refresh_token"]!);
        // A code works once.
        Assert.Equal("invalid_grant", (string)(await Token(("grant_type", "authorization_code"), ("client_id", client), ("code", code), ("code_verifier", Verifier))).Body["error"]!);

        var tools = await Tools(access);
        Assert.Equal(HttpStatusCode.OK, tools.Status);
        Assert.Contains("inputSchema", tools.Body);
        var renewed = await Token(("grant_type", "refresh_token"), ("client_id", client), ("refresh_token", refresh));
        Assert.Equal(HttpStatusCode.OK, (await Tools((string)renewed.Body["access_token"]!)).Status);

        var connected = Assert.Single((await app.Call("mcp-connections/listMcpConnections")).AsArray())!;
        Assert.Equal(("Claude", "claude"), ((string)connected["clientName"]!, (string)connected["webChat"]!));
        Assert.Equal(HttpStatusCode.NotFound, (await app.Try("mcp-connections/revokeMcpConnection", new { kind = "oauth", grantId = "someone-elses" })).Status);
        Assert.True((bool)(await app.Call("mcp-connections/revokeMcpConnection", new { kind = "oauth", grantId = (string)connected["id"]! }))["revoked"]!);
        Assert.Equal(HttpStatusCode.Unauthorized, (await Tools(access)).Status);
        Assert.Equal("invalid_grant", (string)(await Token(("grant_type", "refresh_token"), ("client_id", client), ("refresh_token", refresh))).Body["error"]!);
        Assert.Empty((await app.Call("mcp-connections/listMcpConnections")).AsArray());
    }

    [Fact]
    public async Task A_code_needs_the_verifier_of_the_app_that_asked()
    {
        var client = await Register();
        var answer = await (await app.Web.PostAsJsonAsync("/api/oauth/consent", new { accept = true, query = Query(client) })).Content.ReadFromJsonAsync<JsonNode>();
        var code = QueryHelpers.ParseQuery(new Uri((string)answer!["redirectTo"]!).Query)["code"].ToString();
        Assert.Equal("invalid_grant", (string)(await Token(("grant_type", "authorization_code"), ("client_id", client), ("code", code), ("code_verifier", "another-verifier"))).Body["error"]!);
        foreach (var bad in new[] { "javascript:alert(1)", "http://example.com/cb" })
            Assert.Equal(HttpStatusCode.BadRequest, (await outside.PostAsJsonAsync("/api/auth/oauth2/register", new { redirect_uris = new[] { bad } })).StatusCode);
    }

    [Fact]
    public async Task Notices_are_marked_read_one_by_one_or_up_to_a_point()
    {
        var db = app.Get<SeoDb>();
        var now = DateTime.UtcNow;
        for (var i = 1; i <= 3; i++)
        {
            var (id, at) = ("n" + i, Clock.Iso(now.AddMinutes(i - 10)));
            await db.Database.ExecuteSqlAsync($"insert into notifications (id, project_id, kind, created_at, end_date, clicks, previous_clicks) values ({id}, {app.ProjectId}, 'clicks', {at}, '2026-01-31', 50, 100)");
        }
        async Task<string> Unread() => string.Join(",", (await app.Call("notifications/getNotifications"))["items"]!.AsArray().Where(n => !(bool)n!["read"]!).Select(n => (string)n!["id"]!));
        Assert.Equal("n3,n2,n1", await Unread());
        await app.Call("notifications/markNotificationsRead", new { id = "n2" });
        Assert.Equal("n3,n1", await Unread());
        await app.Call("notifications/markNotificationsRead", new { through = new { id = "n1", createdAt = Clock.Iso(now.AddMinutes(-9)) } });
        Assert.Equal("n3", await Unread());
        Assert.True((bool)(await app.Call("notifications/getNotificationStatus"))["unread"]!);
        await app.Call("notifications/markNotificationsRead", new { id = "n3" });
        Assert.False((bool)(await app.Call("notifications/getNotificationStatus"))["unread"]!);
        Assert.Equal(HttpStatusCode.BadRequest, (await app.Try("notifications/markNotificationsRead")).Status);
    }
}
