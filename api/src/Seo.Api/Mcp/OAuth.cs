using System.Security.Cryptography;
using System.Text;
using System.Text.Json;
using Microsoft.AspNetCore.WebUtilities;
using Microsoft.EntityFrameworkCore;
using Seo.Api.Auth;
using Seo.Api.Core;
using Seo.Api.Data;
using Seo.Api.Data.Entities;
using Seo.Api.Features;

namespace Seo.Api.Mcp;

/// <summary>Lets apps such as Claude and ChatGPT connect with the person's approval (OAuth 2.1 with PKCE).</summary>
public class OAuth(SeoDb db, CallerService callers)
{
    const string PerplexityCallback = "https://www.perplexity.ai/api/mcp/oauth/callback";
    static readonly TimeSpan CodeLife = TimeSpan.FromMinutes(10), AccessLife = TimeSpan.FromHours(24), RefreshLife = TimeSpan.FromDays(30), RetryWindow = TimeSpan.FromMinutes(10);

    public class Refused(int status, string error, string description) : Exception(description) { public int Status => status; public string Error => error; }
    static Refused Bad(string error, string description) => new(400, error, description);

    static string NewSecret() => WebEncoders.Base64UrlEncode(RandomNumberGenerator.GetBytes(32));
    static string Hash(string secret) => Convert.ToHexStringLower(SHA256.HashData(Encoding.UTF8.GetBytes(secret)));
    static bool Same(string a, string b) => CryptographicOperations.FixedTimeEquals(Encoding.UTF8.GetBytes(a), Encoding.UTF8.GetBytes(b));

    // ---- Registration

    static bool SafeRedirect(string text) => Uri.TryCreate(text, UriKind.Absolute, out var uri) && uri.Fragment == "" && uri.UserInfo == "" && uri.Scheme switch
    {
        "https" => true,
        "http" => uri.IsLoopback,
        "javascript" or "data" or "vbscript" or "file" or "blob" or "about" or "ftp" or "ws" or "wss" => false,
        _ => true, // An app's own scheme, such as cursor://
    };

    public async Task<object> Register(JsonElement body)
    {
        if (body.ValueKind != JsonValueKind.Object) throw Bad("invalid_client_metadata", "Expected a JSON object.");
        var uris = body.TryGetProperty("redirect_uris", out var list) && list.ValueKind == JsonValueKind.Array ? list.EnumerateArray().Select(u => u.ValueKind == JsonValueKind.String ? u.GetString()! : "").ToArray() : [];
        if (uris.Length is 0 or > 20 || !uris.All(u => u.Length <= 2048 && SafeRedirect(u))) throw Bad("invalid_redirect_uri", "redirect_uris must be https, a loopback address or the app's own scheme.");
        string? Text(string key) => body.TryGetProperty(key, out var v) && v.ValueKind == JsonValueKind.String ? v.GetString() : null;
        var method = Text("token_endpoint_auth_method") ?? (uris.Contains(PerplexityCallback) ? "client_secret_post" : "none");
        if (method is not ("none" or "client_secret_post" or "client_secret_basic")) throw Bad("invalid_client_metadata", "Unsupported token_endpoint_auth_method.");
        var name = Text("client_name") is { Length: > 0 } given ? new string(given.Where(c => !char.IsControl(c)).Take(100).ToArray()) : null;
        var secret = method == "none" ? null : NewSecret();
        await db.OauthClients.Where(c => c.ExpiresAt < Clock.Now()).ExecuteDeleteAsync();
        var client = new OauthClient { Id = NewSecret()[..22], Name = name, RedirectUris = uris, AuthMethod = method, SecretHash = secret is null ? null : Hash(secret), CreatedAt = Clock.Now(), ExpiresAt = Clock.Now().AddYears(1) };
        db.OauthClients.Add(client);
        await db.SaveChangesAsync();
        var answer = new Dictionary<string, object?> { ["client_id"] = client.Id, ["client_name"] = name, ["redirect_uris"] = uris, ["token_endpoint_auth_method"] = method, ["grant_types"] = new[] { "authorization_code", "refresh_token" }, ["response_types"] = new[] { "code" }, ["scope"] = "mcp", ["client_id_issued_at"] = new DateTimeOffset(client.CreatedAt).ToUnixTimeSeconds() };
        if (secret is not null) { answer["client_secret"] = secret; answer["client_secret_expires_at"] = new DateTimeOffset(client.ExpiresAt).ToUnixTimeSeconds(); }
        return answer;
    }

    // ---- Consent

    public record Request(OauthClient Client, string RedirectUri, string? State, string? Problem, string? Detail, string Challenge, bool HasMcpScope);

    static bool SameRedirect(string registered, string asked) => registered == asked ||
        // Desktop apps pick a free port each time.
        Uri.TryCreate(registered, UriKind.Absolute, out var a) && Uri.TryCreate(asked, UriKind.Absolute, out var b) && a.Scheme == "http" && b.Scheme == "http" && a.IsLoopback && b.IsLoopback && a.Host == b.Host && a.PathAndQuery == b.PathAndQuery && b.Fragment == "" && b.UserInfo == "";

    /// <summary>Reads an authorization request. Throws while there is no trusted address to send the person back to.</summary>
    public async Task<Request> Read(string query, string baseUrl)
    {
        var q = QueryHelpers.ParseQuery(query);
        string? One(string key) => q.TryGetValue(key, out var v) && v.Count == 1 ? v[0] : null;
        var now = Clock.Now();
        var id = One("client_id");
        var client = await db.OauthClients.AsNoTracking().FirstOrDefaultAsync(c => c.Id == id && c.ExpiresAt > now) ?? throw Bad("invalid_client", "This app isn't registered here, or its registration ran out. Remove the connection in the app and add it again.");
        var redirect = One("redirect_uri") ?? (client.RedirectUris.Length == 1 ? client.RedirectUris[0] : null);
        if (redirect is null || !client.RedirectUris.Any(r => SameRedirect(r, redirect))) throw Bad("invalid_request", "The redirect address doesn't match the one this app registered.");
        var scopes = (One("scope") ?? "mcp").Split(' ', StringSplitOptions.RemoveEmptyEntries);
        var challenge = One("code_challenge") ?? "";
        var (problem, detail) = One("response_type") != "code" ? ("unsupported_response_type", "Only response_type=code is supported.")
            : challenge.Length != 43 || One("code_challenge_method") != "S256" ? ("invalid_request", "PKCE with S256 is required.")
            : One("resource") is { } r && r.TrimEnd('/') != baseUrl && r.TrimEnd('/') != baseUrl + "/mcp" ? ("invalid_target", "Unknown resource.")
            : ((string?, string?))(null, null);
        return new(client, redirect, One("state"), problem, detail, challenge, scopes.Contains("mcp"));
    }

    public static string Back(Request request, string baseUrl, params (string Key, string? Value)[] values) => QueryHelpers.AddQueryString(request.RedirectUri,
        values.Append(("state", request.State)).Append(("iss", baseUrl)).Where(v => v.Item2 is not null).ToDictionary(v => v.Item1, v => v.Item2));

    public async Task<string> Decide(Ctx ctx, string query, bool accept, string baseUrl)
    {
        var request = await Read(query, baseUrl);
        if (request.Problem is not null) return Back(request, baseUrl, ("error", request.Problem), ("error_description", request.Detail));
        if (!accept) return Back(request, baseUrl, ("error", "access_denied"));
        if (!request.HasMcpScope) return Back(request, baseUrl, ("error", "invalid_scope"));
        await db.OauthGrants.Where(g => g.ClientId == request.Client.Id && g.UserId == ctx.UserId && g.OrganizationId == ctx.OrganizationId).ExecuteDeleteAsync();
        var (code, grant) = (NewSecret(), new OauthGrant { Id = Guid.NewGuid().ToString(), ClientId = request.Client.Id, UserId = ctx.UserId, OrganizationId = ctx.OrganizationId, RedirectHost = new Uri(request.RedirectUri).Host, CreatedAt = Clock.Now() });
        db.OauthGrants.Add(grant);
        db.OauthCodes.Add(new() { Hash = Hash(code), GrantId = grant.Id, RedirectUri = request.RedirectUri, Challenge = request.Challenge, ExpiresAt = Clock.Now() + CodeLife });
        await db.SaveChangesAsync();
        var now = Clock.NowIso();
        await db.Database.ExecuteSqlAsync($"insert into organization_activation_state (organization_id, first_mcp_authorized_at, updated_at) values ({ctx.OrganizationId}, {now}, {now}) on conflict (organization_id) do update set first_mcp_authorized_at = coalesce(organization_activation_state.first_mcp_authorized_at, excluded.first_mcp_authorized_at)");
        return Back(request, baseUrl, ("code", code));
    }

    // ---- Tokens

    public async Task<object> Token(IFormCollection form, string? authorization)
    {
        var (id, secret) = ((string?)form["client_id"], (string?)form["client_secret"]);
        if (authorization?.StartsWith("Basic ", StringComparison.OrdinalIgnoreCase) == true)
        {
            try { var pair = Encoding.UTF8.GetString(Convert.FromBase64String(authorization[6..])).Split(':', 2); (id, secret) = (Uri.UnescapeDataString(pair[0]), Uri.UnescapeDataString(pair[1])); }
            catch (Exception e) when (e is FormatException or IndexOutOfRangeException) { throw new Refused(401, "invalid_client", "Bad client credentials."); }
        }
        var now = Clock.Now();
        var client = await db.OauthClients.FirstOrDefaultAsync(c => c.Id == id && c.ExpiresAt > now);
        if (client is null || client.SecretHash is not null && (secret is null || !Same(client.SecretHash, Hash(secret)))) throw new Refused(401, "invalid_client", "This app's registration wasn't recognized. Reconnect to continue.");
        return (string?)form["grant_type"] switch
        {
            "authorization_code" => await Exchange(client, form),
            "refresh_token" => await Renew(client, form),
            _ => throw Bad("unsupported_grant_type", "Use authorization_code or refresh_token."),
        };
    }

    async Task<object> Exchange(OauthClient client, IFormCollection form)
    {
        var hash = Hash((string?)form["code"] ?? "");
        var code = await db.OauthCodes.AsNoTracking().Include(c => c.Grant).FirstOrDefaultAsync(c => c.Hash == hash);
        // Deleting it is what spends it, so two requests can't both win.
        if (code is null || code.Grant.ClientId != client.Id || await db.OauthCodes.Where(c => c.Hash == hash).ExecuteDeleteAsync() != 1 || code.ExpiresAt < Clock.Now()) throw Bad("invalid_grant", "This code was already used or has run out. Connect again.");
        if ((string?)form["redirect_uri"] is { } uri && uri != code.RedirectUri) throw Bad("invalid_grant", "The redirect address changed.");
        var verifier = (string?)form["code_verifier"] ?? "";
        if (!Same(WebEncoders.Base64UrlEncode(SHA256.HashData(Encoding.ASCII.GetBytes(verifier))), code.Challenge)) throw Bad("invalid_grant", "The code verifier doesn't match.");
        return await Issue(code.GrantId);
    }

    async Task<object> Renew(OauthClient client, IFormCollection form)
    {
        var hash = Hash((string?)form["refresh_token"] ?? "");
        var now = Clock.Now();
        var old = await db.OauthTokens.AsNoTracking().Include(t => t.Grant).FirstOrDefaultAsync(t => t.Hash == hash && t.Refresh && t.ExpiresAt > now);
        // A client that lost our answer may repeat itself for a few minutes.
        if (old is null || old.Grant.ClientId != client.Id || old.ReplacedAt < now - RetryWindow) throw Bad("invalid_grant", "This connection has ended. Reconnect to continue.");
        if (await callers.RoleIn(old.Grant.UserId, old.Grant.OrganizationId) is null) throw Bad("invalid_grant", "You no longer have access to this organization. Reconnect to continue.");
        await db.OauthTokens.Where(t => t.Hash == hash && t.ReplacedAt == null).ExecuteUpdateAsync(s => s.SetProperty(t => t.ReplacedAt, now));
        return await Issue(old.GrantId);
    }

    async Task<object> Issue(string grantId)
    {
        var (access, refresh, now) = (NewSecret(), NewSecret(), Clock.Now());
        await db.OauthTokens.Where(t => t.GrantId == grantId && t.ExpiresAt < now).ExecuteDeleteAsync();
        db.OauthTokens.AddRange(new OauthToken { Hash = Hash(access), GrantId = grantId, ExpiresAt = now + AccessLife }, new OauthToken { Hash = Hash(refresh), GrantId = grantId, Refresh = true, ExpiresAt = now + RefreshLife });
        await db.SaveChangesAsync();
        return new Dictionary<string, object> { ["access_token"] = access, ["token_type"] = "Bearer", ["expires_in"] = (int)AccessLife.TotalSeconds, ["refresh_token"] = refresh, ["scope"] = "mcp" };
    }

    // ---- Who is calling /mcp

    public record Caller(Ctx Ctx, bool ByKey);

    public async Task<Caller> Authenticate(HttpRequest request)
    {
        var bearer = request.Headers.Authorization.ToString() is { } h && h.StartsWith("Bearer ", StringComparison.OrdinalIgnoreCase) ? h[7..].Trim() : null;
        var key = request.Headers["x-api-key"].ToString() is { Length: > 0 } given ? given.Trim() : bearer?.StartsWith("oseo_") == true ? bearer : null;
        var now = Clock.Now();
        (string User, string? Organization) who;
        if (key is not null)
        {
            var hash = AuthEndpoints.HashKey(key);
            var row = await db.Apikeys.AsNoTracking().FirstOrDefaultAsync(k => k.Key == hash);
            if (row is null || row.Enabled == false || row.ExpiresAt < now) throw new Refused(401, "invalid_api_key", "This API key isn't valid. Create a new one in Settings.");
            if (row.LastRequest is null || row.LastRequest < now.AddMinutes(-1)) await db.Apikeys.Where(k => k.Id == row.Id).ExecuteUpdateAsync(s => s.SetProperty(k => k.LastRequest, now));
            who = (row.ReferenceId, Json.Read<JsonElement?>(row.Metadata)?.TryGetProperty("organizationId", out var o) == true ? o.GetString() : null);
        }
        else
        {
            if (bearer is null) throw new Refused(401, "invalid_token", "Sign in to use this server.");
            var hash = Hash(bearer);
            var token = await db.OauthTokens.AsNoTracking().Include(t => t.Grant).FirstOrDefaultAsync(t => t.Hash == hash && !t.Refresh && t.ExpiresAt > now) ?? throw new Refused(401, "invalid_token", "This connection has ended. Reconnect to continue.");
            who = (token.Grant.UserId, token.Grant.OrganizationId);
        }
        // Checked every time: leaving the organization ends access at once.
        var role = await callers.RoleIn(who.User, who.Organization) ?? throw new Refused(403, "account_access_revoked", "You no longer have access to this organization.");
        var email = await db.Users.Where(u => u.Id == who.User).Select(u => u.Email).FirstAsync();
        return new(new Ctx(who.User, email, who.Organization!, role), key is not null);
    }

    // ---- Addresses

    record ConsentBody(bool Accept, string Query);

    static async Task<IResult> Guarded(Func<Task<IResult>> run)
    {
        try { return await run(); }
        catch (Refused e) { return Results.Json(new { error = e.Error, error_description = e.Message }, statusCode: e.Status); }
    }

    public static void Map(WebApplication app)
    {
        string Base(HttpContext http) => ReportPages.PublicUrl(app.Configuration, http.Request);
        void Open(HttpContext http) { http.Response.Headers.AccessControlAllowOrigin = "*"; http.Response.Headers.CacheControl = "no-store"; }

        object Server(HttpContext http)
        {
            var url = Base(http);
            Open(http);
            return new Dictionary<string, object>
            {
                ["issuer"] = url, ["authorization_endpoint"] = url + "/api/auth/oauth2/authorize", ["token_endpoint"] = url + "/api/auth/oauth2/token", ["registration_endpoint"] = url + "/api/auth/oauth2/register",
                ["scopes_supported"] = new[] { "mcp" }, ["response_types_supported"] = new[] { "code" }, ["grant_types_supported"] = new[] { "authorization_code", "refresh_token" },
                ["token_endpoint_auth_methods_supported"] = new[] { "none", "client_secret_post", "client_secret_basic" }, ["code_challenge_methods_supported"] = new[] { "S256" }, ["authorization_response_iss_parameter_supported"] = true,
            };
        }
        object Resource(HttpContext http) { var url = Base(http); Open(http); return new Dictionary<string, object> { ["resource"] = url + "/mcp", ["authorization_servers"] = new[] { url }, ["scopes_supported"] = new[] { "mcp" }, ["bearer_methods_supported"] = new[] { "header" } }; }
        foreach (var end in new[] { "", "/mcp" })
        {
            app.MapGet("/.well-known/oauth-authorization-server" + end, Server);
            app.MapGet("/.well-known/oauth-protected-resource" + end, Resource);
        }
        app.MapGet("/api/auth/oauth2/authorize", (HttpContext http, OAuth oauth) => Guarded(async () =>
        {
            var request = await oauth.Read(http.Request.QueryString.Value ?? "", Base(http));
            return Results.Redirect(request.Problem is null ? "/oauth-consent" + http.Request.QueryString : Back(request, Base(http), ("error", request.Problem), ("error_description", request.Detail)));
        }));
        app.MapPost("/api/auth/oauth2/token", (HttpContext http, OAuth oauth) => Guarded(async () =>
        {
            Open(http);
            if (!http.Request.HasFormContentType) throw Bad("invalid_request", "Send a form body.");
            return Results.Json(await oauth.Token(await http.Request.ReadFormAsync(), http.Request.Headers.Authorization));
        })).DisableAntiforgery();
        app.MapPost("/api/auth/oauth2/register", (HttpContext http, OAuth oauth) => Guarded(async () =>
        {
            Open(http);
            try { using var body = await JsonDocument.ParseAsync(http.Request.Body, cancellationToken: http.RequestAborted); return Results.Json(await oauth.Register(body.RootElement), statusCode: 201); }
            catch (JsonException) { throw Bad("invalid_client_metadata", "Expected a JSON object."); }
        })).RequireRateLimiting("credentials").WithMetadata(new Microsoft.AspNetCore.Mvc.RequestSizeLimitAttribute(64_000));
        app.MapMethods("/api/auth/oauth2/{part}", ["OPTIONS"], (HttpContext http) => { Open(http); http.Response.Headers.AccessControlAllowHeaders = "Content-Type, Authorization"; http.Response.Headers.AccessControlAllowMethods = "POST, OPTIONS"; return Results.NoContent(); });
        app.MapPost("/api/oauth/consent", async (ConsentBody body, HttpContext http, OAuth oauth, CallerService callers) =>
        {
            if (http.Request.Headers.Origin.ToString() is { Length: > 0 } origin && origin != Base(http) && origin != $"{http.Request.Scheme}://{http.Request.Host}") return Results.Json(new { error = "Open this page from the app itself." }, statusCode: 403);
            Ctx ctx;
            try { ctx = await callers.Resolve(http, null, false); }
            catch (AppError) { return Results.Json(new { error = "Sign in required" }, statusCode: 401); }
            try { return Results.Json(new { redirectTo = await oauth.Decide(ctx, body.Query, body.Accept, Base(http)) }); }
            catch (Refused e) { return Results.Json(new { error = e.Message }, statusCode: e.Status); }
        });
    }
}

/// <summary>The connected apps a person sees in Settings.</summary>
public class McpConnections(SeoDb db, OAuth oauth, IConfiguration config, CallerService callers)
{
    public record QueryInput([System.ComponentModel.DataAnnotations.Required, System.ComponentModel.DataAnnotations.MaxLength(8000)] string Query);
    public record RevokeInput([System.ComponentModel.DataAnnotations.Required] string Kind, string? GrantId);

    [Rpc("mcp-connections/getMcpConsentRequest", Scope.User)]
    public async Task<object> Consent(Ctx ctx, QueryInput input, HttpContext http)
    {
        try { var r = await oauth.Read(input.Query, ReportPages.PublicUrl(config, http.Request)); return new { clientName = r.Client.Name, redirectUri = r.RedirectUri, r.HasMcpScope }; }
        catch (OAuth.Refused e) { throw AppError.Invalid(e.Message); }
    }

    [Rpc("mcp-connections/getMcpConsentPrompt", Scope.User)]
    public object? Prompt(Ctx ctx) => null;

    static string? WebChat(string host) => host is "claude.ai" or "claude.com" ? "claude" : host is "chatgpt.com" or "www.chatgpt.com" ? "chatgpt" : null;

    [Rpc("mcp-connections/listMcpConnections", Scope.User)]
    public async Task<object> List(Ctx ctx) => (await db.OauthGrants.AsNoTracking().Include(g => g.Client).Where(g => g.UserId == ctx.UserId && db.OauthTokens.Any(t => t.GrantId == g.Id && t.Refresh && t.ExpiresAt > Clock.Now())).OrderByDescending(g => g.CreatedAt).ToListAsync())
        .Select(g => new { kind = "oauth", g.Id, clientName = g.Client.Name ?? g.RedirectHost, webChat = WebChat(g.RedirectHost), createdAt = new DateTimeOffset(g.CreatedAt).ToUnixTimeMilliseconds(), g.OrganizationId });

    /// <summary>Onboarding polls this until the person's first agent connects.</summary>
    [Rpc("onboarding/getOnboardingAgent", Scope.User)]
    public async Task<object?> FirstAgent(Ctx ctx)
    {
        var now = Clock.Now();
        var host = await db.OauthGrants.Where(g => g.UserId == ctx.UserId && g.OrganizationId == ctx.OrganizationId && db.OauthTokens.Any(t => t.GrantId == g.Id && t.Refresh && t.ExpiresAt > now))
            .OrderByDescending(g => g.CreatedAt).Select(g => g.RedirectHost).FirstOrDefaultAsync();
        if (host is null) return null;
        return new { webChat = WebChat(host), domain = await callers.AccessibleProjects(ctx).OrderByDescending(p => p.CreatedAt).Select(p => p.Domain).FirstOrDefaultAsync() };
    }

    [Rpc("mcp-connections/revokeMcpConnection", Scope.User)]
    public async Task<object> Revoke(Ctx ctx, RevokeInput input)
    {
        if (input.Kind != "oauth" || await db.OauthGrants.Where(g => g.Id == input.GrantId && g.UserId == ctx.UserId).ExecuteDeleteAsync() == 0) throw AppError.NotFound();
        return new { revoked = true };
    }
}
