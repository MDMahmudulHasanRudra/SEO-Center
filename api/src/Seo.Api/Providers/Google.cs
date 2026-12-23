using System.Net.Http.Json;
using System.Security.Cryptography;
using System.Text.Json.Nodes;
using Microsoft.AspNetCore.WebUtilities;
using Microsoft.EntityFrameworkCore;
using Seo.Api.Core;
using Seo.Api.Data;
using Seo.Api.Data.Entities;

namespace Seo.Api.Providers;

/// <summary>One Google product people connect. Each has its own sign-in grant.</summary>
public record GoogleProduct(string Key, string ProviderId, string Name, string DataScope)
{
    public static readonly GoogleProduct SearchConsole = new("gsc", "google-search-console", "Search Console", "https://www.googleapis.com/auth/webmasters.readonly");
    public static readonly GoogleProduct Analytics = new("ga4", "google-analytics", "Google Analytics", "https://www.googleapis.com/auth/analytics.readonly");
    public static GoogleProduct Of(string key) => key == "gsc" ? SearchConsole : Analytics;
    public string Scopes => $"openid email profile {DataScope}";
    public string CallbackPath => $"/api/{Key}/oauth/callback";
}

/// <summary>The saved Google sign-in was revoked or expired; the person has to connect again.</summary>
public class GoogleTokenException(string message) : Exception(message);

/// <summary>Connects Google accounts and keeps their access tokens fresh.</summary>
public class GoogleAuth(SeoDb db, Secrets secrets, IHttpClientFactory http, IConfiguration config, ILogger<GoogleAuth> log)
{
    const string StatePrefix = "google-link:";
    string? ClientId => config["Google:ClientId"]?.Trim();
    string? ClientSecret => config["Google:ClientSecret"]?.Trim();
    public bool Configured => !string.IsNullOrEmpty(ClientId) && !string.IsNullOrEmpty(ClientSecret);

    static string Origin(HttpContext http, IConfiguration config) => config["PublicUrl"]?.TrimEnd('/') is { Length: > 0 } set ? set : $"{http.Request.Scheme}://{http.Request.Host}";

    /// <summary>The Google page where someone approves access. Afterwards they return to the page they came from.</summary>
    public async Task<string> StartUrl(GoogleProduct product, Ctx ctx, HttpContext context, string callbackUrl)
    {
        if (!Configured) throw new AppError("AUTH_CONFIG_MISSING", $"{product.Name} is not connected yet. Add Google sign-in in Integrations.");
        var origin = Origin(context, config);
        var state = WebEncoders.Base64UrlEncode(RandomNumberGenerator.GetBytes(32));
        var verifier = WebEncoders.Base64UrlEncode(RandomNumberGenerator.GetBytes(32));
        var now = Clock.Now();
        await db.Verifications.Where(v => v.Identifier.StartsWith(StatePrefix) && v.ExpiresAt < now).ExecuteDeleteAsync();
        db.Verifications.Add(new() { Id = Guid.NewGuid().ToString(), Identifier = $"{StatePrefix}{product.Key}:{state}", Value = Json.Write(new State(ctx.UserId, SafePath(callbackUrl, origin), secrets.Seal(verifier))), ExpiresAt = now.AddMinutes(10), CreatedAt = now, UpdatedAt = now });
        await db.SaveChangesAsync();
        return QueryHelpers.AddQueryString("https://accounts.google.com/o/oauth2/v2/auth", new Dictionary<string, string?>
        {
            ["client_id"] = ClientId, ["redirect_uri"] = origin + product.CallbackPath, ["response_type"] = "code", ["scope"] = product.Scopes, ["access_type"] = "offline", ["prompt"] = "select_account consent",
            ["state"] = state, ["code_challenge"] = WebEncoders.Base64UrlEncode(SHA256.HashData(System.Text.Encoding.ASCII.GetBytes(verifier))), ["code_challenge_method"] = "S256",
        });
    }

    record State(string UserId, string Path, string Verifier);

    // Only ever return to a page of this app.
    static string SafePath(string url, string origin) =>
        Uri.TryCreate(new Uri(origin), url, out var uri) && uri.GetLeftPart(UriPartial.Authority) == new Uri(origin).GetLeftPart(UriPartial.Authority) && !uri.PathAndQuery.StartsWith("//") ? uri.PathAndQuery + uri.Fragment : "/";

    /// <summary>Handles Google sending someone back. Returns where to go next.</summary>
    public async Task<string> Finish(GoogleProduct product, string? userId, HttpContext context)
    {
        var query = context.Request.Query;
        var id = $"{StatePrefix}{product.Key}:{query["state"]}";
        var now = Clock.Now();
        var row = await db.Verifications.AsNoTracking().FirstOrDefaultAsync(v => v.Identifier == id && v.ExpiresAt > now);
        // Whoever deletes the row owns it, so a state works once.
        if (row is null || await db.Verifications.Where(v => v.Id == row.Id).ExecuteDeleteAsync() == 0 || Json.Read<State>(row.Value) is not { } state || state.UserId != userId) return "/auth-error?error=state_mismatch";
        string Fail(string code)
        {
            var (path, fragment) = state.Path.Split('#', 2) is [var p, var f] ? (p, "#" + f) : (state.Path, "");
            return QueryHelpers.AddQueryString(path, new Dictionary<string, string?> { ["google_link_error"] = product.Key, ["error"] = code }) + fragment;
        }
        if (query["error"].ToString() is { Length: > 0 } refused) return Fail(refused);
        if (query["code"].ToString() is not { Length: > 0 } code) return Fail("missing_code");
        var tokens = await Tokens(new() { ["code"] = code, ["redirect_uri"] = Origin(context, config) + product.CallbackPath, ["grant_type"] = "authorization_code", ["code_verifier"] = secrets.Open(state.Verifier) ?? "" });
        if (tokens?["access_token"].Text() is not { } access) return Fail("oauth_code_verification_failed");
        if (tokens["scope"].Text() is { } granted && !granted.Split(' ').Contains(product.DataScope)) return Fail("scope_not_granted");
        if (Subject(tokens["id_token"].Text()) is not { } account) return Fail("oauth_code_verification_failed");

        var grant = await db.Accounts.FirstOrDefaultAsync(a => a.UserId == userId && a.ProviderId == product.ProviderId && a.AccountId == account);
        if (grant is null) db.Add(grant = new() { Id = Guid.NewGuid().ToString(), UserId = userId!, ProviderId = product.ProviderId, AccountId = account, CreatedAt = now });
        Keep(grant, access, tokens);
        grant.Scope = tokens["scope"].Text()?.Replace(' ', ',') ?? product.Scopes.Replace(' ', ',');
        await db.SaveChangesAsync();
        return state.Path;
    }

    // The token came straight from Google over TLS, so its signature adds nothing; who it is for still matters.
    string? Subject(string? idToken)
    {
        if (idToken?.Split('.') is not [_, var payload, _]) return null;
        try
        {
            var claims = JsonNode.Parse(WebEncoders.Base64UrlDecode(payload));
            return claims?["iss"].Text() is "https://accounts.google.com" or "accounts.google.com" && claims["aud"].Text() == ClientId && claims["exp"].Number() > DateTimeOffset.UtcNow.ToUnixTimeSeconds() ? claims["sub"].Text() : null;
        }
        catch (Exception e) when (e is FormatException or System.Text.Json.JsonException) { return null; }
    }

    void Keep(Account grant, string access, JsonNode tokens)
    {
        grant.AccessToken = secrets.Seal(access);
        grant.AccessTokenExpiresAt = Clock.Now().AddSeconds(tokens["expires_in"].Int() ?? 3600);
        if (tokens["refresh_token"].Text() is { } refresh) grant.RefreshToken = secrets.Seal(refresh);
        grant.UpdatedAt = Clock.Now();
    }

    async Task<JsonNode?> Tokens(Dictionary<string, string> form)
    {
        form["client_id"] = ClientId ?? "";
        form["client_secret"] = ClientSecret ?? "";
        using var response = await http.CreateClient("google").PostAsync("https://oauth2.googleapis.com/token", new FormUrlEncodedContent(form));
        if (response.IsSuccessStatusCode) return await response.Content.ReadFromJsonAsync<JsonNode>();
        log.LogWarning("Google refused a token request: {Status} {Body}", (int)response.StatusCode, await response.Content.ReadAsStringAsync());
        // A server fault at Google is no reason to tell someone their connection is gone.
        return (int)response.StatusCode >= 500 ? throw new AppError("UPSTREAM_UNAVAILABLE", "Google is temporarily unavailable.") : null;
    }

    public Task<List<string>> AccountIds(GoogleProduct product, string userId) => db.Accounts.Where(a => a.UserId == userId && a.ProviderId == product.ProviderId).OrderBy(a => a.CreatedAt).Select(a => a.AccountId).ToListAsync();

    /// <summary>A working access token for a connected account.</summary>
    public async Task<string> AccessToken(GoogleProduct product, string userId, string? accountId)
    {
        var grant = await db.Accounts.Where(a => a.UserId == userId && a.ProviderId == product.ProviderId && (accountId == null || a.AccountId == accountId)).OrderBy(a => a.CreatedAt).FirstOrDefaultAsync() ?? throw new GoogleTokenException($"No {product.Name} sign-in is saved.");
        if (grant.AccessTokenExpiresAt > Clock.Now().AddSeconds(30) && secrets.Open(grant.AccessToken) is { } fresh) return fresh;
        if (secrets.Open(grant.RefreshToken) is not { } refresh) throw new GoogleTokenException($"The {product.Name} sign-in has expired.");
        if (!Configured) throw new AppError("AUTH_CONFIG_MISSING", "Google sign-in is not connected yet. Add it in Integrations.");
        var tokens = await Tokens(new() { ["refresh_token"] = refresh, ["grant_type"] = "refresh_token" });
        if (tokens?["access_token"].Text() is not { } access) throw new GoogleTokenException($"Google refused to renew the {product.Name} sign-in.");
        Keep(grant, access, tokens);
        await db.SaveChangesAsync();
        return access;
    }

    /// <summary>Tells Google to forget a token once nothing here uses that account any more.</summary>
    public async Task RevokeIfLast(string accountId, string? token)
    {
        if (token is null || await db.Accounts.AnyAsync(a => a.AccountId == accountId && (a.ProviderId == GoogleProduct.SearchConsole.ProviderId || a.ProviderId == GoogleProduct.Analytics.ProviderId))) return;
        try { using var response = await http.CreateClient("google").PostAsync("https://oauth2.googleapis.com/revoke", new FormUrlEncodedContent(new Dictionary<string, string> { ["token"] = token })); }
        catch (Exception e) when (e is HttpRequestException or TaskCanceledException) { log.LogWarning(e, "Could not revoke a Google token"); }
    }

    /// <summary>Daily: drops sign-ins that no project has used for a day.</summary>
    public async Task DeleteUnused()
    {
        var yesterday = Clock.Now().AddDays(-1);
        var unused = await db.Accounts.AsNoTracking().Where(a => a.UpdatedAt < yesterday && (
            a.ProviderId == GoogleProduct.SearchConsole.ProviderId && !db.GscConnections.Any(c => c.ConnectedByUserId == a.UserId && (c.GscAccountId == a.AccountId || c.GscAccountId == null)) ||
            a.ProviderId == GoogleProduct.Analytics.ProviderId && !db.Ga4Connections.Any(c => c.ConnectedByUserId == a.UserId && c.Ga4AccountId == a.AccountId))).Take(1000).ToListAsync();
        foreach (var grant in unused)
        {
            if (await db.Accounts.Where(a => a.Id == grant.Id && a.UpdatedAt == grant.UpdatedAt).ExecuteDeleteAsync() > 0) await RevokeIfLast(grant.AccountId, secrets.Open(grant.RefreshToken) ?? secrets.Open(grant.AccessToken));
        }
    }

    /// <summary>The address of a connected account, or null when Google won't say.</summary>
    public async Task<string?> Email(string token)
    {
        try
        {
            using var response = await Send(token, "https://openidconnect.googleapis.com/v1/userinfo");
            return response.IsSuccessStatusCode ? (await response.Content.ReadFromJsonAsync<JsonNode>())?["email"].Text() : null;
        }
        catch (Exception e) when (e is HttpRequestException or TaskCanceledException) { return null; }
    }

    public async Task<HttpResponseMessage> Send(string token, string url, object? body = null)
    {
        using var request = new HttpRequestMessage(body is null ? HttpMethod.Get : HttpMethod.Post, url) { Headers = { Authorization = new("Bearer", token) } };
        if (body is not null) request.Content = new StringContent(System.Text.Json.JsonSerializer.Serialize(body, Wire), System.Text.Encoding.UTF8, "application/json");
        return await http.CreateClient("google").SendAsync(request);
    }

    static readonly System.Text.Json.JsonSerializerOptions Wire = new(System.Text.Json.JsonSerializerDefaults.Web) { DefaultIgnoreCondition = System.Text.Json.Serialization.JsonIgnoreCondition.WhenWritingNull };
}
