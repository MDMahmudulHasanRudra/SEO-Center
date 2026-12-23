using Hangfire;
using Seo.Api.Core;

namespace Seo.Api.Jobs;

public static class RecurringJobs
{
    public static void Register(IServiceProvider services)
    {
        var jobs = services.GetRequiredService<IRecurringJobManager>();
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
