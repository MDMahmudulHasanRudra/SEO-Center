using System.ComponentModel.DataAnnotations;
using System.Net;
using System.Net.Mail;
using Microsoft.EntityFrameworkCore;
using Seo.Api.Auth;
using Seo.Api.Core;
using Seo.Api.Data;
using Seo.Api.Data.Entities;

namespace Seo.Api.Features;

public class Team(SeoDb db, CallerService caller, Mailer mail, AppAddress address, ILogger<Team> log)
{
    public record OrganizationInput([Required, MinLength(1)] string OrganizationId);
    public record ProjectInput([Required, MinLength(1)] string ProjectId);
    public record InviteInput([Required, EmailAddress] string Email, [MinLength(1)] string[]? ProjectIds);
    public record AccessInput([Required] string MemberId, [MinLength(1)] string[]? ProjectIds);
    public record MemberInput([Required] string MemberId);

    [Rpc("organization/getOrganizationContext", Scope.User)]
    public async Task<object> GetContext(Ctx ctx)
    {
        var memberships = await db.Members.Where(m => m.UserId == ctx.UserId).OrderBy(m => m.CreatedAt)
            .Select(m => new { m.OrganizationId, OrganizationName = m.Organization.Name, m.Role }).ToListAsync();
        return new
        {
            ctx.OrganizationId,
            OrganizationName = memberships.FirstOrDefault(m => m.OrganizationId == ctx.OrganizationId)?.OrganizationName ?? "Organization",
            ctx.Role, Organizations = memberships,
        };
    }

    [Rpc("organization/getTeam", Scope.User)]
    public async Task<object> GetTeam(Ctx ctx)
    {
        // Invitee addresses and picked projects show only to people who manage the team.
        var manages = Permissions.Can(ctx.Role, Permissions.Invite);
        string[]? Picks(string role, IEnumerable<string> ids) =>
            !manages || Permissions.Can(role, Permissions.AllProjects) ? null : ids.ToArray();
        var members = await db.Members.Where(m => m.OrganizationId == ctx.OrganizationId).OrderBy(m => m.CreatedAt)
            .Select(m => new { m.Id, m.OrganizationId, m.UserId, m.Role, m.CreatedAt, User = new { m.User.Id, m.User.Name, m.User.Email, m.User.Image }, Picks = m.Projects.Select(p => p.Id).ToList() })
            .ToListAsync();
        var now = Clock.Now();
        var invitations = !manages ? [] : await db.Invitations.Where(i => i.OrganizationId == ctx.OrganizationId && i.Status == "pending" && i.ExpiresAt > now)
            .Select(i => new { i.Id, i.OrganizationId, i.Email, i.Role, i.Status, i.ExpiresAt, i.CreatedAt, i.InviterId, Picks = i.Projects.Select(p => p.Id).ToList() })
            .ToListAsync();
        return new
        {
            Members = members.Select(m => new { m.Id, m.OrganizationId, m.UserId, m.Role, m.CreatedAt, m.User, ProjectIds = Picks(m.Role, m.Picks) }),
            PendingInvitations = invitations.Select(i => new { i.Id, i.OrganizationId, i.Email, i.Role, i.Status, i.ExpiresAt, i.CreatedAt, i.InviterId, ProjectIds = Picks(i.Role ?? "member", i.Picks) }),
        };
    }

    [Rpc("organization/switchOrganization", Scope.User)]
    public async Task<object> Switch(Ctx ctx, OrganizationInput input, HttpContext http)
    {
        await Activate(ctx, input.OrganizationId, http);
        return new { input.OrganizationId };
    }

    [Rpc("organization/switchToProjectOrganization", Scope.User)]
    public async Task<object> SwitchToProject(Ctx ctx, ProjectInput input, HttpContext http)
    {
        var organizationId = await db.Projects.Where(p => p.Id == input.ProjectId && p.ArchivedAt == null).Select(p => p.OrganizationId).FirstOrDefaultAsync();
        var role = await caller.RoleIn(ctx.UserId, organizationId);
        // Only when the project opens there, or the page would reload into the same refusal.
        if (role is null || await caller.AccessibleProject(ctx with { OrganizationId = organizationId!, Role = role }, input.ProjectId) is null)
            throw AppError.NotFound();
        await Activate(ctx, organizationId!, http);
        return new { OrganizationId = organizationId };
    }

    async Task Activate(Ctx ctx, string organizationId, HttpContext http)
    {
        if (await caller.RoleIn(ctx.UserId, organizationId) is null) throw AppError.NotFound();
        var session = await caller.CurrentSession(http) ?? throw new AppError("UNAUTHENTICATED");
        session.ActiveOrganizationId = organizationId;
        session.User.LastActiveOrganizationId = organizationId;
        await db.SaveChangesAsync();
    }

    [Rpc("organization/sendTeamInvitation", Scope.User)]
    public async Task<object> Invite(Ctx ctx, InviteInput input, HttpContext http)
    {
        ctx.Require(Permissions.Invite);
        var (role, projects) = await ResolveAccess(ctx, input.ProjectIds);
        var email = input.Email.Trim().ToLowerInvariant();
        if (await db.Members.AnyAsync(m => m.OrganizationId == ctx.OrganizationId && m.User.Email == email)) throw new AppError("CONFLICT");
        // A new link each time: an older one must not come back with a later expiry or its old role.
        await db.Invitations.Where(i => i.OrganizationId == ctx.OrganizationId && i.Email == email && i.Status == "pending")
            .ExecuteUpdateAsync(s => s.SetProperty(i => i.Status, "canceled"));
        var now = Clock.Now();
        var yesterday = now.AddDays(-1);
        // The second limit keeps "Resend" from becoming a way to fill someone's inbox.
        if (await db.Invitations.CountAsync(i => i.OrganizationId == ctx.OrganizationId && i.Status == "pending" && i.ExpiresAt > now) >= 20
            || await db.Invitations.CountAsync(i => i.OrganizationId == ctx.OrganizationId && i.CreatedAt > yesterday) >= 50)
            throw new AppError("RATE_LIMITED");
        var invitation = new Invitation
        {
            Id = Guid.NewGuid().ToString(), OrganizationId = ctx.OrganizationId, Email = email, Role = role, Status = "pending",
            CreatedAt = now, ExpiresAt = now.AddDays(7), InviterId = ctx.UserId, Projects = projects,
        };
        db.Invitations.Add(invitation);
        await db.SaveChangesAsync();
        var home = await address.For(ctx.UserId) ?? $"{http.Request.Scheme}://{http.Request.Host}";
        var url = $"{home}/accept-invitation/{invitation.Id}";
        // When it was not emailed, the inviter passes the link on.
        return new { InvitationId = invitation.Id, InviteUrl = url, EmailSent = await SendInvitation(ctx, email, url) };
    }

    async Task<bool> SendInvitation(Ctx ctx, string email, string url)
    {
        if (!mail.Configured) return false;
        var team = await db.Organizations.Where(o => o.Id == ctx.OrganizationId).Select(o => o.Name).SingleAsync();
        try
        {
            await mail.Send(email, $"Join {team.ReplaceLineEndings(" ")} on SEO Center",
                $"<p>{WebUtility.HtmlEncode(ctx.UserEmail)} invited you to {WebUtility.HtmlEncode(team)} on SEO Center.</p><p><a href=\"{url}\">Accept the invitation</a></p><p>Sign up with this email address, {WebUtility.HtmlEncode(email)}. The link works for 7 days. If you don't know the sender, ignore this email.</p>");
            return true;
        }
        catch (Exception e) when (e is SmtpException or FormatException or OperationCanceledException)
        {
            log.LogWarning(e, "An invitation email was not sent");
            return false;
        }
    }

    [Rpc("organization/setMemberAccess", Scope.User)]
    public async Task<object> SetAccess(Ctx ctx, AccessInput input)
    {
        ctx.Require(Permissions.UpdateMember);
        var member = await db.Members.Include(m => m.Projects).FirstOrDefaultAsync(m => m.Id == input.MemberId && m.OrganizationId == ctx.OrganizationId)
            ?? throw AppError.NotFound();
        if (member.UserId == ctx.UserId || Permissions.Can(member.Role, Permissions.ManageBilling)) throw new AppError("FORBIDDEN");
        (member.Role, var projects) = await ResolveAccess(ctx, input.ProjectIds);
        member.Projects.Clear();
        foreach (var project in projects) member.Projects.Add(project);
        await db.SaveChangesAsync();
        return new { input.MemberId };
    }

    [Rpc("organization/transferOwnership", Scope.User)]
    public async Task<object> Transfer(Ctx ctx, MemberInput input)
    {
        ctx.Require(Permissions.ManageBilling);
        await using var tx = await db.Database.BeginTransactionAsync();
        // Locked, so two transfers at once can't leave two owners or none.
        var members = await db.Members.FromSql($"select * from member where organization_id = {ctx.OrganizationId} for update").ToListAsync();
        var next = members.FirstOrDefault(m => m.Id == input.MemberId) ?? throw AppError.NotFound();
        var current = members.FirstOrDefault(m => m.UserId == ctx.UserId && m.Role == "owner") ?? throw new AppError("CONFLICT");
        if (next == current) throw AppError.Invalid("You already own this organization.");
        (next.Role, current.Role) = ("owner", "admin");
        await db.SaveChangesAsync();
        await tx.CommitAsync();
        return new { input.MemberId };
    }

    // No list means every project (an admin); a list means a member limited to it.
    async Task<(string Role, List<Project> Projects)> ResolveAccess(Ctx ctx, string[]? projectIds)
    {
        if (projectIds is null) return ("admin", []);
        var ids = projectIds.Distinct().ToArray();
        var projects = await db.Projects.Where(p => p.OrganizationId == ctx.OrganizationId && ids.Contains(p.Id)).ToListAsync();
        return projects.Count == ids.Length ? ("member", projects) : throw AppError.Invalid("Pick projects from this organization.");
    }
}
