using System.Text.Json.Nodes;
using System.Web;
using Hangfire;
using Microsoft.EntityFrameworkCore;
using Seo.Api.Core;
using Seo.Api.Data;
using Seo.Api.Data.Entities;
using Seo.Api.Providers;

namespace Seo.Api.Jobs;

/// <summary>
/// One rank check: posts a search per keyword and device, comes back for the results, retries what failed once, then closes the run.
/// Progress lives in the database, so a restart picks up where it stopped without paying again.
/// </summary>
public class RankCheckJob(SeoDb db, DataForSeo api, Cache cache, IBackgroundJobClient jobs, ILogger<RankCheckJob> log)
{
    const string Post = "/v3/serp/google/organic/task_post", Get = "/v3/serp/google/organic/task_get/advanced";
    static readonly TimeSpan GiveUp = TimeSpan.FromHours(2);

    public class State
    {
        /// <summary>Task id by "keywordId:device".</summary>
        public Dictionary<string, string> Waiting { get; set; } = [];
        public HashSet<string> Failed { get; set; } = [];
        public bool Retried { get; set; }
    }
    static string StateKey(string runId) => $"rank-run:{runId}";
    static string[] Devices(RankTrackingConfig c) => c.Devices == "both" ? ["desktop", "mobile"] : [c.Devices];

    /// <summary>Creates a run and queues it. Returns null when one is already going.</summary>
    public async Task<string?> Begin(RankTrackingConfig config, int keywords, string[]? only)
    {
        var id = Guid.NewGuid().ToString();
        // The unique index allows one active run per tracker.
        if (await db.Database.ExecuteSqlAsync($"insert into rank_check_runs (id, config_id, project_id, keywords_total, is_subset_run) values ({id}, {config.Id}, {config.ProjectId}, {keywords}, {only is { Length: > 0 }}) on conflict do nothing") == 0) return null;
        jobs.Enqueue<RankCheckJob>(j => j.Start(id, only));
        return id;
    }

    [AutomaticRetry(Attempts = 0)]
    public async Task Start(string runId, string[]? only)
    {
        var run = await db.RankCheckRuns.Include(r => r.Config).ThenInclude(c => c.Project).SingleOrDefaultAsync(r => r.Id == runId);
        // Also "running": the server stopped while the searches were being handed over.
        if (run is not { Status: "pending" or "running" }) return;
        SetScope(run);
        try
        {
            if (!run.Config.IsActive) throw AppError.Invalid("Config has been archived");
            var keywords = await db.RankTrackingKeywords.Where(k => k.ConfigId == run.ConfigId && (only == null || only.Length == 0 || only.Contains(k.Id))).ToListAsync();
            if (keywords.Count == 0) throw AppError.Invalid("No keywords to track");
            (run.Status, run.KeywordsTotal) = ("running", keywords.Count);
            await db.SaveChangesAsync();
            var state = await cache.Get<State>(StateKey(runId)) ?? new();
            // Never post a search again that is waiting, refused or answered: it is already paid for.
            var answered = (await db.RankSnapshots.Where(s => s.RunId == runId).Select(s => s.TrackingKeywordId + ":" + s.Device).ToListAsync()).ToHashSet();
            var missing = keywords.SelectMany(k => Devices(run.Config).Select(d => (Keyword: k, Device: d)))
                .Where(x => $"{x.Keyword.Id}:{x.Device}" is var key && !state.Waiting.ContainsKey(key) && !state.Failed.Contains(key) && !answered.Contains(key));
            await PostAll(run.Config, missing.ToList(), state, runId);
            await Save(runId, state);
            if (state.Waiting.Count == 0) { await Finish(run, state, "Our search data provider couldn't return all requested results."); return; }
            jobs.Schedule<RankCheckJob>(j => j.Collect(runId), TimeSpan.FromSeconds(20));
        }
        catch (Exception e) { await Fail(runId, e); }
    }

    [AutomaticRetry(Attempts = 0)]
    public async Task Collect(string runId)
    {
        var run = await db.RankCheckRuns.Include(r => r.Config).ThenInclude(c => c.Project).SingleOrDefaultAsync(r => r.Id == runId);
        if (run is not { Status: "running" }) return;
        SetScope(run);
        try
        {
            var state = await cache.Get<State>(StateKey(runId)) ?? throw new AppError("INTERNAL_ERROR", "The check's progress was lost.");
            var keywords = await db.RankTrackingKeywords.Where(k => k.ConfigId == run.ConfigId).ToDictionaryAsync(k => k.Id);
            foreach (var batch in state.Waiting.ToArray().Chunk(10))
            {
                var answers = await Task.WhenAll(batch.Select(async x =>
                {
                    try { return (x.Key, Answer: (DataForSeo.Queued?)await api.Collect(Get, x.Value)); }
                    catch (AppError e) { log.LogWarning("Reading {Task} failed, will try again: {Message}", x.Value, e.Message); return (x.Key, null); }
                }));
                foreach (var (key, answer) in answers)
                {
                    if (answer is null or { Status: "pending" }) continue;
                    state.Waiting.Remove(key);
                    var (id, device) = (key[..key.LastIndexOf(':')], key[(key.LastIndexOf(':') + 1)..]);
                    if (!keywords.TryGetValue(id, out var keyword)) continue;
                    if (answer.Status == "failed") { state.Failed.Add(key); continue; }
                    var (position, url, features) = Match(run.Config.Domain, DataForSeo.Items(answer.Result));
                    await db.Database.ExecuteSqlAsync($"""
                        insert into rank_snapshots (run_id, tracking_keyword_id, keyword, device, position, url, serp_features)
                        values ({runId}, {id}, {keyword.Keyword}, {device}, {position}, {url}, {Json.Write(features)}) on conflict do nothing
                        """);
                }
                await Save(runId, state);
            }
            run.KeywordsChecked = await db.RankSnapshots.Where(s => s.RunId == runId).Select(s => s.TrackingKeywordId).Distinct().CountAsync();
            await db.SaveChangesAsync();
            var late = DateTime.UtcNow - Schedule.Parse(run.StartedAt) > GiveUp;
            if (state.Waiting.Count > 0 && !late) { jobs.Schedule<RankCheckJob>(j => j.Collect(runId), TimeSpan.FromSeconds(60)); return; }
            // A tracker removed meanwhile is not paid for a second time.
            if (state.Failed.Count > 0 && !state.Retried && !late && run.Config.IsActive && run.Config.Project.ArchivedAt == null)
            {
                var again = state.Failed.Where(f => keywords.ContainsKey(f[..f.LastIndexOf(':')])).Select(f => (keywords[f[..f.LastIndexOf(':')]], f[(f.LastIndexOf(':') + 1)..])).ToArray();
                state.Retried = true;
                await PostAll(run.Config, again, state, runId);
                await Save(runId, state);
                if (state.Waiting.Count > 0) { jobs.Schedule<RankCheckJob>(j => j.Collect(runId), TimeSpan.FromSeconds(60)); return; }
            }
            await ResolveRedirects(runId);
            await Finish(run, state, state.Failed.Count > 0 ? "Our search data provider couldn't return all requested results." : late ? "Our search data provider didn't return results in time." : null);
        }
        catch (Exception e) { await Fail(runId, e); }
    }

    async Task PostAll(RankTrackingConfig c, IEnumerable<(RankTrackingKeyword Keyword, string Device)> checks, State state, string runId)
    {
        foreach (var batch in checks.Chunk(100))
        {
            var posted = await api.PostTasks(Post, batch.Select(x => new
            {
                keyword = x.Keyword.Keyword, location_name = c.LocationName, location_code = c.LocationName is null ? c.LocationCode : (int?)null, language_code = c.LanguageCode,
                device = x.Device, os = x.Device == "desktop" ? "windows" : "android", depth = Math.Clamp(c.SerpDepth, 10, 100), resolve_poisoned_results = true, tag = $"{x.Keyword.Id}:{x.Device}",
            }));
            foreach (var (tag, id) in posted) { state.Waiting[tag] = id; state.Failed.Remove(tag); }
            foreach (var x in batch.Where(x => !posted.ContainsKey($"{x.Keyword.Id}:{x.Device}"))) state.Failed.Add($"{x.Keyword.Id}:{x.Device}");
            // Written down batch by batch: a posted search is paid for.
            await Save(runId, state);
        }
    }

    public static (int? Position, string? Url, string[] Features) Match(string domain, IEnumerable<JsonNode> items)
    {
        var all = items.ToList();
        var hit = all.FirstOrDefault(i => i["type"].Text() == "organic" && Host(i) is { } host && (host == domain || host.EndsWith("." + domain)));
        return (hit?["rank_group"].Int() ?? hit?["rank_absolute"].Int(), hit?["url"].Text(), all.Select(i => i["type"].Text()).OfType<string>().Distinct().ToArray());
    }

    // Google sometimes wraps results in its own /goto address; the breadcrumb still names the site.
    static string? Host(JsonNode item)
    {
        if (!IsRedirect(item["url"].Text())) return item["domain"].Text()?.ToLowerInvariant();
        return Uri.TryCreate(item["breadcrumb"].Text()?.Split('›')[0].Trim(), UriKind.Absolute, out var uri) ? Targets.WithoutWww(uri.Host.ToLowerInvariant()) : null;
    }
    public static bool IsRedirect(string? url) => Uri.TryCreate(url, UriKind.Absolute, out var uri) && uri.AbsolutePath == "/goto" && Targets.WithoutWww(uri.Host).StartsWith("google.");

    async Task ResolveRedirects(string runId)
    {
        try
        {
            var wrapped = (await db.RankSnapshots.Where(s => s.RunId == runId && s.Url!.Contains("/goto")).ToListAsync()).Where(s => IsRedirect(s.Url)).ToList();
            foreach (var batch in wrapped.Chunk(100))
            {
                var task = await api.Ask("/v3/appendix/goto_url_converter", new { goto_urls = batch.Select(s => s.Url).ToArray() });
                foreach (var found in task["result"].List())
                    foreach (var snapshot in batch.Where(s => s.Url == found["goto"].Text() && found["url"].Text() is not null)) snapshot.Url = WithoutTracking(found["url"].Text()!);
            }
            await db.SaveChangesAsync();
        }
        catch (AppError e) { log.LogWarning("Google redirect addresses stay as they are: {Message}", e.Message); }
    }

    static string WithoutTracking(string url)
    {
        if (!Uri.TryCreate(url, UriKind.Absolute, out var uri)) return url;
        var query = HttpUtility.ParseQueryString(uri.Query);
        if (query["srsltid"] is null) return url;
        query.Remove("srsltid");
        return new UriBuilder(uri) { Query = query.ToString(), Port = uri.IsDefaultPort ? -1 : uri.Port }.Uri.ToString();
    }

    async Task Finish(RankCheckRun run, State state, string? problem)
    {
        var snapshots = await db.RankSnapshots.Where(s => s.RunId == run.Id).Select(s => new { s.TrackingKeywordId, s.Device }).ToListAsync();
        var devices = Devices(run.Config);
        var counts = devices.Select(d => (Device: d, Count: snapshots.Count(s => s.Device == d))).ToArray();
        var partial = counts.Any(c => c.Count < run.KeywordsTotal);
        run.KeywordsChecked = snapshots.Select(s => s.TrackingKeywordId).Distinct().Count();
        run.Status = run.KeywordsChecked == 0 ? "failed" : "completed";
        run.CompletedAt = Clock.NowIso();
        run.ErrorMessage = run.Status == "failed" ? problem ?? "No keywords could be checked."
            : partial ? $"{problem} Checked {string.Join(" and ", counts.Select(c => $"{c.Count} of {run.KeywordsTotal} {(devices.Length > 1 ? c.Device : "")}".Trim()))} keyword(s).{await Unchecked(state)}".Trim() : null;
        if (run.Status == "completed") (run.Config.LastCheckedAt, run.Config.LastSkipReason) = (run.CompletedAt, null);
        await db.SaveChangesAsync();
        await cache.Remove(StateKey(run.Id));
    }

    async Task<string> Unchecked(State state)
    {
        var missing = state.Failed.Concat(state.Waiting.Keys).Select(k => (Id: k[..k.LastIndexOf(':')], Device: k[(k.LastIndexOf(':') + 1)..])).ToArray();
        var ids = missing.Select(m => m.Id).ToArray();
        var names = await db.RankTrackingKeywords.Where(k => ids.Contains(k.Id)).ToDictionaryAsync(k => k.Id, k => k.Keyword);
        var shown = missing.Where(m => names.ContainsKey(m.Id)).Select(m => $"\"{names[m.Id]}\" ({m.Device})").ToArray();
        return shown.Length == 0 ? "" : $" Not checked: {string.Join(", ", shown.Take(10))}{(shown.Length > 10 ? $" and {shown.Length - 10} more" : "")}.";
    }

    async Task Fail(string runId, Exception e)
    {
        if (!await db.RankCheckRuns.AnyAsync(r => r.Id == runId)) { log.LogInformation("Rank check {Run} was deleted while it ran", runId); await cache.Remove(StateKey(runId)); return; }
        log.LogError(e, "Rank check {Run} failed", runId);
        var reason = e is AppError known ? known.Message : "The check stopped because of an internal error.";
        await db.RankCheckRuns.Where(r => r.Id == runId && (r.Status == "pending" || r.Status == "running"))
            .ExecuteUpdateAsync(s => s.SetProperty(r => r.Status, "failed").SetProperty(r => r.ErrorMessage, reason).SetProperty(r => r.CompletedAt, Clock.NowIso()));
        await cache.Remove(StateKey(runId));
    }

    Task Save(string runId, State state) => cache.Set(StateKey(runId), state, TimeSpan.FromDays(2));
    static void SetScope(RankCheckRun run) => CostScope.Current = new Ctx("system", "", run.Config.Project.OrganizationId, "owner", run.Config.Project);

    /// <summary>Starts every check whose time has come.</summary>
    [DisableConcurrentExecution(60)]
    public async Task StartDue()
    {
        var now = Clock.NowIso();
        // A run the server lost, for instance when it was switched off mid-check, must not block the tracker for good.
        var lost = Clock.Iso(DateTime.UtcNow - GiveUp - TimeSpan.FromHours(1));
        await db.RankCheckRuns.Where(r => (r.Status == "pending" || r.Status == "running") && r.StartedAt.CompareTo(lost) < 0)
            .ExecuteUpdateAsync(s => s.SetProperty(r => r.Status, "failed").SetProperty(r => r.ErrorMessage, "The check did not finish in time.").SetProperty(r => r.CompletedAt, now));
        var due = await db.RankTrackingConfigs.Where(c => c.IsActive && c.ScheduleInterval != "manual" && c.NextCheckAt != null && c.NextCheckAt.CompareTo(now) <= 0 && c.Project.ArchivedAt == null)
            .OrderBy(c => c.NextCheckAt).ToListAsync();
        foreach (var config in due)
        {
            var keywords = await db.RankTrackingKeywords.CountAsync(k => k.ConfigId == config.Id);
            // Still running from last time: leave it due and look again on the next pass.
            if (keywords > 0 && await Begin(config, keywords, null) is null) continue;
            config.NextCheckAt = Schedule.After(config.ScheduleInterval, config.NextCheckAt!);
            config.LastSkipReason = keywords == 0 ? "no_keywords" : null;
            await db.SaveChangesAsync();
        }
    }
}
