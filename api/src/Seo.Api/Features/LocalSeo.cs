using System.ComponentModel.DataAnnotations;
using System.Text.Json.Nodes;
using Microsoft.EntityFrameworkCore;
using Seo.Api.Core;
using Seo.Api.Data;
using Seo.Api.Data.Entities;
using Seo.Api.Jobs;
using Seo.Api.Providers;

namespace Seo.Api.Features;

/// <summary>Where a business shows up on Google Maps when people search from different spots around it.</summary>
public class LocalSeo(SeoDb db, DataForSeo api, GoogleMaps maps, LocalRankJob job)
{
    public record Business([Required, MaxLength(300)] string Title, [MaxLength(64)] string? Cid, [MaxLength(256)] string? PlaceId, [MaxLength(1000)] string? Address, [Range(-85d, 85d)] double Latitude, [Range(-180d, 180d)] double Longitude);
    public record LookupInput([Required, MinLength(2), MaxLength(200)] string Query, [Required, MaxLength(200)] string LocationName);
    public record CreateInput([Required] Business Business, [Required, MaxLength(20)] string[] Keywords, [AllowedValues(3, 5)] int GridSize, [Range(0.25, 10d)] double SpacingKm, [AllowedValues(null, "daily", "weekly", "monthly", "manual")] string? ScheduleInterval, ScheduleTime? ScheduleTime);
    public record TrackerInput(Guid TrackerId);
    public record ScanInput(Guid ScanId);
    public record KeywordsInput(Guid TrackerId, [Required, MaxLength(20)] string[] Keywords);
    public record Area([AllowedValues(3, 5)] int GridSize, [Range(0.25, 10d)] double SpacingKm, [Range(-85d, 85d)] double Latitude, [Range(-180d, 180d)] double Longitude);
    public record Timing([Required, AllowedValues("daily", "weekly", "monthly", "manual")] string Interval, ScheduleTime? Time);
    public record SettingsInput(Guid TrackerId, Area? Area, Timing? Schedule);
    public record StartInput(Guid TrackerId, Guid RequestId, [Range(0, int.MaxValue)] int MaxCostCredits);
    public record Viewport([Range(0, 22)] double Zoom, [Range(-90d, 90d)] double North, [Range(-90d, 90d)] double South, [Range(-180d, 180d)] double East, [Range(-180d, 180d)] double West);
    public record ViewportInput([Required] Viewport Viewport);

    static string[] Clean(string[] keywords)
    {
        var clean = keywords.Select(k => (k ?? "").Trim()).Distinct().ToArray();
        return clean.All(k => k.Length is > 0 and <= 120) ? clean : throw AppError.Invalid("Each keyword needs 1 to 120 characters.");
    }

    static void CheckGrid(double latitude, double longitude, int size, double spacing)
    {
        if (LocalGrid.Points(latitude, longitude, size, spacing).Any(p => Math.Abs(p.Latitude) > 85 || Math.Abs(p.Longitude) > 180)) throw AppError.Invalid("This grid extends beyond the map. Choose a smaller grid or spacing.");
    }

    async Task<LocalRankTracker> Find(Ctx ctx, Guid id) => await db.LocalRankTrackers.FirstOrDefaultAsync(t => t.Id == id.ToString() && t.ProjectId == ctx.ProjectId) ?? throw AppError.Invalid("Local SEO tracker not found in this project.");

    async Task<LocalRankTracker> FindIdle(Ctx ctx, Guid id)
    {
        var tracker = await Find(ctx, id);
        return await job.Running(tracker.Id) is null ? tracker : throw AppError.Invalid("Wait for the current check to finish before changing this business.");
    }

    static object Shape(LocalRankTracker t) => new { t.Id, t.ProjectId, t.Title, t.Address, t.Cid, t.PlaceId, t.Latitude, t.Longitude, t.GridSize, t.SpacingKm, t.LanguageCode, t.CreatedAt, t.ScheduleInterval, t.NextCheckAt, t.LastSkipReason };
    static object Shape(LocalRankCheck c) => new { c.Id, c.ProjectId, c.TrackerId, c.Status, c.Error, c.CreatedAt, c.CompletedAt, c.Trigger };
    static object Shape(LocalRankKeyword k) => new { k.Id, k.TrackerId, k.Keyword, k.ArchivedAt };

    IQueryable<LocalRankKeyword> Active(string trackerId) => db.LocalRankKeywords.AsNoTracking().Where(k => k.TrackerId == trackerId && k.ArchivedAt == null).OrderBy(k => k.Keyword);

    [Rpc("local-seo/listLocalTrackers")]
    public async Task<object> List(Ctx ctx) => (await db.LocalRankTrackers.AsNoTracking().Where(t => t.ProjectId == ctx.ProjectId).OrderByDescending(t => t.CreatedAt).ToListAsync()).Select(Shape);

    [Rpc("local-seo/lookupLocalBusiness")]
    public async Task<object> Lookup(Ctx ctx, LookupInput input)
    {
        var tracked = await db.RankTrackingKeywords.Where(k => k.Config.ProjectId == ctx.ProjectId && k.Config.IsActive).GroupBy(k => k.Keyword).OrderByDescending(g => g.Max(k => k.SearchVolume) ?? 0).Select(g => g.Key).Take(5).ToListAsync();
        var found = DataForSeo.Items(await api.Result("/v3/serp/google/maps/live/advanced", new { keyword = input.Query.Trim(), location_name = input.LocationName.Trim(), language_code = ctx.Project.LanguageCode, device = "desktop", depth = LocalGrid.Depth, search_places = false }, true));
        return found.Where(r => r["type"].Text() == "maps_search" && r["title"].Text() is { Length: > 0 } && (r["cid"].Text() ?? r["place_id"].Text()) is not null && r["latitude"].Number() is not null && r["longitude"].Number() is not null).Select(r =>
        {
            var category = r["category"].Text();
            var kind = category?.Trim().ToLowerInvariant();
            string[] own = string.IsNullOrEmpty(kind) ? [] : [kind, $"{kind} near me"];
            return new
            {
                business = new Business(r["title"].Text()!, r["cid"].Text(), r["place_id"].Text(), r["address"].Text(), r["latitude"].Number()!.Value, r["longitude"].Number()!.Value),
                category, rating = r["rating"]?["value"].Number(), reviews = r["rating"]?["votes_count"].Int(), suggestedKeywords = tracked.Concat(own).Distinct().Take(5),
            };
        });
    }

    [Rpc("local-seo/createLocalTracker")]
    public async Task<object> Create(Ctx ctx, CreateInput input)
    {
        var (b, interval) = (input.Business, input.ScheduleInterval ?? "manual");
        if (b.Cid is null && b.PlaceId is null) throw AppError.Invalid("Choose a Google Maps listing with a CID or place ID.");
        CheckGrid(b.Latitude, b.Longitude, input.GridSize, input.SpacingKm);
        var tracker = new LocalRankTracker
        {
            Id = Guid.NewGuid().ToString(), ProjectId = ctx.ProjectId, Title = b.Title.Trim(), Address = b.Address, Cid = b.Cid, PlaceId = b.PlaceId, Latitude = b.Latitude, Longitude = b.Longitude,
            GridSize = input.GridSize, SpacingKm = input.SpacingKm, LanguageCode = ctx.Project.LanguageCode, CreatedAt = Clock.NowIso(), ScheduleInterval = interval, NextCheckAt = Schedule.First(interval, input.ScheduleTime),
        };
        db.Add(tracker);
        db.AddRange(Clean(input.Keywords).Select(k => new LocalRankKeyword { Id = Guid.NewGuid().ToString(), TrackerId = tracker.Id, Keyword = k }));
        await db.SaveChangesAsync();
        return Shape(tracker);
    }

    static int Credits(int searches) => (int)Math.Ceiling(Math.Round(searches * LocalGrid.LivePrice * 1000, 6));

    [Rpc("local-seo/getLocalTracker")]
    public async Task<object> Get(Ctx ctx, TrackerInput input)
    {
        var tracker = await Find(ctx, input.TrackerId);
        await job.Running(tracker.Id);
        var keywords = await Active(tracker.Id).ToListAsync();
        var checks = await db.LocalRankChecks.AsNoTracking().Where(c => c.TrackerId == tracker.Id).OrderByDescending(c => c.CreatedAt).Take(14).ToListAsync();
        var ids = checks.Select(c => c.Id).ToArray();
        var scans = await db.LocalRankScans.AsNoTracking().Where(s => ids.Contains(s.CheckId)).OrderByDescending(s => s.CreatedAt).ThenBy(s => s.Keyword.Keyword)
            .Select(s => new
            {
                s.Id, s.CheckId, s.ProjectId, s.TrackerId, s.KeywordId, s.Keyword.Keyword, s.Status, s.Error, s.CreatedAt, s.CompletedAt,
                Total = s.LocalRankPoints.Count, Completed = s.LocalRankPoints.Count(p => p.Status == "completed"), Found = s.LocalRankPoints.Count(p => p.Rank != null),
                Top3 = s.LocalRankPoints.Count(p => p.Rank <= 3), Ranks = s.LocalRankPoints.Sum(p => p.Rank ?? 0),
            }).ToListAsync();
        var searches = keywords.Count * tracker.GridSize * tracker.GridSize;
        return new
        {
            tracker = Shape(tracker), keywords = keywords.Select(Shape), checks = checks.Select(Shape),
            scans = scans.Select(s => new
            {
                s.Id, s.CheckId, s.ProjectId, s.TrackerId, s.KeywordId, s.Keyword, s.Status, s.Error, s.CreatedAt, s.CompletedAt,
                Summary = new { s.Total, s.Completed, s.Found, s.Top3, Top3Percent = s.Completed > 0 ? (int?)Math.Round(100.0 * s.Top3 / s.Completed, MidpointRounding.AwayFromZero) : null, AverageRank = s.Found > 0 ? (double?)Math.Round((double)s.Ranks / s.Found, 1) : null },
            }),
            estimate = new { costCredits = Credits(searches), costUsd = searches * LocalGrid.LivePrice, keywords = keywords.Count, points = tracker.GridSize * tracker.GridSize, searches },
        };
    }

    [Rpc("local-seo/updateLocalKeywords")]
    public async Task UpdateKeywords(Ctx ctx, KeywordsInput input)
    {
        var tracker = await FindIdle(ctx, input.TrackerId);
        var wanted = Clean(input.Keywords);
        var existing = await db.LocalRankKeywords.Where(k => k.TrackerId == tracker.Id).ToListAsync();
        // Removed keywords are archived so their past maps stay readable.
        foreach (var k in existing) k.ArchivedAt = wanted.Contains(k.Keyword) ? null : k.ArchivedAt ?? Clock.NowIso();
        db.AddRange(wanted.Except(existing.Select(k => k.Keyword)).Select(k => new LocalRankKeyword { Id = Guid.NewGuid().ToString(), TrackerId = tracker.Id, Keyword = k }));
        if (wanted.Length > 0 && tracker.LastSkipReason == "no_keywords") tracker.LastSkipReason = null;
        await db.SaveChangesAsync();
    }

    [Rpc("local-seo/updateLocalSettings")]
    public async Task UpdateSettings(Ctx ctx, SettingsInput input)
    {
        if (input is { Area: null, Schedule: null }) throw AppError.Invalid("Choose an area or schedule to change.");
        var t = input.Area is null ? await Find(ctx, input.TrackerId) : await FindIdle(ctx, input.TrackerId);
        if (input.Area is { } a)
        {
            CheckGrid(a.Latitude, a.Longitude, a.GridSize, a.SpacingKm);
            (t.GridSize, t.SpacingKm, t.Latitude, t.Longitude) = (a.GridSize, a.SpacingKm, a.Latitude, a.Longitude);
        }
        if (input.Schedule is { } s)
        {
            if (s.Time is not null || s.Interval != t.ScheduleInterval || t.NextCheckAt is null) t.NextCheckAt = Schedule.First(s.Interval, s.Time);
            (t.ScheduleInterval, t.LastSkipReason) = (s.Interval, null);
        }
        await db.SaveChangesAsync();
    }

    [Rpc("local-seo/getScheduledLocalChecksPaused", Scope.User)]
    public bool Paused() => false;

    [Rpc("local-seo/deleteLocalTracker")]
    public async Task<object> Delete(Ctx ctx, TrackerInput input)
    {
        var tracker = await Find(ctx, input.TrackerId);
        if (await job.Running(tracker.Id) is not null) return new { deleted = false, reason = "A rank check is still running for this place. Wait for it to finish, then delete." };
        await db.LocalRankTrackers.Where(t => t.Id == tracker.Id).ExecuteDeleteAsync();
        return new { deleted = true };
    }

    [Rpc("local-seo/startLocalCheck")]
    public async Task<object> Start(Ctx ctx, StartInput input)
    {
        var tracker = await Find(ctx, input.TrackerId);
        var keywords = await Active(tracker.Id).ToListAsync();
        if (keywords.Count == 0) throw AppError.Invalid("Add keywords before checking rankings.");
        // The same request sent twice must not pay twice.
        if (await db.LocalRankChecks.AsNoTracking().FirstOrDefaultAsync(c => c.Id == input.RequestId.ToString() && c.ProjectId == ctx.ProjectId) is { } same) return Shape(same);
        if (await job.Running(tracker.Id) is { } running) return Shape(running);
        if (Credits(keywords.Count * tracker.GridSize * tracker.GridSize) > input.MaxCostCredits) throw AppError.Invalid("The check estimate changed. Review the new cost before checking rankings.");
        return Shape(await job.Begin(tracker, keywords, "manual", input.RequestId.ToString()));
    }

    [Rpc("local-seo/getLocalScan")]
    public async Task<object> Scan(Ctx ctx, ScanInput input)
    {
        var id = input.ScanId.ToString();
        var trackerId = await db.LocalRankScans.Where(s => s.Id == id && s.ProjectId == ctx.ProjectId).Select(s => s.TrackerId).FirstOrDefaultAsync() ?? throw AppError.Invalid("Local SEO scan not found in this project.");
        await job.Running(trackerId);
        return new
        {
            scan = await db.LocalRankScans.Where(s => s.Id == id).Select(s => new { s.Id, s.CheckId, s.ProjectId, s.TrackerId, s.KeywordId, s.Keyword.Keyword, s.Status, s.Error, s.CreatedAt, s.CompletedAt }).SingleAsync(),
            points = await db.LocalRankPoints.Where(p => p.ScanId == id).OrderBy(p => p.Row).ThenBy(p => p.Col).Select(p => new { p.Id, p.ScanId, p.Row, p.Col, p.Latitude, p.Longitude, p.Status, p.Rank, p.ResultsCount, p.Error, p.CollectedAt }).ToListAsync(),
            results = await db.LocalRankResults.Where(r => r.Point.ScanId == id).OrderBy(r => r.PointId).ThenBy(r => r.Rank).Select(r => new { r.PointId, r.Business.Id, r.Business.Title, r.Business.Cid, r.Business.PlaceId, r.Business.Address, r.Business.Rating, r.Business.Reviews, r.Rank }).ToListAsync(),
        };
    }

    /// <summary>Which map pictures to draw: Google's when a key is saved, otherwise OpenStreetMap's, straight from the browser.</summary>
    [Rpc("google-maps/getMapSource")]
    public object MapSource(Ctx ctx) => new { google = maps.Key is not null, tileUrl = maps.OpenStreetMapTiles };

    [Rpc("google-maps/getLocalMapCopyright")]
    public Task<string> Copyright(Ctx ctx, ViewportInput input) => maps.Copyright(input.Viewport.Zoom, input.Viewport.North, input.Viewport.South, input.Viewport.East, input.Viewport.West);

    public static void Map(WebApplication app) => app.MapGet("/api/local-seo/maps/{projectId}/{z:int}/{x:int}/{y:int}", async (string projectId, int z, int x, int y, HttpContext http, Auth.CallerService callers, GoogleMaps maps) =>
    {
        http.Response.Headers.CacheControl = "private, no-store";
        if (http.Request.Headers["Sec-Fetch-Site"] == "cross-site") throw new AppError("FORBIDDEN");
        if (z is < 0 or > 22 || x < 0 || y < 0 || x >= 1 << z || y >= 1 << z) throw AppError.Invalid("Invalid map tile.");
        CostScope.Current = await callers.Resolve(http, projectId, true);
        await maps.Tile(http, z, x, y);
    });
}
