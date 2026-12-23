using System.ComponentModel.DataAnnotations;
using Hangfire;
using Microsoft.EntityFrameworkCore;
using Seo.Api.Core;
using Seo.Api.Crawl;
using Seo.Api.Data;
using Seo.Api.Providers;

namespace Seo.Api.Features;

/// <summary>The Speed page: test one page on phone and computer, and keep what was found.</summary>
public class Speed(SeoDb db, PublicWeb web, SpeedTest speed, PageSpeed google, IBackgroundJobClient jobs, ILogger<Speed> log)
{
    public record Row(string Id, string Url, string Strategy, string Status, string Source, string? Error, int? Performance, int? Accessibility, int? BestPractices, int? Seo, DateTime CreatedAt);
    public record RunInput([Required, MaxLength(2000)] string Url);
    public record ReportInput([Required] string Id);
    public record VitalsInput([Required, MaxLength(2000)] string Url);
    record Pending(string Id, string ProjectId, string Url, string Strategy);

    static readonly string[] Strategies = ["mobile", "desktop"];

    // A test that never came back (the app was closed mid-run) must not spin for ever.
    Task Expire(string projectId) => db.Database.ExecuteSqlAsync($"""
        update speed_runs set status = 'failed', error = 'The test was interrupted. Run it again.' where project_id = {projectId} and status = 'running' and created_at < now() - interval '15 minutes'
        """);

    [Rpc("speed/overview")]
    public async Task<object> Overview(Ctx ctx)
    {
        await Expire(ctx.ProjectId);
        // Newest first; enough for the page list and each page's history.
        var runs = await db.Database.SqlQuery<Row>($"""
            select id as "Id", url as "Url", strategy as "Strategy", status as "Status", source as "Source", error as "Error",
                performance as "Performance", accessibility as "Accessibility", best_practices as "BestPractices", seo as "Seo", created_at as "CreatedAt"
            from speed_runs where project_id = {ctx.ProjectId} order by created_at desc limit 400
            """).ToListAsync();
        var pages = await db.Database.SqlQuery<string>($"""
            select p.url as "Value" from audit_pages p
            where p.audit_id = (select id from audits where project_id = {ctx.ProjectId} and status = 'completed' order by started_at desc limit 1)
                and p.status_code between 200 and 299
            order by p.crawl_depth nulls last, p.url limit 100
            """).ToListAsync();
        return new { source = speed.Source(freeFirst: true), visitorData = google.Configured, homepage = $"https://{ctx.Project.Domain}/", pages, runs };
    }

    [Rpc("speed/run")]
    public async Task<object> Run(Ctx ctx, RunInput input)
    {
        if (speed.Source(freeFirst: true) is not { } source) return new { Ok = false, Message = "Connect a Google API key first.", Url = (string?)null };
        string url;
        try { url = await web.StartUrl(input.Url); }
        catch (AppError e) { return new { Ok = false, Message = e.Code == "CRAWL_TARGET_BLOCKED" ? "Only pages on the public internet can be tested." : e.Message, Url = (string?)null }; }
        await Expire(ctx.ProjectId);
        var running = await db.Database.SqlQuery<string>($"""select url as "Value" from speed_runs where project_id = {ctx.ProjectId} and status = 'running'""").ToListAsync();
        if (running.Contains(url)) return new { Ok = true, Message = "This page is already being tested.", Url = (string?)url };
        if (running.Count >= 6) return new { Ok = false, Message = "A few tests are still running. Wait for one to finish.", Url = (string?)null };
        var ids = new List<string>();
        foreach (var strategy in Strategies)
        {
            var id = Guid.NewGuid().ToString();
            await db.Database.ExecuteSqlAsync($"insert into speed_runs (id, project_id, url, strategy, status, source) values ({id}, {ctx.ProjectId}, {url}, {strategy}, 'running', {source})");
            ids.Add(id);
        }
        var (user, list) = (ctx.UserId, ids.ToArray());
        jobs.Enqueue<Speed>(s => s.Test(list, user));
        return new { Ok = true, Message = (string?)null, Url = (string?)url };
    }

    /// <summary>The background job: both devices at once, saved one after the other.</summary>
    [AutomaticRetry(Attempts = 0)]
    public async Task Test(string[] ids, string userId)
    {
        var rows = await db.Database.SqlQuery<Pending>($"""select id as "Id", project_id as "ProjectId", url as "Url", strategy as "Strategy" from speed_runs where id = any({ids}) and status = 'running'""").ToListAsync();
        if (rows.Count == 0) return;
        var projectId = rows[0].ProjectId;
        var project = await db.Projects.AsNoTracking().SingleAsync(p => p.Id == projectId);
        CostScope.Current = new Ctx(userId, "", project.OrganizationId, "owner", project);
        var done = await Task.WhenAll(rows.Select(async row =>
        {
            try { return (row.Id, Report: (JsonReport?)await speed.Run(row.Url, row.Strategy, freeFirst: true), Error: (string?)null); }
            catch (AppError e) { return (row.Id, null, e.Message == e.Code ? "The test could not run. Check the connection on the Integrations page." : e.Message); }
            catch (Exception e)
            {
                log.LogError(e, "Speed test failed for {Url}", row.Url);
                return (row.Id, null, "The test could not run. Try again.");
            }
        }));
        foreach (var (id, report, error) in done)
        {
            var (status, json) = (report is null ? "failed" : "done", report is null ? null : Json.Write(report));
            var (performance, accessibility, practices, seo) = (report?.Scores["performance"], report?.Scores["accessibility"], report?.Scores["best-practices"], report?.Scores["seo"]);
            await db.Database.ExecuteSqlAsync($"""
                update speed_runs set status = {status}, error = {error}, report = {json}, performance = {performance}, accessibility = {accessibility}, best_practices = {practices}, seo = {seo} where id = {id}
                """);
        }
    }

    [Rpc("speed/report")]
    public async Task<object> Report(Ctx ctx, ReportInput input)
    {
        var json = (await db.Database.SqlQuery<string>($"""select report as "Value" from speed_runs where id = {input.Id} and project_id = {ctx.ProjectId} and report is not null""").ToListAsync()).FirstOrDefault()
            ?? throw AppError.NotFound();
        var report = Json.Read<JsonReport>(json)!;
        return new { finalUrl = report.Metadata.FinalUrl, report.Metrics, issues = report.Sorted() };
    }

    /// <summary>Real visitors on phones and computers. Separate from the test: it is quick and may have nothing.</summary>
    [Rpc("speed/vitals")]
    public async Task<object> Vitals(Ctx ctx, VitalsInput input, CancellationToken stop)
    {
        if (!google.Configured || !Uri.TryCreate(input.Url, UriKind.Absolute, out var uri) || uri.Scheme is not ("http" or "https")) return new { Ok = false, Message = "Visitor data needs a Google API key.", Mobile = (FieldData?)null, Desktop = (FieldData?)null };
        try
        {
            var phone = await google.Visitors(input.Url, "PHONE", stop);
            var desktop = await google.Visitors(input.Url, "DESKTOP", stop);
            return new { Ok = true, Message = (string?)null, Mobile = phone.Data, Desktop = desktop.Data };
        }
        catch (Exception e) when (e is AppError or HttpRequestException or OperationCanceledException && !stop.IsCancellationRequested)
        {
            return new { Ok = false, Message = e is AppError ? e.Message : "Couldn't reach Google's visitor data. Try again.", Mobile = (FieldData?)null, Desktop = (FieldData?)null };
        }
    }
}
