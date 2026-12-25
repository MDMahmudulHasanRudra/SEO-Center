using System.Text.Json.Nodes;
using Hangfire;
using Microsoft.EntityFrameworkCore;
using Seo.Api.Core;
using Seo.Api.Data;
using Seo.Api.Data.Entities;
using Seo.Api.Providers;

namespace Seo.Api.Jobs;

public static class LocalGrid
{
    public const int Depth = 20;
    public const double LivePrice = 0.002;
    public record Point(int Row, int Col, double Latitude, double Longitude);

    static double KmPerLongitude(double latitude) => 111.32 * Math.Max(Math.Abs(Math.Cos(latitude * Math.PI / 180)), 0.01);

    /// <summary>Points around a centre, rows from north to south.</summary>
    public static IEnumerable<Point> Points(double latitude, double longitude, int size, double spacingKm)
    {
        var half = (size - 1) / 2.0;
        for (var row = 0; row < size; row++)
            for (var col = 0; col < size; col++)
                yield return new(row, col, Math.Round(latitude + (half - row) * spacingKm / 110.574, 7), Math.Round(longitude + (col - half) * spacingKm / KmPerLongitude(latitude), 7));
    }

    /// <summary>How close the map is, so one search covers about as much as the grid.</summary>
    public static int Zoom(double latitude, int size, double spacingKm) =>
        (int)Math.Clamp(Math.Floor(Math.Log2(24045 * Math.Cos(latitude * Math.PI / 180) / ((size - 1) * spacingKm))), 4, 18);
}

/// <summary>One Google Maps check: a search per keyword and grid point. Each point is saved as it arrives, so a restart keeps what was paid for.</summary>
public class LocalRankJob(SeoDb db, DataForSeo api, Cache cache, IBackgroundJobClient jobs, IServiceScopeFactory scopes, ILogger<LocalRankJob> log)
{
    const string Live = "/v3/serp/google/maps/live/advanced", Post = "/v3/serp/google/maps/task_post", Read = "/v3/serp/google/maps/task_get/advanced";
    const string SearchFailed = "The search provider could not complete this point.", TimedOut = "This point did not finish in time. The search may still have used credits.",
        Stopped = "The check stopped before all results were saved. Completed points remain available; a new check uses credits.";
    static readonly TimeSpan ManualLimit = TimeSpan.FromMinutes(30), ScheduledLimit = TimeSpan.FromHours(3);
    const int Together = 8, SearchesPerTick = 500;
    static string StateKey(string checkId) => $"local-check:{checkId}";
    static bool IsActive(string status) => status is "queued" or "running";
    static DateTime Deadline(LocalRankCheck c) => Schedule.Parse(c.CreatedAt) + (c.Trigger == "manual" ? ManualLimit : ScheduledLimit);

    /// <summary>The check in progress, after closing one that has clearly died.</summary>
    public async Task<LocalRankCheck?> Running(string trackerId)
    {
        var check = await db.LocalRankChecks.AsNoTracking().FirstOrDefaultAsync(c => c.TrackerId == trackerId && (c.Status == "queued" || c.Status == "running"));
        if (check is null || DateTime.UtcNow < Deadline(check) + TimeSpan.FromMinutes(10)) return check;
        await Finish(check.Id, Stopped, Stopped);
        return null;
    }

    public async Task<LocalRankCheck> Begin(LocalRankTracker tracker, List<LocalRankKeyword> keywords, string trigger, string? id = null)
    {
        var now = Clock.NowIso();
        var check = new LocalRankCheck { Id = id ?? Guid.NewGuid().ToString(), ProjectId = tracker.ProjectId, TrackerId = tracker.Id, Status = "queued", CreatedAt = now, Trigger = trigger };
        db.Add(check);
        foreach (var keyword in keywords)
        {
            var scan = new LocalRankScan { Id = Guid.NewGuid().ToString(), CheckId = check.Id, ProjectId = tracker.ProjectId, TrackerId = tracker.Id, KeywordId = keyword.Id, Status = "queued", CreatedAt = now };
            db.Add(scan);
            db.AddRange(LocalGrid.Points(tracker.Latitude, tracker.Longitude, tracker.GridSize, tracker.SpacingKm)
                .Select(p => new LocalRankPoint { Id = Guid.NewGuid().ToString(), ScanId = scan.Id, Row = p.Row, Col = p.Col, Latitude = p.Latitude, Longitude = p.Longitude, Status = "pending" }));
        }
        try { await db.SaveChangesAsync(); }
        catch (DbUpdateException)
        {
            // The database allows one active check per tracker; someone else was first.
            db.ChangeTracker.Clear();
            if (await Running(tracker.Id) is { } other) return other;
            throw;
        }
        if (trigger == "manual") jobs.Enqueue<LocalRankJob>(j => j.RunNow(check.Id)); else jobs.Enqueue<LocalRankJob>(j => j.PostAll(check.Id));
        return check;
    }

    record Work(string PointId, string ScanId, string Keyword, double Latitude, double Longitude);

    // Not in Open: what an awaited method sets is gone when it returns.
    static void SetScope(LocalRankCheck check) => CostScope.Current = CostScope.For(check.Project.OrganizationId, check.Project);

    async Task<(LocalRankCheck Check, LocalRankTracker Tracker, List<Work> Pending)?> Open(string checkId)
    {
        var check = await db.LocalRankChecks.Include(c => c.Tracker).Include(c => c.Project).SingleOrDefaultAsync(c => c.Id == checkId);
        if (check is null || !IsActive(check.Status)) return null;
        if (check.Status == "queued")
        {
            check.Status = "running";
            await db.SaveChangesAsync();
            await db.LocalRankScans.Where(s => s.CheckId == checkId && s.Status == "queued").ExecuteUpdateAsync(s => s.SetProperty(x => x.Status, "running"));
        }
        var pending = await db.LocalRankPoints.Where(p => p.Scan.CheckId == checkId && p.Status == "pending").OrderBy(p => p.ScanId).ThenBy(p => p.Row).ThenBy(p => p.Col)
            .Select(p => new Work(p.Id, p.ScanId, p.Scan.Keyword.Keyword, p.Latitude, p.Longitude)).ToListAsync();
        return (check, check.Tracker, pending);
    }

    static object Search(LocalRankTracker t, Work w) => new
    {
        keyword = w.Keyword, location_coordinate = FormattableString.Invariant($"{w.Latitude},{w.Longitude},{LocalGrid.Zoom(t.Latitude, t.GridSize, t.SpacingKm)}z"),
        language_code = t.LanguageCode, device = "mobile", depth = LocalGrid.Depth, search_places = false,
    };

    [AutomaticRetry(Attempts = 0)]
    public async Task RunNow(string checkId)
    {
        try
        {
            if (await Open(checkId) is not { } open) return;
            SetScope(open.Check);
            await Parallel.ForEachAsync(open.Pending, new ParallelOptions { MaxDegreeOfParallelism = Together }, async (w, _) =>
            {
                if (DateTime.UtcNow > Deadline(open.Check) || !await Exists(checkId)) return;
                try { await Save(open.Tracker, w.PointId, w.ScanId, DataForSeo.Items(await api.Result(Live, Search(open.Tracker, w), true)).ToList()); }
                catch (Exception e) { log.LogWarning("Local point {Point} failed: {Message}", w.PointId, e.Message); await FailPoint(w.PointId, SearchFailed); }
            });
            await Finish(checkId, TimedOut, null);
        }
        catch (Exception e) { await Break(checkId, e); }
    }

    [AutomaticRetry(Attempts = 0)]
    public async Task PostAll(string checkId)
    {
        try
        {
            if (await Open(checkId) is not { } open) return;
            SetScope(open.Check);
            var waiting = await cache.Get<Dictionary<string, string>>(StateKey(checkId)) ?? [];
            foreach (var batch in open.Pending.Where(p => !waiting.ContainsKey(p.PointId)).Chunk(100))
            {
                if (!await Exists(checkId)) return;
                var posted = await api.PostTasks(Post, batch.Select(w => { var task = JsonNode.Parse(Json.Write(Search(open.Tracker, w)))!.AsObject(); task["tag"] = w.PointId; task["priority"] = 1; return (object)task; }).ToArray());
                foreach (var (point, task) in posted) waiting[point] = task;
                await cache.Set(StateKey(checkId), waiting, TimeSpan.FromDays(1));
                foreach (var missed in batch.Where(w => !posted.ContainsKey(w.PointId))) await FailPoint(missed.PointId, SearchFailed);
            }
            jobs.Schedule<LocalRankJob>(j => j.Collect(checkId), TimeSpan.FromSeconds(60));
        }
        catch (Exception e) { await Break(checkId, e); }
    }

    [AutomaticRetry(Attempts = 0)]
    public async Task Collect(string checkId)
    {
        try
        {
            if (await Open(checkId) is not { } open) return;
            SetScope(open.Check);
            var waiting = await cache.Get<Dictionary<string, string>>(StateKey(checkId)) ?? [];
            var left = 0;
            await Parallel.ForEachAsync(open.Pending, new ParallelOptions { MaxDegreeOfParallelism = Together }, async (w, _) =>
            {
                if (!waiting.TryGetValue(w.PointId, out var task)) { await FailPoint(w.PointId, SearchFailed); return; }
                try
                {
                    var answer = await api.Collect(Read, task);
                    if (answer.Status == "pending") Interlocked.Increment(ref left);
                    else if (answer.Status == "failed") await FailPoint(w.PointId, SearchFailed);
                    else await Save(open.Tracker, w.PointId, w.ScanId, DataForSeo.Items(answer.Result).ToList());
                }
                catch (Exception e) { log.LogWarning("Reading local point {Point} failed, will try again: {Message}", w.PointId, e.Message); Interlocked.Increment(ref left); }
            });
            if (left > 0 && DateTime.UtcNow < Deadline(open.Check)) { jobs.Schedule<LocalRankJob>(j => j.Collect(checkId), TimeSpan.FromSeconds(60)); return; }
            await cache.Remove(StateKey(checkId));
            await Finish(checkId, TimedOut, null);
        }
        catch (Exception e) { await Break(checkId, e); }
    }

    // Points are saved side by side, so each gets its own database connection.
    async Task Save(LocalRankTracker tracker, string pointId, string scanId, List<JsonNode> items)
    {
        using var scope = scopes.CreateScope();
        var own = scope.ServiceProvider.GetRequiredService<SeoDb>();
        var rows = items.Select((r, i) =>
        {
            var rank = r["rank_absolute"].Int() ?? r["rank_group"].Int() ?? i + 1;
            var (cid, place) = (r["cid"].Text(), r["place_id"].Text());
            return (Rank: rank, Cid: cid, Place: place, Identity: cid is not null ? $"cid:{cid}" : place is not null ? $"place:{place}" : $"point:{pointId}:{rank}", Item: r);
        }).DistinctBy(r => r.Identity).ToList();
        await using var change = await own.Database.BeginTransactionAsync();
        foreach (var r in rows.OrderBy(r => r.Identity, StringComparer.Ordinal))
        {
            var (id, title, address, rating, reviews) = ($"{scanId}:{r.Identity}", r.Item["title"].Text() ?? "", r.Item["address"].Text(), r.Item["rating"]?["value"].Number(), r.Item["rating"]?["votes_count"].Int());
            await own.Database.ExecuteSqlAsync($"insert into local_rank_businesses (id, scan_id, identity, title, cid, place_id, address, rating, reviews) values ({id}, {scanId}, {r.Identity}, {title}, {r.Cid}, {r.Place}, {address}, {rating}, {reviews}) on conflict do nothing");
            await own.Database.ExecuteSqlAsync($"insert into local_rank_results (id, point_id, business_id, rank) values ({Guid.NewGuid().ToString()}, {pointId}, {id}, {r.Rank}) on conflict do nothing");
        }
        var target = rows.Where(r => (tracker.Cid is not null && r.Cid == tracker.Cid) || (tracker.PlaceId is not null && r.Place == tracker.PlaceId)).Select(r => (int?)r.Rank).FirstOrDefault();
        await own.LocalRankPoints.Where(p => p.Id == pointId && p.Status == "pending").ExecuteUpdateAsync(s => s.SetProperty(p => p.Status, "completed").SetProperty(p => p.Rank, target).SetProperty(p => p.ResultsCount, items.Count).SetProperty(p => p.CollectedAt, Clock.NowIso()));
        await change.CommitAsync();
    }

    async Task FailPoint(string id, string error)
    {
        using var scope = scopes.CreateScope();
        await scope.ServiceProvider.GetRequiredService<SeoDb>().LocalRankPoints.Where(p => p.Id == id && p.Status == "pending").ExecuteUpdateAsync(s => s.SetProperty(p => p.Status, "failed").SetProperty(p => p.Error, error));
    }

    /// <summary>Closes a check nothing is working on any more. Saved points stay.</summary>
    public Task Abandon(string checkId) => Finish(checkId, Stopped, Stopped);

    // Asked from searches running side by side, so it has its own connection.
    async Task<bool> Exists(string checkId)
    {
        using var scope = scopes.CreateScope();
        return await scope.ServiceProvider.GetRequiredService<SeoDb>().LocalRankChecks.AnyAsync(c => c.Id == checkId);
    }

    async Task Break(string checkId, Exception e)
    {
        if (!await Exists(checkId)) { log.LogInformation("Local check {Check} was deleted while it ran", checkId); return; }
        log.LogError(e, "Local check {Check} stopped", checkId);
        db.ChangeTracker.Clear();
        await Finish(checkId, Stopped, Stopped);
    }

    async Task Finish(string checkId, string pointError, string? error)
    {
        await db.LocalRankPoints.Where(p => p.Scan.CheckId == checkId && p.Status == "pending").ExecuteUpdateAsync(s => s.SetProperty(p => p.Status, "failed").SetProperty(p => p.Error, pointError));
        var now = Clock.NowIso();
        foreach (var scan in await db.LocalRankScans.Where(s => s.CheckId == checkId && (s.Status == "queued" || s.Status == "running")).Select(s => new { s.Id, Total = s.LocalRankPoints.Count, Done = s.LocalRankPoints.Count(p => p.Status == "completed") }).ToListAsync())
        {
            var status = Outcome(scan.Done, scan.Total, scan.Done > 0);
            await db.LocalRankScans.Where(s => s.Id == scan.Id).ExecuteUpdateAsync(s => s.SetProperty(x => x.Status, status).SetProperty(x => x.Error, status == "completed" ? null : error).SetProperty(x => x.CompletedAt, now));
        }
        var states = await db.LocalRankScans.Where(s => s.CheckId == checkId).Select(s => s.Status).ToListAsync();
        var result = Outcome(states.Count(s => s == "completed"), states.Count, states.Any(s => s is "completed" or "partial"));
        await db.LocalRankChecks.Where(c => c.Id == checkId && (c.Status == "queued" || c.Status == "running")).ExecuteUpdateAsync(s => s.SetProperty(x => x.Status, result).SetProperty(x => x.Error, result == "completed" ? null : error).SetProperty(x => x.CompletedAt, now));
    }
    static string Outcome(int done, int total, bool any) => done == total && done > 0 ? "completed" : any ? "partial" : "failed";

    [DisableConcurrentExecution(60)]
    public async Task StartDue()
    {
        var now = Clock.NowIso();
        var due = await db.LocalRankTrackers.AsNoTracking().Where(t => t.ScheduleInterval != "manual" && t.NextCheckAt != null && t.NextCheckAt.CompareTo(now) <= 0 && t.Project.ArchivedAt == null).OrderBy(t => t.NextCheckAt).Take(200).ToListAsync();
        var searches = 0;
        foreach (var t in due)
        {
            try
            {
                var keywords = await db.LocalRankKeywords.AsNoTracking().Where(k => k.TrackerId == t.Id && k.ArchivedAt == null).ToListAsync();
                var cost = keywords.Count * t.GridSize * t.GridSize;
                if (searches > 0 && searches + cost > SearchesPerTick) break;
                if (keywords.Count > 0 && await Running(t.Id) is not null) continue;
                var (next, reason) = (Schedule.After(t.ScheduleInterval, t.NextCheckAt!), keywords.Count == 0 ? "no_keywords" : null);
                // Claimed only if nobody changed the schedule meanwhile.
                if (await db.LocalRankTrackers.Where(x => x.Id == t.Id && x.NextCheckAt == t.NextCheckAt).ExecuteUpdateAsync(s => s.SetProperty(x => x.NextCheckAt, next).SetProperty(x => x.LastSkipReason, reason)) == 0 || keywords.Count == 0) continue;
                await Begin(t, keywords, "scheduled");
                searches += cost;
            }
            catch (Exception e) { log.LogError(e, "Starting the local check of {Tracker} failed", t.Id); db.ChangeTracker.Clear(); }
        }
    }
}
