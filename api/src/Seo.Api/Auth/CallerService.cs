using System.Security.Cryptography;
using System.Text;
using Microsoft.EntityFrameworkCore;
using Seo.Api.Core;
using Seo.Api.Data;
using Seo.Api.Data.Entities;

namespace Seo.Api.Auth;

/// <summary>Sessions, organizations and project access: who a request is, and what it may open.</summary>
public class CallerService(SeoDb db, IConfiguration config, Integrations.SettingsStore settings)
{
    public const string Cookie = "seo_session";
    static readonly TimeSpan Lifetime = TimeSpan.FromDays(30);

    static string Hash(string token) => Convert.ToHexStringLower(SHA256.HashData(Encoding.UTF8.GetBytes(token)));

    public async Task<Session> SignIn(HttpContext http, User user)
    {
        var token = Convert.ToHexStringLower(RandomNumberGenerator.GetBytes(32));
        var session = new Session
        {
            Id = Guid.NewGuid().ToString(), UserId = user.Id, Token = Hash(token),
            CreatedAt = Clock.Now(), UpdatedAt = Clock.Now(), ExpiresAt = Clock.Now() + Lifetime,
            IpAddress = http.Connection.RemoteIpAddress?.ToString(), UserAgent = http.Request.Headers.UserAgent,
            ActiveOrganizationId = await PickOrganization(user, false),
        };
        db.Sessions.Add(session);
        await db.SaveChangesAsync();
        http.Response.Cookies.Append(Cookie, token, new CookieOptions
        {
            HttpOnly = true, SameSite = SameSiteMode.Lax, Secure = http.Request.IsHttps, Path = "/", MaxAge = Lifetime,
        });
        return session;
    }

    public async Task SignOut(HttpContext http)
    {
        if (http.Request.Cookies[Cookie] is { } token)
        {
            var hash = Hash(token);
            await db.Sessions.Where(s => s.Token == hash).ExecuteDeleteAsync();
        }
        http.Response.Cookies.Delete(Cookie);
    }

    public async Task<Session?> CurrentSession(HttpContext http)
    {
        if (http.Request.Cookies[Cookie] is not { } token) return null;
        var hash = Hash(token);
        var now = Clock.Now();
        return await db.Sessions.Include(s => s.User).FirstOrDefaultAsync(s => s.Token == hash && s.ExpiresAt > now);
    }

    public async Task<Ctx> Resolve(HttpContext http, string? projectId, bool projectRequired)
    {
        var session = await CurrentSession(http) ?? throw new AppError("UNAUTHENTICATED");
        // The session's organization is a hint that can outlive a membership; the member row decides.
        var role = await RoleIn(session.UserId, session.ActiveOrganizationId);
        if (role is null)
        {
            session.ActiveOrganizationId = await PickOrganization(session.User, true);
            await db.SaveChangesAsync();
            role = await RoleIn(session.UserId, session.ActiveOrganizationId) ?? throw new AppError("NO_TEAM");
        }
        var ctx = new Ctx(session.UserId, session.User.Email, session.ActiveOrganizationId!, role);
        if (string.IsNullOrEmpty(projectId))
            return projectRequired ? throw AppError.Invalid("projectId is required") : ctx;
        return ctx with { OpenProject = await AccessibleProject(ctx, projectId) ?? throw AppError.NotFound() };
    }

    public async Task<string?> RoleIn(string userId, string? organizationId) => organizationId is null ? null :
        await db.Members.Where(m => m.UserId == userId && m.OrganizationId == organizationId)
            .Select(m => m.Role).FirstOrDefaultAsync();

    /// <summary>The live projects a caller may open: all of them, or the ones picked for a limited member.</summary>
    public IQueryable<Project> AccessibleProjects(Ctx ctx)
    {
        var live = db.Projects.Where(p => p.OrganizationId == ctx.OrganizationId && p.ArchivedAt == null);
        return Permissions.Can(ctx.Role, Permissions.AllProjects) ? live
            : live.Where(p => p.Members.Any(m => m.UserId == ctx.UserId && m.OrganizationId == ctx.OrganizationId));
    }

    public Task<Project?> AccessibleProject(Ctx ctx, string projectId) =>
        AccessibleProjects(ctx).AsNoTracking().FirstOrDefaultAsync(p => p.Id == projectId);

    public Task<bool> HasPendingInvitation(string email)
    {
        var address = email.Trim().ToLowerInvariant();
        var now = Clock.Now();
        return db.Invitations.AnyAsync(i => i.Email.ToLower() == address && i.Status == "pending" && i.ExpiresAt > now);
    }

    /// <summary>
    /// Last used if still a member, else most recently joined. The very first person gets a new team, which runs the server.
    /// Anybody else gets a team of their own only while the server is open for sign-up, and only once they open the app:
    /// someone who came with an invitation joins that team first. It starts empty and with none of the server's keys.
    /// </summary>
    async Task<string?> PickOrganization(User user, bool opening)
    {
        if (await RoleIn(user.Id, user.LastActiveOrganizationId) is not null) return user.LastActiveOrganizationId;
        Task<string?> Newest() => db.Members.Where(m => m.UserId == user.Id).OrderByDescending(m => m.CreatedAt).Select(m => m.OrganizationId).FirstOrDefaultAsync();
        bool MayStart(bool first) => first || opening && Features.ServerSettings.OpenSignUp(config);
        if (await Newest() is { } newest) return newest;
        if (!MayStart(!await db.Organizations.AnyAsync())) return null;

        // A page asks several things at once, so only one of them may make the team.
        await using var tx = await db.Database.BeginTransactionAsync();
        await db.Database.ExecuteSqlRawAsync("select pg_advisory_xact_lock(7261)");
        if (await Newest() is { } made) return made;
        var first = !await db.Organizations.AnyAsync();
        if (!MayStart(first)) return null;
        var organization = new Organization
        {
            Id = Guid.NewGuid().ToString(), Name = $"{user.Name}'s organization", Slug = $"org-{user.Id}", CreatedAt = Clock.Now(),
        };
        // A person who left an earlier team of their own may start another.
        if (await db.Organizations.AnyAsync(o => o.Slug == organization.Slug)) organization.Slug = "org-" + organization.Id;
        db.Organizations.Add(organization);
        db.Members.Add(new Member
        {
            Id = Guid.NewGuid().ToString(), OrganizationId = organization.Id, UserId = user.Id, Role = "owner", CreatedAt = Clock.Now(),
        });
        await db.SaveChangesAsync();
        await tx.CommitAsync();
        if (first) await settings.Claim(organization.Id);
        return organization.Id;
    }
}
