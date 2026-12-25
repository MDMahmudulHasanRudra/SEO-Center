using System.ComponentModel.DataAnnotations;
using System.Globalization;
using System.Net;
using System.Security.Cryptography;
using System.Text;
using System.Text.Json;
using System.Text.Json.Nodes;
using System.Text.RegularExpressions;
using Microsoft.AspNetCore.WebUtilities;
using Microsoft.EntityFrameworkCore;
using Seo.Api.Core;
using Seo.Api.Data;
using Seo.Api.Data.Entities;
using Seo.Api.Providers;

namespace Seo.Api.Auth;

/// <summary>
/// The connection with Chithii (docs/chithii.md). Its server asks for a team and for each sign-in with requests signed
/// by one secret both servers hold; nobody pastes anything. All of it is off until that secret is set.
/// </summary>
public static partial class ChithiiSetup
{
    [GeneratedRegex(@"\A(https://(\*\.)?[A-Za-z0-9.-]+|http://(localhost|127\.0\.0\.1))(:\d{1,5})?\z")] private static partial Regex Origin();

    /// <summary>The shared secret. A short one counts as none.</summary>
    public static string? Secret(IConfiguration config) => config["Chithii:Secret"]?.Trim() is { Length: >= 32 } secret ? secret : null;

    /// <summary>The other websites that may show SEO Center inside their own page. Empty when Chithii is not connected.</summary>
    // It goes into a response header, so only plain addresses get through, whatever .env says.
    public static string MayFrame(IConfiguration config) => Secret(config) is null ? "" :
        string.Join(' ', (config["Chithii:Origins"] ?? "").Split([',', ' '], StringSplitOptions.RemoveEmptyEntries).Where(o => Origin().IsMatch(o)));
}

public static partial class AuthEndpoints
{
    const string ChithiiUsed = "chithii-used:", ChithiiCode = "chithii-code:", ChithiiConnect = "chithii-connect:", ConnectCookie = "seo_chithii", ConnectPath = "/chithii/connect";
    const int ChithiiMaxBody = 64 * 1024, ChithiiMaxSkew = 300;

    /// <summary>One opening. With a subject, the account's own password has to connect the two first.</summary>
    record Opening(string UserId, string OrganizationId, string Path, string? Subject = null, string? Role = null);

    public static void MapChithii(this WebApplication app)
    {
        Signed("/provision", async (body, db) =>
        {
            if (Field(body, "contractVersion") is not (null or "v1")) return Problem(400, "UNSUPPORTED_CONTRACT", "Only contract v1 is supported.");
            if (Field(body, "hostCustomerId") is not { Length: > 0 and <= 200 } customer || Field(body, "hostProjectId") is not { Length: > 0 and <= 200 } project)
                return Problem(400, "VALIDATION_ERROR", "hostCustomerId and hostProjectId are required.");
            var connection = await db.ChithiiConnections.FirstOrDefaultAsync(c => c.ProjectId == project);
            if (connection is not null && connection.CustomerId != customer) return Problem(409, "CONFLICT", "This project is connected for another customer.");
            if (connection is null)
            {
                // The team that set this server up: its administrators hold the server's keys.
                var server = app.Services.GetRequiredService<Integrations.SettingsStore>().ServerTeam;
                var first = await db.Organizations.Where(o => o.Id == server).Select(o => o.Id).FirstOrDefaultAsync();
                // Without it, the first workspace to connect would become the one that runs the server.
                if (first is null) return Problem(409, "CONFLICT", "SEO Center has no administrator yet. Create the first account in it, then connect again.");
                var team = app.Configuration["Chithii:HomeCustomerId"]?.Trim() == customer && !await db.ChithiiConnections.AnyAsync(c => c.OrganizationId == first) ? first : null;
                if (team is null)
                {
                    team = Guid.NewGuid().ToString();
                    var name = Field(body, "workspaceName") ?? Field(body, "projectName") ?? "Workspace";
                    db.Organizations.Add(new Organization { Id = team, Name = name[..Math.Min(name.Length, 120)], Slug = "org-" + team, CreatedAt = Clock.Now() });
                }
                db.ChithiiConnections.Add(connection = new() { Id = Guid.NewGuid().ToString(), CustomerId = customer, ProjectId = project, OrganizationId = team, CreatedAt = Clock.Now() });
            }
            return Connected(connection);
        });

        Signed("/connection/pause", (body, db) => Pause(body, db, true));
        Signed("/connection/resume", (body, db) => Pause(body, db, false));

        Signed("/sso/launch", async (body, db) =>
        {
            if (await Find(body, db) is not { } connection) return Problem(404, "NOT_FOUND", "This project is not connected.");
            if (connection.Paused) return Problem(403, "INTEGRATION_DISABLED", "This connection is turned off in Chithii.");
            if (Field(body, "subject") is not { Length: >= 16 and <= 128 } subject || !subject.All(char.IsAsciiLetterOrDigit)) return Problem(400, "VALIDATION_ERROR", "The person is not named.");
            var path = LocalPath(Field(body, "returnPath"), "http://localhost");
            var team = connection.OrganizationId;
            var now = Clock.Now();

            var user = await db.Accounts.Where(a => a.ProviderId == "chithii" && a.AccountId == subject).Select(a => a.User).FirstOrDefaultAsync();
            if (user is not null)
                return await db.Members.AnyAsync(m => m.UserId == user.Id && m.OrganizationId == team) ? Open(new(user.Id, team, path))
                    : Problem(403, "FORBIDDEN", "You were removed from this team in SEO Center. Ask its administrator to add you again.");

            var email = Field(body, "email")?.ToLowerInvariant() ?? "";
            // Chithii logins need no email address. An account here does, so theirs is one that can never exist.
            if (!new EmailAddressAttribute().IsValid(email)) email = subject[..Math.Min(subject.Length, 32)].ToLowerInvariant() + "@chithii.invalid";
            // Whoever runs the Chithii workspace runs its team here. A member sees a website once an administrator adds them to it.
            var role = Field(body, "role") != "OWNER" ? "member" : await db.Members.AnyAsync(m => m.OrganizationId == team && m.Role == "owner") ? "admin" : "owner";

            user = await db.Users.FirstOrDefaultAsync(u => u.Email == email);
            if (user is null)
            {
                var name = Field(body, "displayName") ?? "Chithii user";
                db.Users.Add(user = new User { Id = Guid.NewGuid().ToString("N"), Email = email, Name = name[..Math.Min(name.Length, 120)], CreatedAt = now, UpdatedAt = now });
            }
            // Chithii did not check that this address is theirs, so an account that is already here has to agree, once.
            else if (!await OnlyFrom(db, user.Id, connection.CustomerId))
                return await PasswordAccount(db, user.Id) is null
                    ? Problem(403, "FORBIDDEN", "SEO Center already has an account with your email, and it has no password. Sign in to SEO Center, choose a password in Settings, then open it from Chithii again.")
                    : Open(new(user.Id, team, path, subject, role));
            await Join(db, user.Id, team, subject, role);
            return Open(new(user.Id, team, path));

            IResult Open(Opening opening)
            {
                var code = WebEncoders.Base64UrlEncode(RandomNumberGenerator.GetBytes(32));
                var until = now.AddMinutes(2);
                Remember(db, ChithiiCode + HashKey(code), Json.Write(opening), until, now);
                return Results.Json(new { mode = opening.Subject is null ? "signIn" : "link", launchPath = "/chithii/open?code=" + code, expiresAtUtc = until });
            }
        });

        var pages = app.MapGroup("/chithii");

        pages.MapGet("/open", async (string? code, HttpContext http, SeoDb db, CallerService caller) =>
        {
            if (await Take(db, ChithiiCode + HashKey(code ?? "")) is not { } opening) return Expired(http);
            if (opening.Subject is null) return await Enter(http, db, caller, opening);
            var key = Convert.ToHexStringLower(RandomNumberGenerator.GetBytes(32));
            Remember(db, ChithiiConnect + HashKey(key), Json.Write(opening), Clock.Now().AddMinutes(10), Clock.Now());
            await db.SaveChangesAsync();
            http.Response.Cookies.Append(ConnectCookie, key, new CookieOptions { HttpOnly = true, SameSite = SameSiteMode.Lax, Secure = http.Request.IsHttps, Path = ConnectPath, MaxAge = TimeSpan.FromMinutes(10) });
            return Results.LocalRedirect(ConnectPath);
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
            if (await Take(db, ConnectId(http)) is null || await db.Accounts.AnyAsync(a => a.ProviderId == "chithii" && a.AccountId == pending.Subject)) return Expired(http);
            await Join(db, user.Id, pending.OrganizationId, pending.Subject!, pending.Role!);
            await db.SaveChangesAsync();
            await tx.CommitAsync();
            http.Response.Cookies.Delete(ConnectCookie, new CookieOptions { Path = ConnectPath });
            return await Enter(http, db, caller, pending);
        }).RequireRateLimiting("credentials");

        void Signed(string path, Func<JsonNode, SeoDb, Task<IResult>> handle) => app.MapPost("/api/v1/integrations" + path, async (HttpContext http, SeoDb db, IConfiguration config) =>
        {
            http.Response.Headers.CacheControl = "no-store";
            if (ChithiiSetup.Secret(config) is not { } secret) return Problem(503, "INTEGRATION_NOT_CONFIGURED", "The connection with Chithii is not set up on this server.");
            if (await ReadSigned(http, secret) is not { } request) return Refuse();
            var now = Clock.Now();
            await using var tx = await db.Database.BeginTransactionAsync();
            // The same lock as signing up: a request counts once, and one team and one person are made once.
            await db.Database.ExecuteSqlRawAsync("select pg_advisory_xact_lock(7261)");
            var used = ChithiiUsed + request.Signature;
            if (await db.Verifications.AnyAsync(v => v.Identifier == used)) return Refuse();
            await db.Verifications.Where(v => v.Identifier.StartsWith("chithii-") && v.ExpiresAt < now).ExecuteDeleteAsync();
            Remember(db, used, "", now.AddSeconds(ChithiiMaxSkew * 3), now);
            var result = await handle(request.Body, db);
            await db.SaveChangesAsync();
            await tx.CommitAsync();
            return result;

            static IResult Refuse() => Problem(401, "UNAUTHORIZED", "The request could not be verified.");
        });
    }

    /// <summary>The body, when it was signed with the shared secret within the last five minutes: HMAC-SHA256 over "{unix seconds}.{raw body}".</summary>
    static async Task<(JsonNode Body, string Signature)?> ReadSigned(HttpContext http, string secret)
    {
        var stamp = http.Request.Headers["X-GetAssist-Timestamp"].ToString();
        var signature = http.Request.Headers["X-GetAssist-Signature"].ToString();
        if (!long.TryParse(stamp, NumberStyles.None, CultureInfo.InvariantCulture, out var at) || Math.Abs(DateTimeOffset.UtcNow.ToUnixTimeSeconds() - at) > ChithiiMaxSkew) return null;
        var buffer = new byte[ChithiiMaxBody + 1];
        var length = await http.Request.Body.ReadAtLeastAsync(buffer, buffer.Length, throwOnEndOfStream: false);
        if (length > ChithiiMaxBody) return null;
        var expected = Convert.ToHexStringLower(HMACSHA256.HashData(Encoding.UTF8.GetBytes(secret), (byte[])[.. Encoding.ASCII.GetBytes(stamp + "."), .. buffer.AsSpan(0, length)]));
        if (!CryptographicOperations.FixedTimeEquals(Encoding.UTF8.GetBytes(expected), Encoding.UTF8.GetBytes(signature))) return null;
        try { return JsonNode.Parse(buffer.AsSpan(0, length)) is JsonObject body ? (body, signature) : null; }
        catch (JsonException) { return null; }
    }

    static string? Field(JsonNode body, string name) => body[name].Text()?.Trim() is { Length: > 0 } text ? text : null;

    static IResult Problem(int status, string code, string message) => Results.Json(new { error = new { code, message } }, statusCode: status);

    static IResult Connected(ChithiiConnection c) =>
        Results.Json(new { workspaceId = c.OrganizationId, connectionId = c.Id, status = c.Paused ? "Disabled" : "Active", apiContractVersion = "v1" });

    static async Task<ChithiiConnection?> Find(JsonNode body, SeoDb db)
    {
        var (customer, project) = (Field(body, "hostCustomerId"), Field(body, "hostProjectId"));
        return await db.ChithiiConnections.FirstOrDefaultAsync(c => c.ProjectId == project && c.CustomerId == customer);
    }

    static async Task<IResult> Pause(JsonNode body, SeoDb db, bool paused)
    {
        if (await Find(body, db) is not { } connection) return Problem(404, "NOT_FOUND", "This project is not connected.");
        connection.Paused = paused;
        return Connected(connection);
    }

    /// <summary>Whether an account was made by this Chithii customer and is used nowhere else, so its own word is enough.</summary>
    static async Task<bool> OnlyFrom(SeoDb db, string userId, string customer) =>
        await db.Members.AnyAsync(m => m.UserId == userId)
        && !await db.Accounts.AnyAsync(a => a.UserId == userId && a.ProviderId != "chithii")
        && !await db.Members.AnyAsync(m => m.UserId == userId && !db.ChithiiConnections.Any(c => c.OrganizationId == m.OrganizationId && c.CustomerId == customer));

    static async Task Join(SeoDb db, string userId, string team, string subject, string role)
    {
        db.Accounts.Add(new() { Id = Guid.NewGuid().ToString(), AccountId = subject, ProviderId = "chithii", UserId = userId, CreatedAt = Clock.Now(), UpdatedAt = Clock.Now() });
        if (!await db.Members.AnyAsync(m => m.UserId == userId && m.OrganizationId == team))
            db.Members.Add(new Member { Id = Guid.NewGuid().ToString(), OrganizationId = team, UserId = userId, Role = role, CreatedAt = Clock.Now() });
    }

    static async Task<IResult> Enter(HttpContext http, SeoDb db, CallerService caller, Opening opening)
    {
        if (await db.Users.FindAsync(opening.UserId) is not { } user) return Expired(http);
        user.LastActiveOrganizationId = opening.OrganizationId;
        var current = await caller.CurrentSession(http);
        // Opening the app again does not need another session; somebody else's ends here.
        if (current?.UserId == user.Id)
        {
            current.ActiveOrganizationId = opening.OrganizationId;
            await db.SaveChangesAsync();
        }
        else
        {
            if (current is not null) await db.Sessions.Where(s => s.Id == current.Id).ExecuteDeleteAsync();
            await caller.SignIn(http, user);
        }
        return Results.LocalRedirect(opening.Path);
    }

    /// <summary>Reads a saved step and uses it up: of two tries at once, one gets it.</summary>
    static async Task<Opening?> Take(SeoDb db, string id)
    {
        var now = Clock.Now();
        var saved = await db.Verifications.Where(v => v.Identifier == id && v.ExpiresAt > now).Select(v => v.Value).FirstOrDefaultAsync();
        return saved is not null && await db.Verifications.Where(v => v.Identifier == id).ExecuteDeleteAsync() == 1 ? Json.Read<Opening>(saved) : null;
    }

    static void Remember(SeoDb db, string identifier, string value, DateTime until, DateTime now) =>
        db.Verifications.Add(new() { Id = Guid.NewGuid().ToString(), Identifier = identifier, Value = value, ExpiresAt = until, CreatedAt = now, UpdatedAt = now });

    static string ConnectId(HttpContext http) => ChithiiConnect + HashKey(http.Request.Cookies[ConnectCookie] ?? "");

    static async Task<Opening?> Pending(HttpContext http, SeoDb db)
    {
        var id = ConnectId(http);
        var now = Clock.Now();
        return await db.Verifications.Where(v => v.Identifier == id && v.ExpiresAt > now).Select(v => v.Value).FirstOrDefaultAsync() is { } saved ? Json.Read<Opening>(saved) : null;
    }

    static async Task<IResult> ConnectForm(HttpContext http, SeoDb db, Opening pending, string? problem)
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
