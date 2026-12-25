using System.ComponentModel.DataAnnotations;
using System.Text.RegularExpressions;
using Microsoft.EntityFrameworkCore;
using Seo.Api.Auth;
using Seo.Api.Core;
using Seo.Api.Crawl;
using Seo.Api.Data;
using Seo.Api.Data.Entities;
using Seo.Api.Jobs;
using Seo.Api.Providers;

namespace Seo.Api.Features;

public partial class SiteAudit(SeoDb db, Cache cache, FileStore files, PublicWeb web, Renderer renderer, SpeedTest speed, SiteAuditJob job, ILogger<SiteAudit> log)
{
    public record StartInput([Required, MaxLength(2048)] string StartUrl, [AllowedValues(null, "domain", "subfolder")] string? Scope, [Range(10, 10_000)] int MaxPages = 50,
        [AllowedValues("auto", "none")] string LighthouseStrategy = "auto", bool RenderJavaScript = false, [MaxLength(20)] string[]? ExcludePaths = null);
    public record AuditInput([Required] string AuditId);
    public record PagesInput([Required] string AuditId, [Range(1, 2000)] int PageSize, [Range(1, int.MaxValue)] int Page = 1, [AllowedValues("url", "statusCode", "title", "h1Count", "wordCount", "images", "responseTimeMs")] string Sort = "url",
        [AllowedValues("asc", "desc")] string Order = "asc", [MaxLength(500)] string? Query = null, [AllowedValues("all", "ok", "redirect", "error", "missing")] string Status = "all",
        [AllowedValues("all", "ok", "blocked", "rate_limited", "error")] string FetchClass = "all", int? MinWords = null, int? MaxWords = null, int? MinResponseMs = null, int? MaxResponseMs = null,
        [AllowedValues("all", "yes", "no")] string MissingAlt = "all")
    {
        public int? StatusCode { get; init; }
        public string? UrlContains { get; init; }
    }
    public record IssuesInput([Required] string AuditId, [Range(1, 2000)] int PageSize, [Range(1, int.MaxValue)] int Page = 1);
    public record ScheduleInput([Required, MaxLength(2048)] string StartUrl, [AllowedValues("manual", "weekly", "monthly")] string ScheduleInterval, ScheduleTime? ScheduleTime, int? Revision,
        [AllowedValues("domain", "subfolder")] string Scope = "domain", [Range(10, 10_000)] int MaxPages = 50, [AllowedValues("auto", "none")] string LighthouseStrategy = "auto", bool RenderJavaScript = false, [MaxLength(20)] string[]? ExcludePaths = null);

    [GeneratedRegex(@"^[/*]\S*$")] private static partial Regex PathPattern();
    static readonly string[] SeverityOrder = ["critical", "warning", "info"];
    static AuditConfig Config(Audit a) => Json.Read<AuditConfig>(a.Config)!;

    public async Task<Audit> Find(Ctx ctx, string id) => await db.Audits.AsNoTracking().FirstOrDefaultAsync(a => a.Id == id && a.ProjectId == ctx.ProjectId) ?? throw AppError.NotFound();

    static string[] CleanExclusions(string[]? paths)
    {
        var clean = (paths ?? []).Select(p => p.Trim()).Where(p => p != "").Distinct().ToArray();
        if (clean.FirstOrDefault(p => p.Length > 200 || !PathPattern().IsMatch(p)) is { } bad)
            throw AppError.Invalid($"\"{bad}\" is not a valid path to exclude. Start it with / (for example /blog/) and leave out spaces.");
        return clean;
    }

    async Task<(string Url, AuditConfig Config)> Check(StartInput input)
    {
        var url = await web.StartUrl(input.StartUrl);
        var prefix = input.Scope == "domain" ? null : Urls.PathPrefix(url);
        if (input.Scope == "subfolder" && prefix is null) throw AppError.Invalid("Add a path to use Subfolder (e.g. example.com/blog)");
        var exclusions = CleanExclusions(input.ExcludePaths);
        if (Urls.ExcludedBy(exclusions, url) is { } hit) throw AppError.Invalid($"\"{hit}\" excludes the start URL itself, so there would be nothing to crawl.");
        return (url, new(input.MaxPages, input.LighthouseStrategy, input.RenderJavaScript && renderer.Available, ExcludePaths: exclusions.Length > 0 ? exclusions : null, PathPrefix: prefix));
    }

    public async Task<Audit> Begin(string projectId, string userId, StartInput input, string trigger = "manual", string? scheduledFor = null)
    {
        var (url, config) = await Check(input);
        var audit = new Audit
        {
            Id = Guid.NewGuid().ToString(), ProjectId = projectId, StartedByUserId = userId, StartUrl = url, Status = "running", Config = Json.Write(config), PagesTotal = config.MaxPages, CurrentPhase = "discovery",
            StartedAt = Clock.NowIso(), Trigger = trigger, ScheduledFor = scheduledFor,
        };
        // Two clicks at once must not start two crawls of one site.
        await using var transaction = await db.Database.BeginTransactionAsync();
        await db.Database.ExecuteSqlAsync($"select pg_advisory_xact_lock(hashtext({"audit:" + projectId}))");
        if (await db.Audits.AnyAsync(a => a.ProjectId == projectId && a.Status == "running")) throw new AppError("AUDIT_ALREADY_RUNNING");
        db.Audits.Add(audit);
        await db.SaveChangesAsync();
        await transaction.CommitAsync();
        audit.WorkflowInstanceId = job.Enqueue(audit.Id);
        await db.Audits.Where(a => a.Id == audit.Id).ExecuteUpdateAsync(s => s.SetProperty(a => a.WorkflowInstanceId, audit.WorkflowInstanceId));
        return audit;
    }

    [Rpc("audit/startAudit")]
    public async Task<object> Start(Ctx ctx, StartInput input)
    {
        if (await db.Audits.Where(a => a.ProjectId == ctx.ProjectId && a.Status == "running" && a.Trigger == "scheduled").Select(a => a.Id).FirstOrDefaultAsync() is { } running) return new { auditId = running, alreadyRunning = true };
        var audit = await Begin(ctx.ProjectId, ctx.UserId, input);
        return new { auditId = audit.Id, Config(audit).PathPrefix, alreadyRunning = false };
    }

    /// <summary>A first look at a new project's site: fifty pages, no speed tests, nothing paid.</summary>
    public async Task<object?> StartFirst(Ctx ctx, Project project)
    {
        if (project.Domain is null || await db.Audits.AnyAsync(a => a.ProjectId == project.Id)) return null;
        try { await Begin(project.Id, ctx.UserId, new($"https://{project.Domain}", null, LighthouseStrategy: "none")); return new { status = "started" }; }
        catch (AppError e) { log.LogInformation("No first audit for {Domain}: {Message}", project.Domain, e.Message); return new { status = "unavailable", code = e.Code }; }
    }

    [Rpc("audit/getAuditStatus")]
    public async Task<object> Status(Ctx ctx, AuditInput input)
    {
        var a = await Find(ctx, input.AuditId);
        var config = Config(a);
        return new
        {
            a.Id, a.Trigger, a.ScheduledFor, a.StartUrl, a.Status, a.PagesCrawled, a.PagesTotal, a.LighthouseTotal, a.LighthouseCompleted, a.LighthouseFailed, a.CurrentPhase, ExcludePaths = config.ExcludePaths ?? [], config.PathPrefix, a.ErrorCode, a.StartedAt, a.CompletedAt,
        };
    }

    public record IssueGroup(string IssueType, string Severity, int Count);

    public async Task<List<IssueGroup>> IssueGroups(string auditId) =>
        (await db.AuditIssues.Where(i => i.AuditId == auditId).GroupBy(i => new { i.IssueType, i.Severity }).Select(g => new IssueGroup(g.Key.IssueType, g.Key.Severity, g.Count())).ToListAsync())
        .OrderBy(g => Array.IndexOf(SeverityOrder, g.Severity)).ThenByDescending(g => g.Count).ToList();

    [Rpc("audit/getAuditSummary")]
    public async Task<object> Summary(Ctx ctx, AuditInput input)
    {
        var a = await Find(ctx, input.AuditId);
        var groups = await IssueGroups(a.Id);
        var pages = db.AuditPages.AsNoTracking().Where(p => p.AuditId == a.Id);
        var classes = await pages.GroupBy(p => p.FetchClass).Select(g => new { g.Key, Count = g.Count() }).ToDictionaryAsync(g => g.Key, g => g.Count);
        var average = await pages.Where(p => p.ResponseTimeMs != null).AverageAsync(p => (double?)p.ResponseTimeMs) ?? 0;
        var host = await db.Database.SqlQuery<string>($"""
            select substring(url from '^https?://([^/:?]+)') as "Value" from audit_pages where audit_id = {a.Id} and status_code between 200 and 299 group by 1 order by count(*) desc limit 1
            """).FirstOrDefaultAsync();
        var lighthouse = await db.AuditLighthouseResults.AsNoTracking().Where(r => r.AuditId == a.Id).OrderBy(r => r.Page.Url).ThenBy(r => r.Strategy).Select(r => new
        {
            r.Id, r.AuditId, r.PageId, r.Strategy, r.PerformanceScore, r.AccessibilityScore, r.BestPracticesScore, r.SeoScore, r.LcpMs, r.Cls, r.InpMs, r.TtfbMs, r.ErrorMessage, r.R2Key, r.PayloadSizeBytes, PageUrl = r.Page.Url,
        }).ToListAsync();
        return new
        {
            audit = new { a.Id, a.Trigger, a.ScheduledFor, a.StartUrl, a.Status, a.PagesCrawled, a.PagesTotal, a.StartedAt, a.CompletedAt, config = Config(a) },
            pageCount = classes.Values.Sum(), issueCount = groups.Sum(g => g.Count), issueGroups = groups, fetchClassCounts = new[] { "ok", "blocked", "rate_limited", "error" }.ToDictionary(c => c, c => classes.GetValueOrDefault(c)),
            averageResponseMs = (int)Math.Round(average), canonicalHost = host ?? new Uri(a.StartUrl).IdnHost, lighthouse,
        };
    }

    [Rpc("audit/getAuditPages")]
    public async Task<object> Pages(Ctx ctx, PagesInput input)
    {
        await Find(ctx, input.AuditId);
        var pages = db.AuditPages.AsNoTracking().Where(p => p.AuditId == input.AuditId);
        if (input.Query?.Trim() is { Length: > 0 } text)
        {
            var like = $"%{text.Replace(@"\", @"\\").Replace("%", @"\%").Replace("_", @"\_")}%";
            pages = pages.Where(p => EF.Functions.ILike(p.Url, like) || EF.Functions.ILike(p.Title!, like) || EF.Functions.ILike(p.MetaDescription!, like));
        }
        pages = input.Status switch
        {
            "ok" => pages.Where(p => p.StatusCode >= 200 && p.StatusCode < 300), "redirect" => pages.Where(p => p.StatusCode >= 300 && p.StatusCode < 400),
            "error" => pages.Where(p => p.StatusCode >= 400), "missing" => pages.Where(p => p.StatusCode == null || p.StatusCode == 0), _ => pages,
        };
        if (input.FetchClass != "all") pages = pages.Where(p => p.FetchClass == input.FetchClass);
        if (input.StatusCode is { } code) pages = pages.Where(p => p.StatusCode == code);
        if (input.UrlContains is { Length: > 0 } part) pages = pages.Where(p => p.Url.ToLower().Contains(part.ToLower()));
        if (input.MinWords is { } a) pages = pages.Where(p => p.WordCount >= a);
        if (input.MaxWords is { } b) pages = pages.Where(p => p.WordCount <= b);
        if (input.MinResponseMs is { } c) pages = pages.Where(p => p.ResponseTimeMs >= c);
        if (input.MaxResponseMs is { } d) pages = pages.Where(p => p.ResponseTimeMs <= d);
        if (input.MissingAlt != "all") pages = input.MissingAlt == "yes" ? pages.Where(p => p.ImagesMissingAlt > 0) : pages.Where(p => p.ImagesMissingAlt == 0);
        var total = await pages.CountAsync();
        var up = input.Order == "asc";
        // Pages without a value stay at the end in both directions.
        var sorted = input.Sort switch
        {
            "statusCode" => Sort(pages.OrderBy(p => p.StatusCode == null), p => p.StatusCode), "title" => Sort(pages.OrderBy(p => p.Title == null || p.Title == ""), p => p.Title),
            "responseTimeMs" => Sort(pages.OrderBy(p => p.ResponseTimeMs == null), p => p.ResponseTimeMs), "h1Count" => Sort(pages.OrderBy(p => 0), p => p.H1Count), "wordCount" => Sort(pages.OrderBy(p => 0), p => p.WordCount),
            "images" => Sort(pages.OrderBy(p => 0), p => p.ImagesTotal), _ => Sort(pages.OrderBy(p => 0), p => p.Url),
        };
        IOrderedQueryable<AuditPage> Sort<T>(IOrderedQueryable<AuditPage> q, System.Linq.Expressions.Expression<Func<AuditPage, T>> key) => up ? q.ThenBy(key) : q.ThenByDescending(key);
        var shells = await db.AuditIssues.Where(i => i.AuditId == input.AuditId && i.IssueType == "missing-title").Select(i => i.PageId).ToListAsync();
        var rows = await sorted.ThenBy(p => p.Id).Skip((input.Page - 1) * input.PageSize).Take(input.PageSize).ToListAsync();
        return new
        {
            rows = rows.Select(p => new
            {
                p.Id, p.Url, p.StatusCode, p.RedirectUrl, p.Title, p.MetaDescription, p.H1Count, p.WordCount, p.ImagesTotal, p.ImagesMissingAlt, p.FetchClass, p.ResponseTimeMs, p.IsIndexable, p.CrawlDepth, p.InSitemap, p.InternalLinkCount, MissingTitle = shells.Contains(p.Id),
            }),
            totalCount = total,
        };
    }

    [Rpc("audit/getAuditIssues")]
    public async Task<object> Issues(Ctx ctx, IssuesInput input)
    {
        await Find(ctx, input.AuditId);
        return await db.AuditIssues.Where(i => i.AuditId == input.AuditId).OrderBy(i => i.Severity == "critical" ? 0 : i.Severity == "warning" ? 1 : 2).ThenBy(i => i.IssueType).ThenBy(i => i.PageUrl).ThenBy(i => i.Id)
            .Skip((input.Page - 1) * input.PageSize).Take(input.PageSize).Select(i => new { i.Id, i.PageUrl, i.IssueType, i.Severity, i.DetailsJson }).ToListAsync();
    }

    [Rpc("audit/getAuditHistory")]
    public async Task<object> History(Ctx ctx) => (await db.Audits.AsNoTracking().Where(a => a.ProjectId == ctx.ProjectId).OrderByDescending(a => a.StartedAt).ToListAsync()).Select(a => (a, c: Config(a))).Select(x => new
    {
        x.a.Id, x.a.Trigger, x.a.ScheduledFor, x.a.StartUrl, x.a.Status, x.a.PagesCrawled, x.a.PagesTotal, ranLighthouse = x.c.LighthouseStrategy != "none", renderedJavaScript = x.c.RenderJavaScript, x.a.StartedAt, x.a.CompletedAt,
    });

    [Rpc("audit/getCrawlProgress")]
    public async Task<object> Progress(Ctx ctx, AuditInput input)
    {
        await Find(ctx, input.AuditId);
        return await cache.Get<List<SiteAuditJob.Progress>>(SiteAuditJob.ProgressKey(input.AuditId)) ?? [];
    }

    [Rpc("audit/deleteAudit")]
    public async Task<object> Delete(Ctx ctx, AuditInput input)
    {
        ctx.Require(Permissions.DeleteProject);
        var audit = await Find(ctx, input.AuditId);
        // A running crawl notices its row is gone and stops.
        await db.Audits.Where(a => a.Id == audit.Id).ExecuteDeleteAsync();
        await files.DeletePrefix($"site-audit/{audit.ProjectId}/{audit.Id}/");
        await cache.Remove(SiteAuditJob.ProgressKey(audit.Id));
        return new { success = true };
    }

    [Rpc("audit/getAuditCapabilities")]
    public object Capabilities(Ctx ctx) => new { canRenderJavaScript = renderer.Available, canStoreCrawlerAccess = true };

    static object View(AuditSchedule s) => new
    {
        s.ProjectId, s.ScheduleInterval, s.NextRunAt, s.StartUrl, s.Scope, s.MaxPages, excludePaths = Json.Read<string[]>(s.ExcludePaths), s.RenderJavaScript, s.LighthouseStrategy, s.LastScheduledRunAt, s.LastSkipReason, s.RetryAfter, s.Revision, s.CreatedAt, s.UpdatedAt,
    };

    [Rpc("audit/getAuditSchedule")]
    public async Task<object> GetSchedule(Ctx ctx)
    {
        var row = await db.AuditSchedules.AsNoTracking().FirstOrDefaultAsync(s => s.ProjectId == ctx.ProjectId);
        return new { schedule = row is null ? null : View(row), domain = ctx.Project.Domain, paused = false, canRunLighthouse = speed.Available, tier = "self_hosted", capacity = (object?)null };
    }

    [Rpc("audit/saveAuditSchedule")]
    public async Task<object> SaveSchedule(Ctx ctx, ScheduleInput input)
    {
        var (url, config) = await Check(new(input.StartUrl, input.Scope, input.MaxPages, input.LighthouseStrategy, input.RenderJavaScript, input.ExcludePaths));
        if (input.LighthouseStrategy == "auto" && input.ScheduleInterval != "manual" && !speed.Available) throw AppError.Invalid("Speed tests need a Google API key. Add one on the Integrations page.");
        var row = await db.AuditSchedules.FirstOrDefaultAsync(s => s.ProjectId == ctx.ProjectId);
        if (row?.Revision != input.Revision) throw new AppError("CONFLICT", "Someone else changed this schedule. Reload to see it.");
        var now = Clock.NowIso();
        if (row is null) db.Add(row = new() { ProjectId = ctx.ProjectId, CreatedAt = now, ScheduleInterval = "manual" });
        if (row.ScheduleInterval != input.ScheduleInterval || input.ScheduleTime is not null || row.NextRunAt is null) row.NextRunAt = Schedule.First(input.ScheduleInterval, input.ScheduleTime);
        (row.ScheduleInterval, row.StartUrl, row.Scope, row.MaxPages, row.ExcludePaths, row.RenderJavaScript, row.LighthouseStrategy) = (input.ScheduleInterval, url, input.Scope, input.MaxPages, Json.Write(config.ExcludePaths ?? []), input.RenderJavaScript, input.LighthouseStrategy);
        (row.LastSkipReason, row.RetryAfter, row.Revision, row.UpdatedAt) = (null, null, row.Revision + 1, now);
        try { await db.SaveChangesAsync(); }
        catch (DbUpdateException) { throw new AppError("CONFLICT", "Someone else changed this schedule. Reload to see it."); }
        return View(row);
    }

    /// <summary>Starts the audits whose time has come, two at a time so the machine and the sites stay comfortable.</summary>
    [Hangfire.DisableConcurrentExecution(60)]
    public async Task StartDue()
    {
        var now = Clock.NowIso();
        var due = await db.AuditSchedules.Include(s => s.Project).ThenInclude(p => p.Organization).ThenInclude(o => o.Members)
            .Where(s => s.ScheduleInterval != "manual" && s.NextRunAt!.CompareTo(now) <= 0 && (s.RetryAfter == null || s.RetryAfter.CompareTo(now) <= 0) && s.Project.ArchivedAt == null).OrderBy(s => s.NextRunAt).Take(20).ToListAsync();
        var started = 0;
        foreach (var schedule in due)
        {
            if (started >= 2) break;
            string? skipped = null;
            CostScope.Current = CostScope.For(schedule.Project.OrganizationId, schedule.Project);
            try
            {
                if (schedule.RenderJavaScript && !renderer.Available) skipped = "renderer_unavailable";
                else if (schedule.LighthouseStrategy == "auto" && !speed.Available) skipped = "provider_unavailable";
                else
                {
                    var owner = schedule.Project.Organization.Members.OrderBy(m => m.Role == "owner" ? 0 : 1).First().UserId;
                    await Begin(schedule.ProjectId, owner, new(schedule.StartUrl, schedule.Scope, schedule.MaxPages, schedule.LighthouseStrategy, schedule.RenderJavaScript, Json.Read<string[]>(schedule.ExcludePaths)), "scheduled", schedule.NextRunAt);
                    started++;
                }
            }
            catch (AppError e) when (e.Code == "AUDIT_ALREADY_RUNNING") { schedule.RetryAfter = Clock.Iso(DateTime.UtcNow.AddMinutes(5)); await db.SaveChangesAsync(); continue; }
            catch (AppError e) { log.LogWarning("Scheduled audit skipped for {Project}: {Message}", schedule.ProjectId, e.Message); skipped = e.Code is "VALIDATION_ERROR" or "CRAWL_TARGET_BLOCKED" ? "invalid_settings" : "start_failed"; }
            if (skipped is null) schedule.LastScheduledRunAt = now;
            (schedule.LastSkipReason, schedule.RetryAfter, schedule.NextRunAt) = (skipped, null, Schedule.After(schedule.ScheduleInterval, schedule.NextRunAt!));
            await db.SaveChangesAsync();
        }
    }
}
