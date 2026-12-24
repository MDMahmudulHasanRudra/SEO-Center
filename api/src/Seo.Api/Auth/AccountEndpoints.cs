using System.Net.Mail;
using System.Security.Cryptography;
using Hangfire;
using Microsoft.AspNetCore.Identity;
using Microsoft.EntityFrameworkCore;
using Seo.Api.Core;
using Seo.Api.Data;
using Seo.Api.Data.Entities;
using Seo.Api.Providers;

namespace Seo.Api.Auth;

/// <summary>One-time links sent by email. Only the hash of a token is stored.</summary>
public static class EmailTokens
{
    public const string Reset = "reset", Verify = "verify";

    public static async Task<string> Issue(SeoDb db, string kind, string userId, TimeSpan lifetime)
    {
        var token = Convert.ToHexStringLower(RandomNumberGenerator.GetBytes(32));
        var prefix = kind + ":";
        var now = Clock.Now();
        // A newer link replaces the older one.
        await db.Verifications.Where(v => v.Value == userId && v.Identifier.StartsWith(prefix)).ExecuteDeleteAsync();
        db.Verifications.Add(new() { Id = Guid.NewGuid().ToString(), Identifier = prefix + AuthEndpoints.HashKey(token), Value = userId, ExpiresAt = now + lifetime, CreatedAt = now, UpdatedAt = now });
        await db.SaveChangesAsync();
        return token;
    }

    /// <summary>The value behind a link, at most once: the statement that checks the expiry also removes the row.</summary>
    public static async Task<string?> Consume(SeoDb db, string kind, string? token)
    {
        var id = kind + ":" + AuthEndpoints.HashKey(token ?? "");
        var now = Clock.Now();
        return (await db.Database.SqlQuery<string>($"""delete from verification where identifier = {id} and expires_at > {now} returning value as "Value" """).ToListAsync()).FirstOrDefault();
    }
}

/// <summary>Mail about someone's own account. Runs as a job so asking for a link takes as long for a stranger as for a member.</summary>
[Service]
public class AccountMail(SeoDb db, Mailer mail, AppAddress address)
{
    [AutomaticRetry(Attempts = 2)]
    public async Task SendReset(string email)
    {
        var user = await db.Users.FirstOrDefaultAsync(u => u.Email == email);
        if (user is null || await address.For(user.Id) is not { } home) return;
        // One mail a minute per person, however many addresses ask.
        var recent = Clock.Now().AddMinutes(-1);
        if (await db.Verifications.AnyAsync(v => v.Value == user.Id && v.Identifier.StartsWith("reset:") && v.CreatedAt > recent)) return;
        var token = await EmailTokens.Issue(db, EmailTokens.Reset, user.Id, TimeSpan.FromHours(1));
        await mail.Send(user.Email, "Choose a new SEO Center password",
            $"<p>Someone, probably you, asked for a new password.</p><p><a href=\"{home}/reset-password?token={token}\">Choose a new password</a></p><p>The link works once, for one hour. If you didn't ask, ignore this email: nothing has changed.</p>");
    }
}

public static partial class AuthEndpoints
{
    record EmailBody(string? Email);
    record ResetBody(string? Token, string NewPassword);
    record ChangeBody(string? CurrentPassword, string NewPassword);

    /// <summary>People without a password prove who they are by having just signed in.</summary>
    public static bool SignedInRecently(Session session) => session.CreatedAt > Clock.Now().AddMinutes(-10);

    public static Task<Account?> PasswordAccount(SeoDb db, string userId) =>
        db.Accounts.FirstOrDefaultAsync(a => a.UserId == userId && a.ProviderId == "credential");

    public static bool PasswordMatches(User user, Account account, string? password) =>
        Hasher.VerifyHashedPassword(user, account.Password!, password ?? "") != PasswordVerificationResult.Failed;

    static Refused NoEmail() => Bad("SEO Center can't send email yet. Ask your administrator to connect email on the Integrations page, or to reset your password.", "EMAIL_NOT_CONFIGURED");

    static void MapAccount(RouteGroupBuilder auth, RouteGroupBuilder guarded)
    {
        guarded.MapPost("/request-password-reset", (EmailBody body, Mailer mail, IBackgroundJobClient jobs) =>
        {
            if (!mail.Configured) throw NoEmail();
            var email = body.Email?.Trim().ToLowerInvariant() ?? "";
            jobs.Enqueue<AccountMail>(m => m.SendReset(email));
            return Results.Ok(new { status = true });
        });

        guarded.MapPost("/reset-password", async (ResetBody body, SeoDb db) =>
        {
            // Checked first, so a password that is too short does not use up the link.
            CheckPassword(body.NewPassword);
            await using var tx = await db.Database.BeginTransactionAsync();
            var userId = await EmailTokens.Consume(db, EmailTokens.Reset, body.Token);
            var user = userId is null ? null : await db.Users.FindAsync(userId);
            if (user is null) throw Bad("This reset link is no longer valid. Request a new one.", "INVALID_TOKEN");
            await SetPassword(db, user, body.NewPassword);
            // Opening the link proved the address is theirs.
            user.EmailVerified = true;
            await db.SaveChangesAsync();
            await db.Sessions.Where(s => s.UserId == user.Id).ExecuteDeleteAsync();
            await tx.CommitAsync();
            return Results.Ok(new { status = true });
        });

        guarded.MapPost("/send-verification-email", async (HttpContext http, SeoDb db, CallerService caller, Mailer mail, AppAddress address) =>
        {
            var session = await Need(caller, http);
            if (session.User.EmailVerified) return Results.Ok(new { status = true });
            if (!mail.Configured) throw NoEmail();
            await address.Remember(http, session.UserId);
            var home = await address.For(session.UserId) ?? throw Bad("Open SEO Center from its normal address and try again.");
            var token = await EmailTokens.Issue(db, EmailTokens.Verify, session.UserId, TimeSpan.FromDays(1));
            try
            {
                await mail.Send(session.User.Email, "Confirm your email for SEO Center",
                    $"<p><a href=\"{home}/api/auth/verify-email?token={token}\">Confirm this email address</a></p><p>The link works once, for one day. Open it in the browser where you are signed in.</p>");
            }
            catch (Exception e) when (e is SmtpException or OperationCanceledException)
            {
                throw new Refused(502, "EMAIL_FAILED", "The mail server did not take the message. Ask your administrator to check the email settings.");
            }
            return Results.Ok(new { status = true });
        });

        // Only the signed-in owner of the account can use the link, so a mail scanner or a stranger can't confirm it.
        auth.MapGet("/verify-email", async (string? token, HttpContext http, SeoDb db, CallerService caller) =>
        {
            if (await caller.CurrentSession(http) is not { } session) return Results.LocalRedirect("/auth-error?error=sign_in_first");
            var id = EmailTokens.Verify + ":" + HashKey(token ?? "");
            var now = Clock.Now();
            if (await db.Verifications.Where(v => v.Identifier == id && v.Value == session.UserId && v.ExpiresAt > now).ExecuteDeleteAsync() == 0)
                return Results.LocalRedirect("/auth-error?error=link_expired");
            session.User.EmailVerified = true;
            await db.SaveChangesAsync();
            return Results.LocalRedirect("/settings");
        });

        guarded.MapPost("/change-password", async (ChangeBody body, HttpContext http, SeoDb db, CallerService caller) =>
        {
            var session = await Need(caller, http);
            CheckPassword(body.NewPassword);
            var account = await PasswordAccount(db, session.UserId);
            if (account is not null && !PasswordMatches(session.User, account, body.CurrentPassword))
                throw Bad("The current password is not right.", "INVALID_PASSWORD");
            if (account is null && !SignedInRecently(session))
                throw Forbidden("For your security, choose Sign in with Google again, then set the password.");
            await SetPassword(db, session.User, body.NewPassword);
            await db.SaveChangesAsync();
            await db.Sessions.Where(s => s.UserId == session.UserId && s.Id != session.Id).ExecuteDeleteAsync();
            await db.Verifications.Where(v => v.Value == session.UserId && v.Identifier.StartsWith("reset:")).ExecuteDeleteAsync();
            return Results.Ok(new { token = (string?)null, user = UserJson(session.User) });
        });

        auth.MapGet("/security", async (HttpContext http, SeoDb db, CallerService caller, Mailer mail, GoogleAuth google) =>
        {
            var session = await Need(caller, http);
            var providers = await db.Accounts.Where(a => a.UserId == session.UserId).Select(a => a.ProviderId).ToListAsync();
            var now = Clock.Now();
            var sessions = await db.Sessions.AsNoTracking().Where(s => s.UserId == session.UserId && s.ExpiresAt > now)
                .OrderByDescending(s => s.CreatedAt).ToListAsync();
            return new
            {
                session.User.Email, session.User.EmailVerified, hasPassword = providers.Contains("credential"), googleLinked = providers.Contains("google"),
                emailReady = mail.Configured, googleReady = google.Configured,
                sessions = sessions.Select(s => new { s.Id, s.UserAgent, s.IpAddress, s.CreatedAt, current = s.Id == session.Id }),
            };
        });

        auth.MapPost("/revoke-other-sessions", async (HttpContext http, SeoDb db, CallerService caller) =>
        {
            var session = await Need(caller, http);
            await db.Sessions.Where(s => s.UserId == session.UserId && s.Id != session.Id).ExecuteDeleteAsync();
            return new { status = true };
        });
    }
}
