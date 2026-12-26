using Hangfire;
using Hangfire.Storage;
using Seo.Api.Core;

namespace Seo.Api.Jobs;

public static class RecurringJobs
{
    static readonly TimeSpan Pause = TimeSpan.FromMinutes(1);

    /// <summary>
    /// Sets the timed jobs up. A server that was killed can leave a lock behind for ten minutes, and the website must not
    /// stay down for that: the jobs of the last start are still in the database, so the rest is done while the app runs.
    /// </summary>
    public static void Register(IServiceProvider services)
    {
        var log = services.GetRequiredService<ILoggerFactory>().CreateLogger(typeof(RecurringJobs));
        if (!Try()) _ = Task.Run(async () => { do await Task.Delay(Pause); while (!Try()); });

        bool Try()
        {
            try { AddAll(services.GetRequiredService<IRecurringJobManager>()); return true; }
            catch (DistributedLockTimeoutException e) { log.LogWarning("The timed jobs are locked, trying again in a minute: {Message}", e.Message); return false; }
            catch (ObjectDisposedException) { return true; }
        }
    }

    static void AddAll(IRecurringJobManager jobs)
    {
        jobs.AddOrUpdate<RankCheckJob>("rank-checks", j => j.StartDue(), "*/5 * * * *");
        jobs.AddOrUpdate<Features.SiteAudit>("site-audits", j => j.StartDue(), "*/5 * * * *");
        jobs.AddOrUpdate<AiVisibilityJob>("ai-visibility", j => j.StartDue(), "*/5 * * * *");
        jobs.AddOrUpdate<LocalRankJob>("local-rank-checks", j => j.StartDue(), "*/5 * * * *");
        jobs.AddOrUpdate<AiVisibilityJob>("ai-visibility-cleanup", j => j.DeleteOld(), "47 3 * * *");
        jobs.AddOrUpdate<FileStore>("export-cleanup", f => f.DeletePrefix(Features.AiVisibilityResults.ExportPrefix, Features.AiVisibilityResults.ExportLife), "7 * * * *");
        jobs.AddOrUpdate<WeeklyReport>("weekly-report", w => w.Send(), "5 15 * * 1");
        jobs.AddOrUpdate<Notifier>("notification-cleanup", n => n.DeleteOld(), "37 3 * * *");
        jobs.AddOrUpdate<SearchAlerts>("search-alerts", a => a.Run(), "1 0 * * *", new RecurringJobOptions { TimeZone = TimeZoneInfo.FindSystemTimeZoneById("America/Los_Angeles") });
        jobs.AddOrUpdate<Providers.GoogleAuth>("google-cleanup", g => g.DeleteUnused(), "27 3 * * *");
        jobs.AddOrUpdate<Cache>("cache-cleanup", c => c.DeleteExpired(), "17 3 * * *");
        jobs.AddMarkedJobs();
    }
}
