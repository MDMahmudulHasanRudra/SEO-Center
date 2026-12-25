using System.Security.Cryptography;
using System.Text;
using System.Text.Json.Nodes;
using Microsoft.AspNetCore.WebUtilities;
using Microsoft.EntityFrameworkCore;
using Seo.Api.Core;
using Seo.Api.Data;
using Seo.Api.Data.Entities;
using Seo.Api.Providers;

namespace Seo.Api.Auth;

/// <summary>"Sign in with Google", with the Google client saved on the Integrations page.</summary>
public static partial class AuthEndpoints
{
    const string GoogleState = "google-signin:", StateCookie = "seo_google", CallbackPath = "/api/auth/callback/google";

    record SocialBody(string? Provider, string? CallbackURL);
    record SignInState(string Verifier, string Path, string? LinkUserId);
    record GoogleIdentity(string Subject, string Email, string? Name);

    static string GoogleOrigin(HttpContext http, IConfiguration config) =>
        config["PublicUrl"]?.TrimEnd('/') is { Length: > 0 } set ? set : $"{http.Request.Scheme}://{http.Request.Host}";

    // Only ever go back to a page of this app.
    static string LocalPath(string? url, string origin) =>
        url is not null && Uri.TryCreate(new Uri(origin), url, out var uri) && uri.GetLeftPart(UriPartial.Authority) == new Uri(origin).GetLeftPart(UriPartial.Authority)
        && !uri.PathAndQuery.StartsWith("//") && !uri.PathAndQuery.StartsWith("/\\") ? uri.PathAndQuery : "/";

    static void MapGoogle(RouteGroupBuilder auth, RouteGroupBuilder guarded)
    {
        guarded.MapPost("/sign-in/social", async (SocialBody body, HttpContext http, SeoDb db, CallerService caller, GoogleAuth google, Secrets secrets, IConfiguration config) =>
        {
            if (body.Provider != "google" || !google.Configured)
                throw Bad("Google sign-in isn't set up yet. Ask your administrator to add it on the Integrations page.", "PROVIDER_NOT_FOUND");
            var origin = GoogleOrigin(http, config);
            var state = WebEncoders.Base64UrlEncode(RandomNumberGenerator.GetBytes(32));
            var verifier = WebEncoders.Base64UrlEncode(RandomNumberGenerator.GetBytes(32));
            var now = Clock.Now();
            await db.Verifications.Where(v => v.Identifier.StartsWith(GoogleState) && v.ExpiresAt < now).ExecuteDeleteAsync();
            // Someone already signed in is connecting Google to their account, or proving it is still them.
            var saved = new SignInState(secrets.Seal(verifier), LocalPath(body.CallbackURL, origin), (await caller.CurrentSession(http))?.UserId);
            db.Verifications.Add(new() { Id = Guid.NewGuid().ToString(), Identifier = GoogleState + HashKey(state), Value = Json.Write(saved), ExpiresAt = now.AddMinutes(10), CreatedAt = now, UpdatedAt = now });
            await db.SaveChangesAsync();
            http.Response.Cookies.Append(StateCookie, state, new CookieOptions { HttpOnly = true, SameSite = SameSiteMode.Lax, Secure = http.Request.IsHttps, Path = CallbackPath, MaxAge = TimeSpan.FromMinutes(10) });
            var url = QueryHelpers.AddQueryString("https://accounts.google.com/o/oauth2/v2/auth", new Dictionary<string, string?>
            {
                ["client_id"] = config["Google:ClientId"]?.Trim(), ["redirect_uri"] = origin + CallbackPath, ["response_type"] = "code", ["scope"] = "openid email profile", ["prompt"] = "select_account",
                ["state"] = state, ["code_challenge"] = WebEncoders.Base64UrlEncode(SHA256.HashData(Encoding.ASCII.GetBytes(verifier))), ["code_challenge_method"] = "S256",
            });
            return Results.Ok(new { url, redirect = true });
        });

        auth.MapGet("/callback/google", async (HttpContext http, SeoDb db, CallerService caller, Secrets secrets, IConfiguration config, IHttpClientFactory clients) =>
        {
            static IResult Fail(string code) => Results.LocalRedirect("/auth-error?error=" + code);
            var query = http.Request.Query;
            var state = query["state"].ToString();
            var cookie = http.Request.Cookies[StateCookie];
            http.Response.Cookies.Delete(StateCookie, new CookieOptions { Path = CallbackPath });
            if (state == "" || cookie != state) return Fail("state_mismatch");
            var id = GoogleState + HashKey(state);
            var now = Clock.Now();
            var rows = await db.Database.SqlQuery<string>($"""delete from verification where identifier = {id} and expires_at > {now} returning value as "Value" """).ToListAsync();
            if (rows.Count == 0 || Json.Read<SignInState>(rows[0]) is not { } saved) return Fail("state_mismatch");
            if (query["code"].ToString() is not { Length: > 0 } code) return Fail("access_denied");

            var clientId = config["Google:ClientId"]?.Trim() ?? "";
            var identity = await Exchange(clients, new()
            {
                ["grant_type"] = "authorization_code", ["code"] = code, ["redirect_uri"] = GoogleOrigin(http, config) + CallbackPath,
                ["code_verifier"] = secrets.Open(saved.Verifier) ?? "", ["client_id"] = clientId, ["client_secret"] = config["Google:ClientSecret"]?.Trim() ?? "",
            }, clientId);
            if (identity is null) return Fail("oauth_code_verification_failed");
            if (identity.Email == "") return Fail("email_not_verified");

            var current = await caller.CurrentSession(http);
            if (saved.LinkUserId is not null && current?.UserId != saved.LinkUserId) return Fail("state_mismatch");

            await using var tx = await db.Database.BeginTransactionAsync();
            await db.Database.ExecuteSqlRawAsync("select pg_advisory_xact_lock(7261)");
            var user = await db.Accounts.Where(a => a.ProviderId == "google" && a.AccountId == identity.Subject).Select(a => a.User).FirstOrDefaultAsync();
            if (user is not null && saved.LinkUserId is not null && user.Id != saved.LinkUserId) return Fail("google_account_in_use");
            if (user is null)
            {
                if (saved.LinkUserId is not null)
                {
                    user = current!.User;
                    if (user.Email != identity.Email) return Fail("google_email_differs");
                }
                else if ((user = await db.Users.FirstOrDefaultAsync(u => u.Email == identity.Email)) is not null)
                {
                    // Whoever made the account, with a password or from Chithii, never proved the address was theirs.
                    if (!user.EmailVerified && await db.Accounts.AnyAsync(a => a.UserId == user.Id)) return Fail("account_not_linked");
                }
                else
                {
                    if (!Features.ServerSettings.OpenSignUp(config) && await db.Users.AnyAsync() && !await caller.HasPendingInvitation(identity.Email)) return Fail("signup_closed");
                    var name = string.IsNullOrWhiteSpace(identity.Name) ? identity.Email.Split('@')[0] : identity.Name.Trim();
                    db.Users.Add(user = new User { Id = Guid.NewGuid().ToString("N"), Email = identity.Email, Name = name, CreatedAt = now, UpdatedAt = now });
                }
                user.EmailVerified = true;
                db.Accounts.Add(new Account { Id = Guid.NewGuid().ToString(), AccountId = identity.Subject, ProviderId = "google", UserId = user.Id, CreatedAt = now, UpdatedAt = now });
                await db.SaveChangesAsync();
            }
            await tx.CommitAsync();
            // A fresh session replaces the old one, which is what "signed in just now" is read from.
            if (current is not null) await db.Sessions.Where(s => s.Id == current.Id).ExecuteDeleteAsync();
            await caller.SignIn(http, user);
            return Results.LocalRedirect(saved.Path);
        });
    }

    /// <summary>Who Google says this is. Null when the answer can't be trusted; an empty email when Google has not verified it.</summary>
    static async Task<GoogleIdentity?> Exchange(IHttpClientFactory clients, Dictionary<string, string> form, string clientId)
    {
        try
        {
            using var response = await clients.CreateClient("google").PostAsync("https://oauth2.googleapis.com/token", new FormUrlEncodedContent(form));
            if (!response.IsSuccessStatusCode) return null;
            var idToken = (await response.Content.ReadFromJsonAsync<JsonNode>())?["id_token"].Text();
            // The token came straight from Google over TLS, so its signature adds nothing; who it is for still matters.
            if (idToken?.Split('.') is not [_, var payload, _]) return null;
            var claims = JsonNode.Parse(WebEncoders.Base64UrlDecode(payload));
            if (claims?["iss"].Text() is not ("https://accounts.google.com" or "accounts.google.com") || claims["aud"].Text() != clientId
                || !(claims["exp"].Number() > DateTimeOffset.UtcNow.ToUnixTimeSeconds()) || claims["sub"].Text() is not { Length: > 0 } subject) return null;
            var verified = claims["email_verified"]?.ToString().Equals("true", StringComparison.OrdinalIgnoreCase) == true;
            return new(subject, verified ? claims["email"].Text()?.Trim().ToLowerInvariant() ?? "" : "", claims["name"].Text());
        }
        catch (Exception e) when (e is HttpRequestException or TaskCanceledException or FormatException or System.Text.Json.JsonException) { return null; }
    }
}
