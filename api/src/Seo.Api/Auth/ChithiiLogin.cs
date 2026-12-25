using System.ComponentModel.DataAnnotations;
using System.Net;
using System.Security.Cryptography;
using System.Text;
using System.Text.Json;
using System.Text.Json.Nodes;
using Microsoft.AspNetCore.WebUtilities;
using Microsoft.EntityFrameworkCore;
using Seo.Api.Core;
using Seo.Api.Data;
using Seo.Api.Data.Entities;
using Seo.Api.Integrations;
using Seo.Api.Providers;

namespace Seo.Api.Auth;

/// <summary>
/// Opening SEO Center from Chithii. Chithii sends the person here with a signed token that lives two minutes
/// (its docs/CUSTOM_APP_GUIDE.md); the signing secret is saved on the Integrations page.
/// </summary>
public static partial class AuthEndpoints
{
    const string ChithiiUsed = "chithii-used:", ChithiiConnect = "chithii-connect:", ConnectCookie = "seo_chithii", ConnectPath = "/chithii/connect";

    record ChithiiPerson(string Subject, string Email, string Name, string Path, string TokenId, DateTime Expires);
    record PendingConnect(string Subject, string UserId, string Path);

    public static void MapChithii(this WebApplication app)
    {
        var pages = app.MapGroup("/chithii");

        pages.MapGet("/launch", async (string? chithii_token, HttpContext http, SeoDb db, CallerService caller, IConfiguration config) =>
        {
            if (!ChithiiSignIn.Connected(config)) return Page(http, 404, "Not connected yet", "Ask your administrator to connect Chithii on the Integrations page in SEO Center.");
            if (ReadChithiiToken(chithii_token, config[ChithiiSignIn.Secret]!.Trim()) is not { } person) return Expired(http);

            var now = Clock.Now();
            await using var tx = await db.Database.BeginTransactionAsync();
            // The same lock as signing up: one token is used once, and one person is made once.
            await db.Database.ExecuteSqlRawAsync("select pg_advisory_xact_lock(7261)");
            var used = ChithiiUsed + HashKey(person.TokenId);
            if (await db.Verifications.AnyAsync(v => v.Identifier == used)) return Expired(http);
            await db.Verifications.Where(v => (v.Identifier.StartsWith(ChithiiUsed) || v.Identifier.StartsWith(ChithiiConnect)) && v.ExpiresAt < now).ExecuteDeleteAsync();
            Remember(db, used, "", person.Expires, now);

            var user = await db.Accounts.Where(a => a.ProviderId == "chithii" && a.AccountId == person.Subject).Select(a => a.User).FirstOrDefaultAsync();
            if (user is null)
            {
                if (person.Email == "") return await Keep(Page(http, 403, "Add your email in Chithii", "Your Chithii account has no email address. Add it under My account, then open SEO Center again."));
                // The oldest organization is the one that set this server up, and whose administrator connected Chithii.
                var organizationId = await db.Organizations.OrderBy(o => o.CreatedAt).ThenBy(o => o.Id).Select(o => o.Id).FirstOrDefaultAsync();
                if (organizationId is null) return await Keep(Page(http, 403, "Not ready yet", "The administrator has to sign in to SEO Center once first."));

                if (await db.Users.FirstOrDefaultAsync(u => u.Email == person.Email) is { } existing)
                {
                    // Chithii did not check that this address is theirs, so the account's own password decides, once.
                    if (await PasswordAccount(db, existing.Id) is null)
                        return await Keep(Page(http, 403, "Choose a password first", "SEO Center already has an account with your email, and it has no password. Sign in to SEO Center, choose a password in Settings, then open it from Chithii again."));
                    var key = Convert.ToHexStringLower(RandomNumberGenerator.GetBytes(32));
                    Remember(db, ChithiiConnect + HashKey(key), Json.Write(new PendingConnect(person.Subject, existing.Id, person.Path)), now.AddMinutes(10), now);
                    http.Response.Cookies.Append(ConnectCookie, key, new CookieOptions { HttpOnly = true, SameSite = SameSiteMode.Lax, Secure = http.Request.IsHttps, Path = ConnectPath, MaxAge = TimeSpan.FromMinutes(10) });
                    return await Keep(Results.LocalRedirect(ConnectPath));
                }

                db.Users.Add(user = new User { Id = Guid.NewGuid().ToString("N"), Email = person.Email, Name = person.Name, CreatedAt = now, UpdatedAt = now });
                db.Accounts.Add(ChithiiAccount(person.Subject, user.Id, now));
                // A member sees no website until an administrator adds them to one. Someone removed from the team later stays out.
                db.Members.Add(new Member { Id = Guid.NewGuid().ToString(), OrganizationId = organizationId, UserId = user.Id, Role = "member", CreatedAt = now });
            }
            await Keep(Results.Empty);
            return await Enter(http, db, caller, user, person.Path);

            async Task<IResult> Keep(IResult result) { await db.SaveChangesAsync(); await tx.CommitAsync(); return result; }
        });

        pages.MapGet("/connect", async (HttpContext http, SeoDb db) =>
            await Pending(http, db) is { } pending ? await ConnectForm(http, db, pending, null) : Expired(http));

        pages.MapPost("/connect", async (HttpContext http, SeoDb db, CallerService caller) =>
        {
            if (!http.Request.HasFormContentType || await Pending(http, db) is not { } pending) return Expired(http);
            var password = (await http.Request.ReadFormAsync())["password"].ToString();
            var user = await db.Users.FindAsync(pending.UserId);
            if (user is null || await PasswordAccount(db, user.Id) is not { } account) return Expired(http);
            if (!PasswordMatches(user, account, password)) return await ConnectForm(http, db, pending, "That password is not right. Try again.");

            await using var tx = await db.Database.BeginTransactionAsync();
            await db.Database.ExecuteSqlRawAsync("select pg_advisory_xact_lock(7261)");
            var id = ConnectId(http);
            if (await db.Verifications.Where(v => v.Identifier == id).ExecuteDeleteAsync() == 0 || await db.Accounts.AnyAsync(a => a.ProviderId == "chithii" && a.AccountId == pending.Subject)) return Expired(http);
            db.Accounts.Add(ChithiiAccount(pending.Subject, user.Id, Clock.Now()));
            await db.SaveChangesAsync();
            await tx.CommitAsync();
            http.Response.Cookies.Delete(ConnectCookie, new CookieOptions { Path = ConnectPath });
            return await Enter(http, db, caller, user, pending.Path);
        }).RequireRateLimiting("credentials");
    }

    /// <summary>Who Chithii says this is. Null unless the signature and the time are right.</summary>
    // Chithii gives every connected app its own secret, so the signature already says the token was made for this one.
    static ChithiiPerson? ReadChithiiToken(string? token, string secret)
    {
        if (token is not { Length: < 8000 } || token.Split('.') is not [var body, var signature]) return null;
        var expected = WebEncoders.Base64UrlEncode(HMACSHA256.HashData(Encoding.UTF8.GetBytes(secret), Encoding.UTF8.GetBytes(body)));
        if (!CryptographicOperations.FixedTimeEquals(Encoding.UTF8.GetBytes(expected), Encoding.UTF8.GetBytes(signature))) return null;
        try
        {
            var claims = JsonNode.Parse(WebEncoders.Base64UrlDecode(body));
            if (claims?["iss"].Text() != "chithii" || claims["exp"].Number() is not { } exp || exp <= DateTimeOffset.UtcNow.ToUnixTimeSeconds()
                || claims["sub"].Text() is not { Length: > 0 } subject || claims["jti"].Text() is not { Length: > 0 } id) return null;
            var email = claims["email"].Text()?.Trim().ToLowerInvariant() ?? "";
            if (!new EmailAddressAttribute().IsValid(email)) email = "";
            var name = claims["name"].Text()?.Trim() is { Length: > 0 } given ? given[..Math.Min(given.Length, 120)] : email.Split('@')[0];
            return new(subject, email, name, LocalPath(claims["path"].Text(), "http://localhost"), id, DateTimeOffset.FromUnixTimeSeconds((long)exp).UtcDateTime);
        }
        catch (Exception e) when (e is FormatException or JsonException or InvalidOperationException or ArgumentOutOfRangeException) { return null; }
    }

    static async Task<IResult> Enter(HttpContext http, SeoDb db, CallerService caller, User user, string path)
    {
        var current = await caller.CurrentSession(http);
        // Opening the app again does not need another session; somebody else's ends here.
        if (current?.UserId != user.Id)
        {
            if (current is not null) await db.Sessions.Where(s => s.Id == current.Id).ExecuteDeleteAsync();
            await caller.SignIn(http, user);
        }
        return Results.LocalRedirect(path);
    }

    static Account ChithiiAccount(string subject, string userId, DateTime now) =>
        new() { Id = Guid.NewGuid().ToString(), AccountId = subject, ProviderId = "chithii", UserId = userId, CreatedAt = now, UpdatedAt = now };

    static void Remember(SeoDb db, string identifier, string value, DateTime until, DateTime now) =>
        db.Verifications.Add(new() { Id = Guid.NewGuid().ToString(), Identifier = identifier, Value = value, ExpiresAt = until, CreatedAt = now, UpdatedAt = now });

    static string ConnectId(HttpContext http) => ChithiiConnect + HashKey(http.Request.Cookies[ConnectCookie] ?? "");

    static async Task<PendingConnect?> Pending(HttpContext http, SeoDb db)
    {
        var id = ConnectId(http);
        var now = Clock.Now();
        return await db.Verifications.Where(v => v.Identifier == id && v.ExpiresAt > now).Select(v => v.Value).FirstOrDefaultAsync() is { } saved ? Json.Read<PendingConnect>(saved) : null;
    }

    static async Task<IResult> ConnectForm(HttpContext http, SeoDb db, PendingConnect pending, string? problem)
    {
        var email = await db.Users.Where(u => u.Id == pending.UserId).Select(u => u.Email).FirstOrDefaultAsync();
        return Page(http, problem is null ? 200 : 401, "Connect your account", $"Type your SEO Center password once. After that, Chithii opens SEO Center for you. Go on only if you opened this from Chithii yourself.",
            $"""
            <form method="post" action="{ConnectPath}">
            <p class="who">{WebUtility.HtmlEncode(email)}</p>
            {(problem is null ? "" : $"<p class=\"bad\" role=\"alert\">{WebUtility.HtmlEncode(problem)}</p>")}
            <label for="password">SEO Center password</label>
            <input id="password" name="password" type="password" autocomplete="current-password" required autofocus>
            <button>Connect</button>
            </form>
            """);
    }

    static IResult Expired(HttpContext http) => Page(http, 401, "This link has expired", "Open SEO Center again from Chithii.");

    /// <summary>A page that works without the app's scripts, and inside Chithii.</summary>
    static IResult Page(HttpContext http, int status, string title, string text, string more = "")
    {
        http.Response.Headers.CacheControl = "no-store";
        return Results.Content($$"""
            <!doctype html><html lang="en"><head><meta charset="utf-8"><meta name="viewport" content="width=device-width, initial-scale=1"><title>{{title}} - SEO Center</title>
            <style>
            body{margin:0;min-height:100vh;display:grid;place-items:center;background:#dde5ee;color:#16202b;font:16px/1.5 system-ui,sans-serif}
            main{box-sizing:border-box;width:min(420px,calc(100% - 32px));background:#fff;border-radius:12px;padding:32px}
            h1{margin:0 0 8px;font-size:22px} p{margin:0 0 16px;color:#4a5765} .who{color:#16202b;font-weight:600;overflow-wrap:anywhere} .bad{color:#b42318}
            label{display:block;margin-bottom:6px;font-weight:600} input,button{box-sizing:border-box;width:100%;min-height:44px;border-radius:8px;font:inherit}
            input{border:1px solid #8a97a5;padding:0 12px;margin-bottom:16px} button{border:0;background:#1a7f56;color:#fff;font-weight:600;cursor:pointer}
            input:focus-visible,button:focus-visible{outline:3px solid #7cc4a4;outline-offset:2px}
            </style></head><body><main><h1>{{title}}</h1><p>{{text}}</p>{{more}}</main></body></html>
            """, "text/html; charset=utf-8", statusCode: status);
    }
}
