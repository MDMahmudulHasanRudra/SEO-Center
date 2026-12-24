using Hangfire;
using Microsoft.EntityFrameworkCore;
using Seo.Api.Core;
using Seo.Api.Data;

namespace Seo.Api.Jobs;

/// <summary>
/// Closes work that says it is running although no background job is left to do it (lost between saving and queueing,
/// or given up), and removes failed job records nobody can use any more.
/// </summary>
[Service]
public class StuckJobs(SeoDb db, Cache cache, JobStorage storage, IBackgroundJobClient jobs, IServiceProvider services, ILogger<StuckJobs> log)
{
    public const string Reason = "It stopped part way, for example because the server restarted. Start it again.";
    public static readonly TimeSpan Grace = TimeSpan.FromMinutes(10), KeepFailed = TimeSpan.FromDays(30);

    [Every("*/5 * * * *"), DisableConcurrentExecution(10)]
    public async Task Sweep()
    {
        var now = Clock.NowIso();
        var old = Clock.Iso(DateTime.UtcNow - Grace);
        // A queued, waiting or running job carries the id of its item among its arguments.
        var audits = await db.Database.SqlQuery<string>($"""
            select a.id as "Value" from audits a where a.status = 'running' and a.started_at < {old}
              and not exists (select 1 from hangfire.job j where j.statename in ('Enqueued', 'Scheduled', 'Processing', 'Awaiting') and strpos(j.arguments::text, a.id) > 0)
            """).ToListAsync();
        foreach (var id in audits)
        {
            await db.Audits.Where(a => a.Id == id && a.Status == "running").ExecuteUpdateAsync(s => s.SetProperty(a => a.Status, "failed").SetProperty(a => a.ErrorCode, "interrupted")
                .SetProperty(a => a.ErrorDetail, Reason).SetProperty(a => a.FailedPhase, a => a.CurrentPhase).SetProperty(a => a.CompletedAt, now));
            await db.Database.ExecuteSqlAsync($"delete from audit_frontier where audit_id = {id}");
            await db.Database.ExecuteSqlAsync($"delete from audit_links where audit_id = {id}");
            await cache.Remove(SiteAuditJob.ProgressKey(id));
        }

        var ranks = await db.Database.SqlQuery<string>($"""
            select r.id as "Value" from rank_check_runs r where r.status in ('pending', 'running') and r.started_at < {old}
              and not exists (select 1 from hangfire.job j where j.statename in ('Enqueued', 'Scheduled', 'Processing', 'Awaiting') and strpos(j.arguments::text, r.id) > 0)
            """).ToListAsync();
        await db.RankCheckRuns.Where(r => ranks.Contains(r.Id) && (r.Status == "pending" || r.Status == "running"))
            .ExecuteUpdateAsync(s => s.SetProperty(r => r.Status, "failed").SetProperty(r => r.ErrorMessage, Reason).SetProperty(r => r.CompletedAt, now));

        var answers = await db.Database.SqlQuery<string>($"""
            select r.id as "Value" from ai_runs r where r.status in ('queued', 'running') and r.created_at < {old}
              and not exists (select 1 from hangfire.job j where j.statename in ('Enqueued', 'Scheduled', 'Processing', 'Awaiting') and strpos(j.arguments::text, r.id) > 0)
            """).ToListAsync();
        foreach (var id in answers)
        {
            await db.AiObservations.Where(o => o.RunId == id && o.Status == "pending").ExecuteUpdateAsync(s => s.SetProperty(o => o.Status, "failed").SetProperty(o => o.Error, "INTERNAL_ERROR"));
            // Answers already saved stay: the run is then partial, not lost.
            var status = await db.AiObservations.AnyAsync(o => o.RunId == id && o.Status == "completed") ? "partial" : "failed";
            await db.AiRuns.Where(r => r.Id == id).ExecuteUpdateAsync(s => s.SetProperty(r => r.Status, status).SetProperty(r => r.CompletedAt, now));
        }

        var local = await db.Database.SqlQuery<string>($"""
            select c.id as "Value" from local_rank_checks c where c.status in ('queued', 'running') and c.created_at < {old}
              and not exists (select 1 from hangfire.job j where j.statename in ('Enqueued', 'Scheduled', 'Processing', 'Awaiting') and strpos(j.arguments::text, c.id) > 0)
            """).ToListAsync();
        foreach (var id in local) await ActivatorUtilities.CreateInstance<LocalRankJob>(services).Abandon(id);

        await db.Database.ExecuteSqlAsync($"""
            update speed_runs s set status = 'failed', error = {Reason} where s.status = 'running' and s.created_at < now() - interval '15 minutes'
              and not exists (select 1 from hangfire.job j where j.statename in ('Enqueued', 'Scheduled', 'Processing', 'Awaiting') and strpos(j.arguments::text, s.id) > 0)
            """);
        // Claimed rows of a mail or message that was never finished. Not sent again: it may already have gone out.
        await db.Database.ExecuteSqlAsync($"update weekly_report_sends set status = 'failed' where status = 'sending' and updated_at < {old}");
        await db.Database.ExecuteSqlAsync($"update alert_log set status = 'failed', error = {Reason} where status = 'waiting' and created_at < now() - interval '1 day'");

        var lost = audits.Count + ranks.Count + answers.Count + local.Count;
        if (lost > 0) log.LogWarning("{Count} item(s) had stopped part way and were marked failed", lost);
    }

    /// <summary>Hangfire drops finished jobs after a day but keeps failed ones for ever.</summary>
    [Every("7 4 * * *")]
    public Task DeleteOldFailures()
    {
        var before = DateTime.UtcNow - KeepFailed;
        foreach (var (id, job) in storage.GetMonitoringApi().FailedJobs(0, 1000))
            if (job.FailedAt < before) jobs.Delete(id);
        return Task.CompletedTask;
    }
}
