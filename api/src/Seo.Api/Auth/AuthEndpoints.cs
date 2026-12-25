using System.Text.Json;
using System.Text.Json.Nodes;
using System.Security.Cryptography;
using System.Text;
using Microsoft.AspNetCore.Identity;
using Microsoft.EntityFrameworkCore;
using Seo.Api.Core;
using Seo.Api.Data;
using Seo.Api.Data.Entities;
using Seo.Api.Providers;

namespace Seo.Api.Auth;

/// <summary>The account endpoints the UI's Better Auth client calls, with its paths and response shapes.</summary>
public static partial class AuthEndpoints
{
    static readonly PasswordHasher<User> Hasher = new();
    // Verified against when no account matches, so a wrong email takes as long as a wrong password.
    static readonly string DecoyHash = Hasher.HashPassword(new User(), Guid.NewGuid().ToString());

    record SignUpBody(string Email, string Password, string? Name);
    record SignInBody(string Email, string Password);

    class Refused(int status, string code, string message) : Exception(message)
    {
        public IResult Result => Results.Json(new { code, message = Message }, statusCode: status);
    }

    static Refused Bad(string message, string code = "BAD_REQUEST") => new(400, code, message);
    static Refused Forbidden(string message) => new(403, "FORBIDDEN", message);

    static object UserJson(User u) => new
    {
        u.Id, u.Name, u.Email, u.EmailVerified, u.Image, u.CreatedAt, u.UpdatedAt, u.AnalyticsOptedOut,
        u.TermsAcceptedVersion, u.TermsAcceptedAt, u.ProductUpdatesOptIn, u.ProductUpdatesChangedAt,
    };
    static object SessionJson(Session s) => new { s.Id, s.UserId, s.ExpiresAt, s.CreatedAt, s.UpdatedAt, s.ActiveOrganizationId };
    static object InvitationJson(Invitation i) => new { i.Id, i.OrganizationId, i.Email, i.Role, i.Status, i.ExpiresAt, i.CreatedAt, i.InviterId };
    static object MemberJson(Member m) => new { m.Id, m.OrganizationId, m.UserId, m.Role, m.CreatedAt };

    public static void MapAuth(this WebApplication app)
    {
        app.MapGet("/api/sign-up-status", async (SeoDb db, Mailer mail, GoogleAuth google, IConfiguration config) =>
            new { firstAccount = !await db.Users.AnyAsync(), open = Features.ServerSettings.OpenSignUp(config), chatGptSignIn = false, google = google.Configured, email = mail.Configured });
        app.MapGet("/api/privacy-region", () => new { optIn = false });

        var auth = app.MapGroup("/api/auth").AddEndpointFilter(async (context, next) =>
        {
            var request = context.HttpContext.Request;
            if (HttpMethods.IsPost(request.Method) && request.ContentLength > 0 && !request.HasJsonContentType())
                return Results.StatusCode(415);
            try { return await next(context); }
            catch (Refused e) { return e.Result; }
        });
        var guarded = auth.MapGroup("").RequireRateLimiting("credentials");

        guarded.MapPost("/sign-up/email", async (SignUpBody body, HttpContext http, SeoDb db, CallerService caller, IConfiguration config) =>
        {
            var email = body.Email.Trim().ToLowerInvariant();
            if (!new System.ComponentModel.DataAnnotations.EmailAddressAttribute().IsValid(email)) throw Bad("Invalid email", "INVALID_EMAIL");
            CheckPassword(body.Password);
            // The advisory lock makes "first visitor becomes the administrator" true for exactly one visitor.
            await using var tx = await db.Database.BeginTransactionAsync();
            await db.Database.ExecuteSqlRawAsync("select pg_advisory_xact_lock(7261)");
            if (!Features.ServerSettings.OpenSignUp(config) && await db.Users.AnyAsync() && !await caller.HasPendingInvitation(email))
                throw Forbidden("Registration is closed. Ask an administrator for an invitation.");
            if (await db.Users.AnyAsync(u => u.Email == email))
                throw new Refused(422, "USER_ALREADY_EXISTS_USE_ANOTHER_EMAIL", "User already exists. Use another email.");
            var name = string.IsNullOrWhiteSpace(body.Name) ? email.Split('@')[0] : body.Name.Trim();
            var user = new User { Id = Guid.NewGuid().ToString("N"), Email = email, Name = name, EmailVerified = false, CreatedAt = Clock.Now(), UpdatedAt = Clock.Now() };
            db.Users.Add(user);
            db.Accounts.Add(new Account
            {
                Id = Guid.NewGuid().ToString(), AccountId = user.Id, ProviderId = "credential", UserId = user.Id,
                Password = Hasher.HashPassword(user, body.Password), CreatedAt = Clock.Now(), UpdatedAt = Clock.Now(),
            });
            await db.SaveChangesAsync();
            await tx.CommitAsync();
            return Results.Ok(new { token = (string?)null, user = UserJson(user) });
        });

        guarded.MapPost("/sign-in/email", async (SignInBody body, HttpContext http, SeoDb db, CallerService caller) =>
        {
            var email = body.Email.Trim().ToLowerInvariant();
            var account = await db.Accounts.Include(a => a.User).FirstOrDefaultAsync(a => a.User.Email == email && a.ProviderId == "credential");
            var check = Hasher.VerifyHashedPassword(account?.User ?? new User(), account?.Password ?? DecoyHash, body.Password);
            if (account is null || check == PasswordVerificationResult.Failed)
                throw new Refused(401, "INVALID_EMAIL_OR_PASSWORD", "Invalid email or password");
            var session = await caller.SignIn(http, account.User);
            return Results.Ok(new { redirect = false, token = session.Id, user = UserJson(account.User) });
        });

        auth.MapPost("/sign-out", async (HttpContext http, CallerService caller) => { await caller.SignOut(http); return new { success = true }; });

        auth.MapGet("/get-session", async (HttpContext http, CallerService caller) =>
            await caller.CurrentSession(http) is { } s
                ? Results.Json(new { session = SessionJson(s), user = UserJson(s.User) })
                : Results.Text("null", "application/json"));

        auth.MapPost("/update-user", async (JsonObject body, HttpContext http, SeoDb db, CallerService caller) =>
        {
            var session = await Need(caller, http);
            if (body["name"]?.GetValue<string>() is { } name && name.Trim() is { Length: > 0 and <= 120 } trimmed) session.User.Name = trimmed;
            if (body["analyticsOptedOut"]?.GetValue<bool>() is { } optedOut) session.User.AnalyticsOptedOut = optedOut;
            session.User.UpdatedAt = Clock.Now();
            await db.SaveChangesAsync();
            return new { status = true };
        });

        MapAccount(auth, guarded);
        MapGoogle(auth, guarded);
        MapOrganization(auth);
        MapApiKeys(auth);
    }

    static async Task<Session> Need(CallerService caller, HttpContext http) =>
        await caller.CurrentSession(http) ?? throw new Refused(401, "UNAUTHORIZED", "Unauthorized");

    static void CheckPassword(string password)
    {
        if (password.Length < 8) throw Bad("Password too short", "PASSWORD_TOO_SHORT");
        if (password.Length > 128) throw Bad("Password too long", "PASSWORD_TOO_LONG");
    }

    /// <summary>Sets a password and ends every session: `dotnet run -- reset-password email new-password`.</summary>
    public static async Task ResetPassword(SeoDb db, string email, string password)
    {
        CheckPassword(password);
        var user = await db.Users.SingleAsync(u => u.Email == email.ToLower());
        await SetPassword(db, user, password);
        await db.SaveChangesAsync();
        await db.Sessions.Where(s => s.UserId == user.Id).ExecuteDeleteAsync();
    }

    // Accounts made through Google have no password yet; this gives them one.
    static async Task SetPassword(SeoDb db, User user, string password)
    {
        var account = await db.Accounts.FirstOrDefaultAsync(a => a.UserId == user.Id && a.ProviderId == "credential");
        if (account is null)
            db.Accounts.Add(account = new Account { Id = Guid.NewGuid().ToString(), AccountId = user.Id, ProviderId = "credential", UserId = user.Id, CreatedAt = Clock.Now() });
        account.Password = Hasher.HashPassword(user, password);
        account.UpdatedAt = Clock.Now();
    }

    record InvitationBody(string InvitationId);
    record RemoveBody(string MemberIdOrEmail, string? OrganizationId);
    record UpdateOrganizationBody(JsonObject Data, string? OrganizationId);

    static void MapOrganization(RouteGroupBuilder auth)
    {
        auth.MapGet("/organization/get-invitation", async (string id, HttpContext http, SeoDb db, CallerService caller) =>
        {
            var invitation = await OpenInvitation(id, http, db, caller);
            return new
            {
                invitation.Id, invitation.OrganizationId, invitation.Email, invitation.Role, invitation.Status, invitation.ExpiresAt,
                invitation.InviterId, organizationName = invitation.Organization.Name, organizationSlug = invitation.Organization.Slug,
                inviterEmail = invitation.Inviter.Email,
            };
        });

        auth.MapPost("/organization/accept-invitation", async (InvitationBody body, HttpContext http, SeoDb db, CallerService caller) =>
        {
            var invitation = await OpenInvitation(body.InvitationId, http, db, caller);
            var session = await Need(caller, http);
            if (await caller.RoleIn(session.UserId, invitation.OrganizationId) is not null)
                throw Bad("You are already a member of this organization.");
            var projects = await db.Invitations.Where(i => i.Id == invitation.Id).SelectMany(i => i.Projects).ToListAsync();
            var member = new Member
            {
                Id = Guid.NewGuid().ToString(), OrganizationId = invitation.OrganizationId, UserId = session.UserId,
                Role = invitation.Role ?? "member", CreatedAt = Clock.Now(), Projects = projects,
            };
            db.Members.Add(member);
            invitation.Status = "accepted";
            session.ActiveOrganizationId = invitation.OrganizationId;
            session.User.LastActiveOrganizationId = invitation.OrganizationId;
            await db.SaveChangesAsync();
            return Results.Ok(new { invitation = InvitationJson(invitation), member = MemberJson(member) });
        });

        auth.MapPost("/organization/reject-invitation", async (InvitationBody body, HttpContext http, SeoDb db, CallerService caller) =>
        {
            var invitation = await OpenInvitation(body.InvitationId, http, db, caller);
            invitation.Status = "rejected";
            await db.SaveChangesAsync();
            return Results.Ok(new { invitation = InvitationJson(invitation), member = (object?)null });
        });

        auth.MapPost("/organization/cancel-invitation", async (InvitationBody body, HttpContext http, SeoDb db, CallerService caller) =>
        {
            var session = await Need(caller, http);
            var invitation = await db.Invitations.FindAsync(body.InvitationId) ?? throw Bad("Invitation not found", "INVITATION_NOT_FOUND");
            await Demand(caller, session, invitation.OrganizationId, Permissions.CancelInvite);
            invitation.Status = "canceled";
            await db.SaveChangesAsync();
            return InvitationJson(invitation);
        });

        auth.MapPost("/organization/remove-member", async (RemoveBody body, HttpContext http, SeoDb db, CallerService caller) =>
        {
            var session = await Need(caller, http);
            var organizationId = body.OrganizationId ?? session.ActiveOrganizationId;
            await Demand(caller, session, organizationId, Permissions.RemoveMember);
            var member = await db.Members.Include(m => m.Projects).Include(m => m.User).FirstOrDefaultAsync(m =>
                m.OrganizationId == organizationId && (m.Id == body.MemberIdOrEmail || m.User.Email == body.MemberIdOrEmail))
                ?? throw Bad("Member not found", "MEMBER_NOT_FOUND");
            if (Permissions.Can(member.Role, Permissions.ManageBilling))
                throw Bad("You cannot leave the organization as the only owner", "YOU_CANNOT_LEAVE_THE_ORGANIZATION_AS_THE_ONLY_OWNER");
            // The organization stops using what a removed member connected.
            await db.GscConnections.Where(c => c.OrganizationId == organizationId && c.ConnectedByUserId == member.UserId).ExecuteDeleteAsync();
            await db.Ga4Connections.Where(c => c.OrganizationId == organizationId && c.ConnectedByUserId == member.UserId).ExecuteDeleteAsync();
            await db.AnalyticsKeyConnections.Where(c => c.OrganizationId == organizationId && c.ConnectedByUserId == member.UserId).ExecuteDeleteAsync();
            var removed = MemberJson(member);
            db.Members.Remove(member);
            await db.SaveChangesAsync();
            return Results.Ok(new { member = removed });
        });

        auth.MapPost("/organization/update", async (UpdateOrganizationBody body, HttpContext http, SeoDb db, CallerService caller) =>
        {
            var session = await Need(caller, http);
            var organizationId = body.OrganizationId ?? session.ActiveOrganizationId;
            await Demand(caller, session, organizationId, Permissions.UpdateOrganization);
            if (body.Data.ContainsKey("slug")) throw Bad("The workspace identifier cannot be changed.");
            var organization = await db.Organizations.SingleAsync(o => o.Id == organizationId);
            if (body.Data["name"]?.GetValue<string>().Trim() is { Length: > 0 and <= 120 } name) organization.Name = name;
            await db.SaveChangesAsync();
            return new { organization.Id, organization.Name, organization.Slug, organization.Logo, organization.CreatedAt };
        });
    }

    static async Task Demand(CallerService caller, Session session, string? organizationId, string permission)
    {
        var role = await caller.RoleIn(session.UserId, organizationId);
        if (role is null || !Permissions.Can(role, permission)) throw Forbidden("You are not allowed to do this in this organization.");
    }

    // An invitation opens only for the signed-in address it names.
    static async Task<Invitation> OpenInvitation(string id, HttpContext http, SeoDb db, CallerService caller)
    {
        var session = await Need(caller, http);
        var invitation = await db.Invitations.Include(i => i.Organization).Include(i => i.Inviter).FirstOrDefaultAsync(i => i.Id == id);
        if (invitation is null || invitation.Status != "pending" || invitation.ExpiresAt < Clock.Now())
            throw Bad("Invitation not found", "INVITATION_NOT_FOUND");
        if (!string.Equals(invitation.Email, session.User.Email, StringComparison.OrdinalIgnoreCase))
            throw new Refused(403, "YOU_ARE_NOT_THE_RECIPIENT_OF_THE_INVITATION", "You are not the recipient of the invitation");
        return invitation;
    }

    record CreateKeyBody(string? Name, long? ExpiresIn);
    record DeleteKeyBody(string KeyId);

    public static string HashKey(string key) => Convert.ToHexStringLower(SHA256.HashData(Encoding.UTF8.GetBytes(key)));

    static object KeyJson(Apikey k) => new
    {
        k.Id, k.Name, k.Start, k.Prefix, k.ReferenceId, k.ConfigId, k.Enabled, k.ExpiresAt, k.CreatedAt, k.UpdatedAt, k.LastRequest,
        metadata = Json.Read<JsonElement?>(k.Metadata),
    };

    static void MapApiKeys(RouteGroupBuilder auth)
    {
        auth.MapPost("/api-key/create", async (CreateKeyBody body, HttpContext http, SeoDb db, CallerService caller) =>
        {
            var session = await Need(caller, http);
            if (await caller.RoleIn(session.UserId, session.ActiveOrganizationId) is null)
                throw Forbidden("Select an organization before creating an API key.");
            var key = "oseo_" + Convert.ToHexStringLower(RandomNumberGenerator.GetBytes(32));
            var row = new Apikey
            {
                Id = Guid.NewGuid().ToString(), ConfigId = "default", Name = body.Name, Prefix = "oseo_", Start = key[..10], Key = HashKey(key),
                ReferenceId = session.UserId, Enabled = true, CreatedAt = Clock.Now(), UpdatedAt = Clock.Now(),
                ExpiresAt = body.ExpiresIn is { } seconds ? Clock.Now().AddSeconds(seconds) : null,
                // The key works in the organization it was made in, for its lifetime.
                Metadata = Json.Write(new { organizationId = session.ActiveOrganizationId }),
            };
            db.Apikeys.Add(row);
            await db.SaveChangesAsync();
            var json = JsonSerializer.SerializeToNode(KeyJson(row), Json.Options)!;
            json["key"] = key;
            return Results.Json(json);
        });
        auth.MapGet("/api-key/list", async (HttpContext http, SeoDb db, CallerService caller) =>
        {
            var session = await Need(caller, http);
            var keys = await db.Apikeys.Where(k => k.ReferenceId == session.UserId).OrderByDescending(k => k.CreatedAt).ToListAsync();
            return new { apiKeys = keys.Select(KeyJson), total = keys.Count };
        });
        auth.MapPost("/api-key/delete", async (DeleteKeyBody body, HttpContext http, SeoDb db, CallerService caller) =>
        {
            var session = await Need(caller, http);
            var removed = await db.Apikeys.Where(k => k.Id == body.KeyId && k.ReferenceId == session.UserId).ExecuteDeleteAsync();
            return removed > 0 ? Results.Ok(new { success = true }) : throw new Refused(404, "KEY_NOT_FOUND", "API Key not found");
        });
    }
}
