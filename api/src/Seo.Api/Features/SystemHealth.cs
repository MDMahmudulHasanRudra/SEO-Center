using System.ComponentModel.DataAnnotations;
using System.Reflection;
using Hangfire;
using Hangfire.Storage;
using Microsoft.EntityFrameworkCore;
using Seo.Api.Auth;
using Seo.Api.Core;
using Seo.Api.Data;
using Seo.Api.Jobs;

namespace Seo.Api.Features;

/// <summary>For workspace admins: what failed lately, whether the schedules run, and how much room is left.</summary>
[Service]
public class SystemHealth(SeoDb db, JobStorage storage, IBackgroundJobClient jobs, IServiceProvider services, Integrations.SettingsStore store)
{
    public record Failure(string Kind, string Id, string Label, string? Project, string At, string Reason, bool CanRetry, bool Paid);
    public record Scheduled(string Name, string? LastRunAt, string? NextRunAt, bool Failed);
    public record RetryInput([Required, MaxLength(20)] string Kind, [Required, MaxLength(100)] string Id);

    const int Days = 7;
    static readonly Dictionary<string, string> Names = new()
    {
        ["rank-checks"] = "Start due rank checks", ["site-audits"] = "Start due website checks", ["ai-visibility"] = "Start due AI checks",
        ["local-rank-checks"] = "Start due map checks", ["ai-visibility-cleanup"] = "Remove old AI answers", ["export-cleanup"] = "Remove old downloads",
        ["weekly-report"] = "Weekly report", ["notification-cleanup"] = "Remove old notifications", ["search-alerts"] = "Search traffic alerts",
        ["google-cleanup"] = "Remove unused Google sign-ins", ["cache-cleanup"] = "Remove old temporary data", ["alertsender.deleteold"] = "Remove old alert history",
        ["sitemonitor.run"] = "Website uptime check", ["searchconsoleranks.daily"] = "Read Search Console positions", ["integrationspage.checkall"] = "Test connected services",
        ["stuckjobs.sweep"] = "Close stuck work", ["stuckjobs.deleteoldfailures"] = "Remove old failure records",
    };

    [Rpc("system/health", Scope.User)]
    public async Task<object> Get(Ctx ctx)
    {
        ctx.Require(Permissions.ManageIntegrations);
        // The server itself is the business of the team that runs it; other teams see only their own work.
        if (!store.RunsServer(ctx.OrganizationId)) return new { Server = (object?)null, Failed = await Failures(ctx) };
        var size = (await db.Database.SqlQuery<long>($"select pg_database_size(current_database()) as \"Value\"").ToListAsync())[0];
        var disk = new DriveInfo(Path.GetPathRoot(AppContext.BaseDirectory)!);
        using var connection = storage.GetConnection();
        var schedules = connection.GetRecurringJobs().Select(j => new Scheduled(Names.GetValueOrDefault(j.Id, j.Id),
            j.LastExecution is { } last ? Clock.Iso(last) : null, j.NextExecution is { } next ? Clock.Iso(next) : null,
            j.LastJobState == "Failed" || j.Error != null)).OrderBy(t => t.Name).ToList();
        var version = typeof(SystemHealth).Assembly.GetCustomAttribute<AssemblyInformationalVersionAttribute>()?.InformationalVersion.Split('+')[0] ?? "unknown";
        return new { Server = (object?)new { Version = version, DatabaseBytes = size, DiskFreeBytes = disk.AvailableFreeSpace, DiskTotalBytes = disk.TotalSize, Schedules = schedules }, Failed = await Failures(ctx) };
    }

    /// <summary>Only this workspace's work, newest first. Reasons are plain sentences the app wrote itself.</summary>
    async Task<List<Failure>> Failures(Ctx ctx)
    {
        var since = DateTime.UtcNow.AddDays(-Days);
        var from = Clock.Iso(since);
        var org = ctx.OrganizationId;
        var list = new List<Failure>();
        list.AddRange((await db.Audits.Where(a => a.Project.OrganizationId == org && a.Project.ArchivedAt == null && a.Status == "failed" && a.StartedAt.CompareTo(from) >= 0)
                .Select(a => new { a.Id, a.StartUrl, a.Project.Name, a.StartedAt, a.ErrorCode }).Take(50).ToListAsync())
            .Select(a => new Failure("audit", a.Id, $"Website check of {a.StartUrl}", a.Name, a.StartedAt, a.ErrorCode == "interrupted" ? StuckJobs.Reason : "The website check stopped with an error.", true, false)));
        list.AddRange((await db.RankCheckRuns.Where(r => r.Config.Project.OrganizationId == org && r.Config.Project.ArchivedAt == null && r.Status == "failed" && r.StartedAt.CompareTo(from) >= 0)
                .Select(r => new { r.Id, r.Config.Domain, r.Config.Project.Name, r.StartedAt, r.ErrorMessage }).Take(50).ToListAsync())
            .Select(r => new Failure("rank", r.Id, $"Rank check of {r.Domain}", r.Name, r.StartedAt, r.ErrorMessage ?? "The rank check did not finish.", true, true)));
        list.AddRange((await db.AiRuns.Where(r => r.Project.OrganizationId == org && r.Project.ArchivedAt == null && r.Status == "failed" && r.CreatedAt.CompareTo(from) >= 0)
                .Select(r => new { r.Id, r.Project.Name, r.CreatedAt }).Take(50).ToListAsync())
            .Select(r => new Failure("ai", r.Id, "AI visibility check", r.Name, r.CreatedAt, "No answers could be collected.", true, true)));
        list.AddRange((await db.LocalRankChecks.Where(c => c.Project.OrganizationId == org && c.Project.ArchivedAt == null && c.Status == "failed" && c.CreatedAt.CompareTo(from) >= 0)
                .Select(c => new { c.Id, c.Project.Name, c.CreatedAt, c.Error }).Take(50).ToListAsync())
            .Select(c => new Failure("local", c.Id, "Map rank check", c.Name, c.CreatedAt, c.Error ?? "The check did not finish.", true, true)));
        var speed = await db.Database.SqlQuery<SpeedRow>($"""
            select s.id as "Id", s.url as "Url", p.name as "Name", s.created_at as "At", s.error as "Error" from speed_runs s join projects p on p.id = s.project_id
            where p.organization_id = {org} and p.archived_at is null and s.status = 'failed' and s.created_at >= {since} order by s.created_at desc limit 50
            """).ToListAsync();
        list.AddRange(speed.Select(s => new Failure("speed", s.Id, $"Speed test of {s.Url}", s.Name, Clock.Iso(s.At), s.Error ?? "The test could not run.", true, false)));
        if (store.RunsServer(org)) list.AddRange(BackgroundFailures(since).Select(f => new Failure("task", f.Id, $"Background task: {f.Name}", null, Clock.Iso(f.At), "It stopped with an error. The server log has the details.", true, false)));
        return list.OrderByDescending(f => f.At, StringComparer.Ordinal).ToList();
    }
    record SpeedRow(string Id, string Url, string Name, DateTime At, string? Error);

    // Only upkeep tasks, which take no arguments: the others carry ids that may belong to another workspace.
    IEnumerable<(string Id, string Name, DateTime At)> BackgroundFailures(DateTime since)
    {
        foreach (var (id, job) in storage.GetMonitoringApi().FailedJobs(0, 200))
            if (job.FailedAt >= since && job.Job is { Args.Count: 0 } work)
                yield return (id, Names.GetValueOrDefault($"{work.Type.Name}.{work.Method.Name}".ToLowerInvariant(), $"{work.Type.Name} {work.Method.Name}"), job.FailedAt.Value);
    }

    T Make<T>() => ActivatorUtilities.GetServiceOrCreateInstance<T>(services);

    /// <summary>Starts the same work again. Paid kinds cost again, which the page says before asking.</summary>
    [Rpc("system/retry", Scope.User)]
    public async Task<object> Retry(Ctx ctx, RetryInput input)
    {
        ctx.Require(Permissions.ManageIntegrations);
        var item = (await Failures(ctx)).FirstOrDefault(f => f.Kind == input.Kind && f.Id == input.Id) ?? throw AppError.NotFound();
        var id = item.Id;
        switch (item.Kind)
        {
            case "task": jobs.Requeue(id); break;
            case "audit":
                var audit = await db.Audits.AsNoTracking().SingleAsync(a => a.Id == id);
                var config = Json.Read<AuditConfig>(audit.Config)!;
                await Make<SiteAudit>().Begin(audit.ProjectId, ctx.UserId, new(audit.StartUrl, config.PathPrefix is null ? "domain" : "subfolder", config.MaxPages, config.LighthouseStrategy, config.RenderJavaScript, config.ExcludePaths));
                break;
            case "rank":
                var tracker = await db.RankCheckRuns.Where(r => r.Id == id).Select(r => r.Config).SingleAsync();
                var count = await db.RankTrackingKeywords.CountAsync(k => k.ConfigId == tracker.Id);
                if (count == 0) throw AppError.Invalid("This tracker has no keywords any more. Add keywords first.");
                await Make<RankCheckJob>().Begin(tracker, count, null);
                break;
            case "ai":
                var projectId = await db.AiRuns.Where(r => r.Id == id).Select(r => r.ProjectId).SingleAsync();
                var tracking = Make<AiVisibility>();
                var saved = await tracking.Load(projectId) ?? throw AppError.Invalid("AI tracking is no longer set up for this project.");
                await tracking.Start(await db.Projects.AsNoTracking().SingleAsync(p => p.Id == projectId), saved, "manual");
                break;
            case "local":
                var trackerId = await db.LocalRankChecks.Where(c => c.Id == id).Select(c => c.TrackerId).SingleAsync();
                var local = await db.LocalRankTrackers.AsNoTracking().SingleAsync(t => t.Id == trackerId);
                var keywords = await db.LocalRankKeywords.AsNoTracking().Where(k => k.TrackerId == trackerId && k.ArchivedAt == null).ToListAsync();
                if (keywords.Count == 0) throw AppError.Invalid("This map tracker has no keywords any more. Add keywords first.");
                await Make<LocalRankJob>().Begin(local, keywords, "manual");
                break;
            case "speed":
                var run = (await db.Database.SqlQuery<SpeedTarget>($"select project_id as \"ProjectId\", url as \"Url\" from speed_runs where id = {id}").ToListAsync())[0];
                var project = await db.Projects.AsNoTracking().SingleAsync(p => p.Id == run.ProjectId);
                await Make<Speed>().Run(ctx with { OpenProject = project }, new(run.Url));
                break;
        }
        return new { Ok = true };
    }
    record SpeedTarget(string ProjectId, string Url);
}
