using System.ComponentModel.DataAnnotations;
using Microsoft.EntityFrameworkCore;
using Npgsql;
using Seo.Api.Auth;
using Seo.Api.Core;
using Seo.Api.Data;
using Seo.Api.Data.Entities;

namespace Seo.Api.Features;

public class Projects(SeoDb db, CallerService caller, SiteAudit audits)
{
    public record ProjectScoped([Required, MinLength(1)] string ProjectId);
    public record ArchivedInput([Required, MinLength(1)] string ArchivedProjectId);
    public record SaveInput([Required] string Name, string? ProjectId, [MaxLength(120)] string? BrandName, [MaxLength(255)] string? Domain, int? LocationCode, string? LanguageCode);
    public record WebsiteInput([Required, MaxLength(255)] string Domain, [Required] int LocationCode, [Required] string LanguageCode);
    public record ProjectView(string Id, string Name, string? BrandName, string? Domain, int LocationCode, string LanguageCode, string CreatedAt);
    public record SavedProject(string Id, string Name, string? BrandName, string? Domain, int LocationCode, string LanguageCode, string CreatedAt, object? InitialAudit);

    static ProjectView View(Project p) => new(p.Id, p.Name, p.BrandName, p.Domain, p.LocationCode, p.LanguageCode, p.CreatedAt);
    static SavedProject Saved(Project p, object? audit) => new(p.Id, p.Name, p.BrandName, p.Domain, p.LocationCode, p.LanguageCode, p.CreatedAt, audit);

    [Rpc("projects/getProjects", Scope.User)]
    public async Task<List<ProjectView>> List(Ctx ctx)
    {
        var rows = await Newest(caller.AccessibleProjects(ctx));
        if (rows.Count > 0 || !Permissions.Can(ctx.Role, Permissions.AllProjects)) return rows;
        // The unique index lets one of several first requests win.
        await db.Database.ExecuteSqlAsync($"insert into projects (id, organization_id, name) values ({Guid.NewGuid().ToString()}, {ctx.OrganizationId}, 'Default') on conflict do nothing");
        return await Newest(caller.AccessibleProjects(ctx));
    }

    static async Task<List<ProjectView>> Newest(IQueryable<Project> projects) =>
        (await projects.AsNoTracking().OrderByDescending(p => p.CreatedAt).ThenByDescending(p => p.Id).ToListAsync()).Select(View).ToList();

    [Rpc("projects/createProject", Scope.User)]
    public async Task<SavedProject> Create(Ctx ctx, SaveInput input)
    {
        ctx.Require(Permissions.CreateProject);
        var market = Markets.ForSaving(input.LocationCode, input.LanguageCode);
        var project = new Project
        {
            Id = Guid.NewGuid().ToString(), OrganizationId = ctx.OrganizationId, Name = CleanName(input.Name), Domain = CleanDomain(input.Domain),
            LocationCode = market?.Location ?? 2840, LanguageCode = market?.Language ?? "en",
        };
        db.Projects.Add(project);
        await Save("A project named \"Default\" with no domain already exists. Pick a different name or add a domain.");
        return Saved(project, await audits.StartFirst(ctx, project));
    }

    [Rpc("projects/updateProject")]
    public async Task<SavedProject> Update(Ctx ctx, SaveInput input)
    {
        var market = Markets.ForSaving(input.LocationCode, input.LanguageCode);
        var project = await Tracked(ctx);
        project.Name = CleanName(input.Name);
        if (!string.IsNullOrWhiteSpace(input.BrandName)) project.BrandName = input.BrandName.Trim();
        project.Domain = CleanDomain(input.Domain);
        if (market is { } m) (project.LocationCode, project.LanguageCode) = m;
        await Save("A project named \"Default\" with no domain already exists. Pick a different name or add a domain.");
        return Saved(project, await audits.StartFirst(ctx, project));
    }

    [Rpc("projects/saveOnboardingWebsite")]
    public async Task<ProjectView> SaveOnboardingWebsite(Ctx ctx, WebsiteInput input)
    {
        var project = await SetWebsite(ctx, input);
        // Name the auto-created project after the site it now tracks.
        if (project.Name == "Default") project.Name = input.Domain.Trim();
        await db.SaveChangesAsync();
        return View(project);
    }

    async Task<Project> SetWebsite(Ctx ctx, WebsiteInput input)
    {
        var market = Markets.ForSaving(input.LocationCode, input.LanguageCode)!.Value;
        var project = await Tracked(ctx);
        project.Domain = CleanDomain(input.Domain) ?? throw AppError.Invalid("Enter a valid domain.");
        (project.LocationCode, project.LanguageCode) = market;
        return project;
    }

    [Rpc("projects/archiveProject")]
    public async Task<object> Archive(Ctx ctx)
    {
        ctx.Require(Permissions.DeleteProject);
        if (await db.Projects.CountAsync(p => p.OrganizationId == ctx.OrganizationId && p.ArchivedAt == null) <= 1)
            throw new AppError("CONFLICT", "You can't archive your only project.");
        (await Tracked(ctx)).ArchivedAt = Clock.NowIso();
        await db.SaveChangesAsync();
        return new { Success = true };
    }

    [Rpc("projects/getArchivedProjects", Scope.User)]
    public async Task<IEnumerable<ProjectView>> ListArchived(Ctx ctx) => !Permissions.Can(ctx.Role, Permissions.AllProjects) ? [] :
        (await Archived(ctx).OrderByDescending(p => p.ArchivedAt).ThenByDescending(p => p.Id).ToListAsync()).Select(View);

    [Rpc("projects/restoreProject", Scope.User)]
    public async Task<object> Restore(Ctx ctx, ArchivedInput input)
    {
        ctx.Require(Permissions.DeleteProject);
        var project = await Archived(ctx).FirstOrDefaultAsync(p => p.Id == input.ArchivedProjectId) ?? throw AppError.NotFound();
        project.ArchivedAt = null;
        await Save("An active project named \"Default\" with no domain already exists. Rename it first, then restore this one.");
        return new { Success = true };
    }

    [Rpc("projects/deleteArchivedProject", Scope.User)]
    public async Task<object> Delete(Ctx ctx, ArchivedInput input)
    {
        ctx.Require(Permissions.DeleteProject);
        var removed = await Archived(ctx).Where(p => p.Id == input.ArchivedProjectId).ExecuteDeleteAsync();
        return removed > 0 ? new { Success = true } : throw AppError.NotFound();
    }

    [Rpc("projects/getProjectAccess", Scope.User)]
    public async Task<ProjectView> Access(Ctx ctx, ProjectScoped input) =>
        View(await caller.AccessibleProject(ctx, input.ProjectId) ?? throw AppError.NotFound());

    [Rpc("projects/rememberLastProject")]
    public Task Remember(Ctx ctx) =>
        db.Users.Where(u => u.Id == ctx.UserId).ExecuteUpdateAsync(s => s.SetProperty(u => u.LastProjectId, ctx.ProjectId));

    IQueryable<Project> Archived(Ctx ctx) => db.Projects.Where(p => p.OrganizationId == ctx.OrganizationId && p.ArchivedAt != null);
    Task<Project> Tracked(Ctx ctx) => db.Projects.SingleAsync(p => p.Id == ctx.ProjectId && p.ArchivedAt == null);

    static string CleanName(string name) => name.Trim() is { Length: > 0 and <= 120 } clean ? clean : throw AppError.Invalid("Project name is required");
    static string? CleanDomain(string? domain) => string.IsNullOrWhiteSpace(domain) ? null : Targets.Domain(domain);

    async Task Save(string conflict)
    {
        try { await db.SaveChangesAsync(); }
        catch (DbUpdateException e) when (e.InnerException is PostgresException { SqlState: PostgresErrorCodes.UniqueViolation })
        {
            throw new AppError("CONFLICT", conflict);
        }
    }
}
