using System.Collections.Concurrent;
using System.Diagnostics;
using System.Net;
using System.Net.Http.Json;
using System.Text.Json.Nodes;
using Microsoft.AspNetCore.Builder;
using Microsoft.AspNetCore.Hosting;
using Microsoft.AspNetCore.Http;
using Microsoft.EntityFrameworkCore;
using Microsoft.Extensions.Configuration;
using Microsoft.Extensions.DependencyInjection;
using Microsoft.Extensions.Logging;
using Npgsql;
using Hangfire;
using Hangfire.States;
using Seo.Api.Core;
using Seo.Api.Data;
using Seo.Api.Data.Entities;
using Seo.Api.Features;
using Seo.Api.Jobs;

namespace Seo.Tests;

/// <summary>A real server process that can be killed the way a power cut would, and started again on the same database.</summary>
public sealed class Crashable : IAsyncDisposable
{
    const string Server = "Host=localhost;Port=5434;Username=seo;Password=seo_local_dev";
    readonly string database = "seo_unit_" + Guid.NewGuid().ToString("N")[..8];
    readonly string files = Directory.CreateTempSubdirectory("seo-tests-").FullName;
    readonly HttpClient web = new(new HttpClientHandler { CookieContainer = new() }) { Timeout = TimeSpan.FromSeconds(30) };
    Process? process;
    string url = "";
    public readonly StringWriter Log = new();

    async Task<object?> Sql(string db, string sql)
    {
        await using var connection = new NpgsqlConnection($"{Server};Database={db};Pooling=false");
        await connection.OpenAsync();
        await using var command = new NpgsqlCommand(sql, connection);
        return await command.ExecuteScalarAsync();
    }
    public Task<object?> Query(string sql) => Sql(database, sql);
    public Task Create() => Sql("postgres", $"create database {database}");

    public async Task Start()
    {
        var port = new System.Net.Sockets.TcpListener(IPAddress.Loopback, 0);
        port.Start();
        url = $"http://127.0.0.1:{((IPEndPoint)port.LocalEndpoint).Port}";
        port.Stop();
        var api = typeof(Program).Assembly.Location;
        var start = new ProcessStartInfo("dotnet", [api, "--urls", url]) { RedirectStandardOutput = true, RedirectStandardError = true, WorkingDirectory = Path.GetDirectoryName(api)! };
        foreach (var (key, value) in new Dictionary<string, string>
        {
            ["ConnectionStrings__Db"] = $"{Server};Database={database}", ["Crawler__AllowPrivateHosts"] = "true", ["KeysFolder"] = Path.Combine(files, "keys"),
            ["DataForSeo__ApiKey"] = "sample", ["OpenRouter__ApiKey"] = "sample", ["Jobs__LostAfterSeconds"] = "10", ["Smtp__Host"] = "",
        }) start.Environment[key] = value;
        process = Process.Start(start)!;
        process.OutputDataReceived += (_, e) => { lock (Log) Log.WriteLine(e.Data); };
        process.ErrorDataReceived += (_, e) => { lock (Log) Log.WriteLine(e.Data); };
        process.BeginOutputReadLine();
        process.BeginErrorReadLine();
        await Wait(async () => { try { return (await web.GetAsync(url + "/api/health")).IsSuccessStatusCode; } catch (HttpRequestException) { return false; } }, 60, "the server did not start");
    }

    public void Kill()
    {
        process!.Kill(entireProcessTree: true);
        process.WaitForExit();
    }

    public async Task<JsonNode> Post(string path, object body)
    {
        var response = await web.PostAsJsonAsync(url + path, body);
        var text = await response.Content.ReadAsStringAsync();
        Assert.True(response.IsSuccessStatusCode, $"{path}: {text}");
        return text is "" or "null" ? new JsonObject() : JsonNode.Parse(text)!;
    }

    public async Task Wait(Func<Task<bool>> done, int seconds, string problem)
    {
        var until = DateTime.UtcNow.AddSeconds(seconds);
        while (!await done())
        {
            if (DateTime.UtcNow > until) { string log; lock (Log) log = Log.ToString(); Assert.Fail($"{problem}\n{log[Math.Max(0, log.Length - 2500)..]}"); }
            await Task.Delay(250);
        }
    }

    public async ValueTask DisposeAsync()
    {
        if (process is { HasExited: false }) Kill();
        await Sql("postgres", $"drop database {database} with (force)");
        Directory.Delete(files, true);
    }
}

public class JobsCrashTests
{
    [Fact]
    public async Task A_website_check_cut_off_by_a_crash_is_picked_up_again_and_finishes()
    {
        var reads = new ConcurrentDictionary<string, int>();
        var release = new TaskCompletionSource();
        var reached = new TaskCompletionSource();
        var builder = WebApplication.CreateSlimBuilder();
        builder.WebHost.UseUrls("http://127.0.0.1:0");
        await using var site = builder.Build();
        site.Map("/{**path}", async (HttpContext http) =>
        {
            var path = http.Request.Path.Value!;
            if (http.Request.Method == "GET") reads.AddOrUpdate(path, 1, (_, n) => n + 1);
            if (path is "/robots.txt" or "/sitemap.xml") return Results.NotFound();
            if (path == "/b" && !release.Task.IsCompleted) { reached.TrySetResult(); await release.Task.WaitAsync(http.RequestAborted); }
            return Results.Content($"<html><head><title>Page {path}</title></head><body><h1>x</h1><a href=\"/a\">a</a> <a href=\"/b\">b</a></body></html>", "text/html");
        });
        await site.StartAsync();

        await using var server = new Crashable();
        await server.Create();
        await server.Start();
        var person = new { email = "owner@example.com", password = "correct horse battery", name = "Owner" };
        await server.Post("/api/auth/sign-up/email", person);
        await server.Post("/api/auth/sign-in/email", person);
        var project = (string)(await server.Post("/api/rpc/projects/createProject", new { name = "Acme", domain = "acme.test" }))["id"]!;
        var audit = (string)(await server.Post("/api/rpc/audit/startAudit", new { projectId = project, startUrl = site.Urls.First(), scope = "domain", maxPages = 10, lighthouseStrategy = "none" }))["auditId"]!;
        await reached.Task.WaitAsync(TimeSpan.FromSeconds(60));
        server.Kill();
        release.SetResult();
        await server.Start();

        await server.Wait(async () => (string?)await server.Query($"select status from audits where id = '{audit}'") != "running", 90, "the check still says running after the restart");
        Assert.Equal("completed", await server.Query($"select status from audits where id = '{audit}'"));
        Assert.Equal(3L, await server.Query($"select count(*) from audit_pages where audit_id = '{audit}'"));
        // What was saved before the crash is not fetched again.
        Assert.Equal(1, reads["/"]);
    }

    [Fact]
    public async Task A_lock_left_by_a_crash_does_not_keep_the_website_down()
    {
        await using var server = new Crashable();
        await server.Create();
        await server.Start();
        server.Kill();
        await server.Query("insert into hangfire.lock (resource, acquired) values ('hangfire:lock:recurring-job:rank-checks', now()) on conflict (resource) do update set acquired = excluded.acquired");
        await server.Start();
        Assert.Contains("trying again in a minute", server.Log.ToString());
    }
}

public class JobsTests(App app) : IClassFixture<App>
{
    SeoDb Db => app.Get<SeoDb>();
    static string Ago(TimeSpan by) => Clock.Iso(DateTime.UtcNow - by);
    static string Id() => Guid.NewGuid().ToString();

    async Task<string> Project(string name) => (string)(await app.Call("projects/createProject", new { name, domain = $"{name}.test" }))["id"]!;

    async Task<string> Audit(string projectId, string status = "running", TimeSpan? age = null)
    {
        var db = Db;
        var user = await db.Users.Select(u => u.Id).FirstAsync();
        var audit = new Audit { Id = Id(), ProjectId = projectId, StartedByUserId = user, StartUrl = "http://127.0.0.1:1/", Status = status, Config = Json.Write(new AuditConfig(10, "none")), CurrentPhase = "discovery", StartedAt = Ago(age ?? TimeSpan.FromHours(1)), Trigger = "manual" };
        db.Add(audit);
        await db.SaveChangesAsync();
        return audit.Id;
    }
    Task<string> Status(string auditId) => Db.Audits.Where(a => a.Id == auditId).Select(a => a.Status).SingleAsync();

    async Task<(RankTrackingConfig Config, List<RankTrackingKeyword> Keywords)> Tracker(string domain)
    {
        var project = await Project(domain);
        var created = await app.Call("rank-tracking/createRankTrackingConfig", new { projectId = project, domain = $"{domain}.test", devices = "desktop", serpDepth = 10, scheduleInterval = "manual" });
        var id = (string)created["id"]!;
        var db = Db;
        foreach (var word in new[] { "one", "two" }) db.Add(new RankTrackingKeyword { Id = Id(), ConfigId = id, Keyword = word, CreatedAt = Clock.NowIso() });
        await db.SaveChangesAsync();
        return (await db.RankTrackingConfigs.SingleAsync(c => c.Id == id), await db.RankTrackingKeywords.Where(k => k.ConfigId == id).OrderBy(k => k.Keyword).ToListAsync());
    }

    /// <summary>A job that has used up its retries.</summary>
    string Failed(Exception e)
    {
        var client = app.Get<IBackgroundJobClient>();
        var id = client.Schedule<Cache>(c => c.DeleteExpired(), TimeSpan.FromHours(1));
        using (var connection = app.Get<JobStorage>().GetConnection()) connection.SetJobParameter(id, "RetryCount", "3");
        client.ChangeState(id, new FailedState(e));
        return id;
    }

    static async Task Until(Func<Task<bool>> done, string problem)
    {
        for (var i = 0; !await done(); i++)
        {
            Assert.True(i < 120, problem);
            await Task.Delay(250);
        }
    }

    class Errors<T> : ILogger<T>
    {
        public readonly List<string> Said = [];
        public IDisposable? BeginScope<S>(S state) where S : notnull => null;
        public bool IsEnabled(LogLevel level) => true;
        public void Log<S>(LogLevel level, EventId id, S state, Exception? e, Func<S, Exception?, string> text) { if (level >= LogLevel.Error) lock (Said) Said.Add(text(state, e) + " " + e?.GetBaseException().Message); }
    }

    [Fact]
    public async Task A_website_check_deleted_while_it_crawls_stops_quietly()
    {
        var project = await Project("deleted");
        var audit = await Audit(project);
        var asked = new List<string>();
        var builder = WebApplication.CreateSlimBuilder();
        builder.WebHost.UseUrls("http://127.0.0.1:0");
        await using var site = builder.Build();
        site.Map("/{**path}", async (HttpContext http) =>
        {
            var path = http.Request.Path.Value!;
            lock (asked) asked.Add(path);
            if (path is "/robots.txt" or "/sitemap.xml") return Results.NotFound();
            if (path == "/a") await app.Call("audit/deleteAudit", new { projectId = project, auditId = audit });
            return Results.Content($"<html><head><title>{path}</title></head><body><a href=\"/a\">a</a> <a href=\"/b\">b</a> <a href=\"/c\">c</a> <a href=\"/d\">d</a></body></html>", "text/html");
        });
        await site.StartAsync();
        var url = site.Urls.First() + "/";
        await Db.Audits.Where(a => a.Id == audit).ExecuteUpdateAsync(s => s.SetProperty(a => a.StartUrl, url));
        var errors = new Errors<SiteAuditJob>();
        await ActivatorUtilities.CreateInstance<SiteAuditJob>(app.Get<IServiceScopeFactory>().CreateScope().ServiceProvider, (ILogger<SiteAuditJob>)errors).Run(audit);
        Assert.Empty(errors.Said);
        // It stops asking the site too.
        Assert.DoesNotContain("/d", asked);
        Assert.Equal(0, await Db.Database.SqlQuery<int>($"select count(*)::int as \"Value\" from audit_frontier where audit_id = {audit}").SingleAsync());
    }

    [Fact]
    public async Task Jobs_of_a_deleted_project_end_without_failing()
    {
        var services = app.Get<IServiceScopeFactory>().CreateScope().ServiceProvider;
        var gone = Id();
        await services.CreateInstance<AiResearch>().RunSetup(gone);
        await services.CreateInstance<SearchConsoleRanks>().Sync(gone);
        await services.CreateInstance<AiVisibilityJob>().Collect(gone);
        var cache = app.Get<Cache>();
        await cache.Set(gone, new PromptResearchJob.State { Deadline = DateTime.UtcNow.AddMinutes(1) }, TimeSpan.FromMinutes(5));
        await services.CreateInstance<PromptResearchJob>().Run(gone, gone, "{}");
    }

    [Fact]
    public async Task A_rank_check_cut_off_while_searches_were_handed_over_only_pays_for_the_missing_ones()
    {
        var (config, words) = await Tracker("ranks");
        var (run, paid) = (Id(), $"{words[0].Id}:desktop");
        var db = Db;
        await db.Database.ExecuteSqlAsync($"insert into rank_check_runs (id, config_id, project_id, keywords_total, status) values ({run}, {config.Id}, {config.ProjectId}, 2, 'running')");
        var cache = app.Get<Cache>();
        await cache.Set($"rank-run:{run}", new RankCheckJob.State { Waiting = { [paid] = "paid-before-the-crash" } }, TimeSpan.FromDays(1));
        await app.Get<IServiceScopeFactory>().CreateScope().ServiceProvider.CreateInstance<RankCheckJob>().Start(run, null);
        var state = (await cache.Get<RankCheckJob.State>($"rank-run:{run}"))!;
        Assert.Equal("paid-before-the-crash", state.Waiting[paid]);
        Assert.Contains($"{words[1].Id}:desktop", state.Waiting.Keys);
    }

    [Fact]
    public async Task A_saved_research_draft_is_not_paid_for_again()
    {
        var project = await Project("research");
        var cache = app.Get<Cache>();
        await cache.Set($"ai-setup:{project}", new AiResearch.SetupRun("review", DateTime.UtcNow), TimeSpan.FromDays(1));
        await app.Get<IServiceScopeFactory>().CreateScope().ServiceProvider.CreateInstance<AiResearch>().RunSetup(project);
        Assert.Equal("review", (await cache.Get<AiResearch.SetupRun>($"ai-setup:{project}"))!.Status);
    }

    [Fact]
    public async Task Work_nothing_is_doing_any_more_is_marked_failed_and_work_with_a_job_is_left_alone()
    {
        var (lost, waiting, fresh) = (await Audit(await Project("lost")), await Audit(await Project("waiting")), await Audit(await Project("fresh"), age: TimeSpan.Zero));
        app.Get<IBackgroundJobClient>().Schedule<SiteAuditJob>(j => j.Run(waiting), TimeSpan.FromHours(1));
        var (config, _) = await Tracker("stuck");
        var run = Id();
        var started = Ago(TimeSpan.FromHours(1));
        await Db.Database.ExecuteSqlAsync($"insert into rank_check_runs (id, config_id, project_id, keywords_total, status, started_at) values ({run}, {config.Id}, {config.ProjectId}, 2, 'running', {started})");

        await app.Get<IServiceScopeFactory>().CreateScope().ServiceProvider.CreateInstance<StuckJobs>().Sweep();

        var audit = await Db.Audits.SingleAsync(a => a.Id == lost);
        Assert.Equal(("failed", "interrupted", StuckJobs.Reason), (audit.Status, audit.ErrorCode, audit.ErrorDetail));
        Assert.Equal("running", await Status(waiting));
        Assert.Equal("running", await Status(fresh));
        var closed = await Db.RankCheckRuns.SingleAsync(r => r.Id == run);
        Assert.Equal(("failed", StuckJobs.Reason), (closed.Status, closed.ErrorMessage));
    }

    [Fact]
    public async Task An_item_already_being_worked_on_is_not_started_a_second_time()
    {
        var audit = await Audit(await Project("twice"));
        await using var held = new NpgsqlConnection(app.Get<IConfiguration>().GetConnectionString("Db"));
        await held.OpenAsync();
        await using (var take = new NpgsqlCommand($"select pg_advisory_lock(hashtextextended('job:SiteAuditJob:{audit}', 0))", held)) await take.ExecuteNonQueryAsync();
        var copies = Enumerable.Range(0, 10).Select(_ => app.Get<IBackgroundJobClient>().Enqueue<SiteAuditJob>(j => j.Run(audit))).ToList();
        // They are put off instead of running, and only one copy waits for all of them.
        var monitor = app.Get<JobStorage>().GetMonitoringApi();
        await Until(() => Task.FromResult(copies.All(id => monitor.JobDetails(id).History[0].StateName == "Deleted")), "the copies did not end");
        Assert.Equal(1, await Db.Database.SqlQuery<int>($"select count(*)::int as \"Value\" from hangfire.job where statename = 'Scheduled' and strpos(arguments::text, {audit}) > 0").SingleAsync());
        Assert.Equal("running", await Status(audit));
        await using var let = new NpgsqlCommand("select pg_advisory_unlock_all()", held);
        await let.ExecuteNonQueryAsync();
    }

    [Fact]
    public async Task The_next_step_of_the_same_item_starts_at_once()
    {
        var audit = await Audit(await Project("next"), "failed");
        var client = app.Get<IBackgroundJobClient>();
        string State(string id) => app.Get<JobStorage>().GetMonitoringApi().JobDetails(id).History[0].StateName;
        // Not from the pool: the pool could hand back the very connection that holds the lock.
        await using var other = new NpgsqlConnection(app.Get<IConfiguration>().GetConnectionString("Db") + ";Pooling=false");
        await other.OpenAsync();
        await using var free = new NpgsqlCommand($"select pg_try_advisory_lock(hashtextextended('job:SiteAuditJob:{audit}', 0)) and pg_advisory_unlock(hashtextextended('job:SiteAuditJob:{audit}', 0))", other);
        for (var step = 0; step < 2; step++)
        {
            var id = client.Enqueue<SiteAuditJob>(j => j.Run(audit));
            await Until(() => Task.FromResult(State(id) is "Succeeded" or "Deleted"), "the job did not end");
            // "Deleted" would mean it found the item busy and was put off.
            Assert.Equal("Succeeded", State(id));
            // No waiting: the job is only marked done after it has let go.
            Assert.True((bool)(await free.ExecuteScalarAsync())!, "the lock is still held after the job");
        }
    }

    [Fact]
    public async Task A_job_that_was_started_too_often_is_given_up()
    {
        var audit = await Audit(await Project("poison"));
        var client = app.Get<IBackgroundJobClient>();
        var id = client.Schedule<SiteAuditJob>(j => j.Run(audit), TimeSpan.FromHours(1));
        using (var connection = app.Get<JobStorage>().GetConnection()) connection.SetJobParameter(id, "Starts", JobGuard.MostStarts.ToString());
        client.Requeue(id);
        IEnumerable<string> History() => app.Get<JobStorage>().GetMonitoringApi().JobDetails(id).History.Select(h => $"{h.StateName} {h.Reason} {string.Join(";", h.Data.Values)}");
        for (var i = 0; i < 80 && !History().First().StartsWith("Deleted Canceled"); i++) await Task.Delay(250);
        Assert.True(History().First().StartsWith("Deleted Canceled"), string.Join(" | ", History()));
        Assert.Equal("running", await Status(audit));
    }

    [Fact]
    public async Task A_schedule_missed_while_the_server_was_off_runs_once()
    {
        var (config, _) = await Tracker("missed");
        var monthAgo = Ago(TimeSpan.FromDays(30));
        await Db.RankTrackingConfigs.Where(c => c.Id == config.Id).ExecuteUpdateAsync(s => s.SetProperty(c => c.ScheduleInterval, "daily").SetProperty(c => c.NextCheckAt, monthAgo));
        for (var pass = 0; pass < 2; pass++) await app.Get<IServiceScopeFactory>().CreateScope().ServiceProvider.CreateInstance<RankCheckJob>().StartDue();
        Assert.Equal(1, await Db.RankCheckRuns.CountAsync(r => r.ConfigId == config.Id));
        Assert.True(string.CompareOrdinal(await Db.RankTrackingConfigs.Where(c => c.Id == config.Id).Select(c => c.NextCheckAt).SingleAsync(), Clock.NowIso()) > 0);
    }

    [Fact]
    public async Task System_health_shows_this_workspaces_failures_to_admins_only_and_can_try_again()
    {
        var project = await Project("health");
        var audit = await Audit(project, "failed");
        var client = app.Get<IBackgroundJobClient>();
        var task = Failed(new Exception("Host=secret;Password=hunter2"));
        // Someone else's workspace.
        var other = Id();
        var db = Db;
        await db.Database.ExecuteSqlAsync($"insert into organization (id, name, slug, created_at) values ({other}, 'Other', {other}, now())");
        var theirs = Id();
        await db.Database.ExecuteSqlAsync($"insert into projects (id, organization_id, name, domain, created_at) values ({theirs}, {other}, 'Theirs', 'theirs.test', {Clock.NowIso()})");
        var foreign = await Audit(theirs, "failed");

        var health = await app.Call("system/health");
        var ids = health["failed"]!.AsArray().Select(f => (string)f!["id"]!).ToList();
        Assert.Contains(audit, ids);
        Assert.Contains(task, ids);
        Assert.DoesNotContain(foreign, ids);
        Assert.DoesNotContain("hunter2", health.ToJsonString());
        Assert.DoesNotContain("seo_local_dev", health.ToJsonString());
        Assert.True((long)health["server"]!["databaseBytes"]! > 0);
        Assert.Contains(health["server"]!["schedules"]!.AsArray(), s => (string)s!["name"]! == "Close stuck work");
        Assert.Equal(HttpStatusCode.NotFound, (await app.Try("system/retry", new { kind = "audit", id = foreign })).Status);

        await app.Call("system/retry", new { kind = "audit", id = audit });
        Assert.Equal(2, await Db.Audits.CountAsync(a => a.ProjectId == project));

        await Db.Database.ExecuteSqlAsync($"update member set role = 'member'");
        try
        {
            Assert.Equal(HttpStatusCode.Forbidden, (await app.Try("system/health", new { projectId = "" })).Status);
            Assert.Equal(HttpStatusCode.Forbidden, (await app.Try("system/retry", new { projectId = "", kind = "task", id = task })).Status);
        }
        finally { await Db.Database.ExecuteSqlAsync($"update member set role = 'owner'"); }
    }

    [Fact]
    public async Task Old_failed_job_records_are_removed_and_recent_ones_kept()
    {
        var client = app.Get<IBackgroundJobClient>();
        var (old, recent) = (Failed(new Exception("x")), Failed(new Exception("x")));
        var then = DateTime.UtcNow.AddDays(-40).ToString("O");
        var number = long.Parse(old);
        await Db.Database.ExecuteSqlAsync($"update hangfire.state set data = jsonb_set(data::jsonb, '{{FailedAt}}', to_jsonb({then}::text)) where jobid = {number} and name = 'Failed'");
        await app.Get<IServiceScopeFactory>().CreateScope().ServiceProvider.CreateInstance<StuckJobs>().DeleteOldFailures();
        var monitor = app.Get<JobStorage>().GetMonitoringApi();
        Assert.Equal("Deleted", monitor.JobDetails(old).History[0].StateName);
        Assert.Equal("Failed", monitor.JobDetails(recent).History[0].StateName);
    }
}

static class JobsTestHelpers
{
    public static T CreateInstance<T>(this IServiceProvider services) => ActivatorUtilities.CreateInstance<T>(services);
}
