using System.ComponentModel.DataAnnotations;
using System.Globalization;
using System.Text.RegularExpressions;
using Microsoft.EntityFrameworkCore;
using Seo.Api.Core;
using Seo.Api.Data;
using Seo.Api.Data.Entities;
using Seo.Api.Jobs;
using Seo.Api.Providers;

namespace Seo.Api.Features;

/// <summary>Trackers that follow a site's Google positions over time.</summary>
public partial class RankTracking(SeoDb db, KeywordData data, DataForSeo api, RankCheckJob checks, ILogger<RankTracking> log)
{
    public const int MaxKeywords = 5000;
    public record ConfigInput([Required] string ConfigId);
    public record CreateInput([Required, MaxLength(255)] string Domain, int? LocationCode, string? LanguageCode, [MaxLength(200)] string? LocationName,
        [AllowedValues(null, "both", "desktop", "mobile")] string? Devices, [Range(10, 100)] int SerpDepth, [AllowedValues(null, "daily", "weekly", "monthly", "manual")] string? ScheduleInterval,
        ScheduleTime? ScheduleTime, string? CopyKeywordsFromConfigId);
    public record UpdateInput([Required] string ConfigId, [MaxLength(255)] string? Domain, int? LocationCode, string? LanguageCode, string? LocationName,
        [AllowedValues(null, "both", "desktop", "mobile")] string? Devices, [Range(10, 100)] int? SerpDepth, [AllowedValues(null, "daily", "weekly", "monthly", "manual")] string? ScheduleInterval,
        ScheduleTime? ScheduleTime, bool? IsActive);
    public record TriggerInput([Required] string ConfigId, int? MaxCostCredits, [MaxLength(MaxKeywords)] string[]? KeywordIds);
    public record ResultsInput([Required] string ConfigId, [AllowedValues("1d", "7d", "30d", "90d")] string ComparePeriod = "7d");
    public record PreviewInput(string? ConfigId, int LocationCode, [Required] string Devices, [Range(10, 100)] int SerpDepth);
    public record AddInput([Required] string ConfigId, [Required, MinLength(1), MaxLength(MaxKeywords)] string[] Keywords, bool MatchCase = false);
    public record KeywordsInput([Required] string ConfigId, [Required, MinLength(1), MaxLength(MaxKeywords)] string[] KeywordIds);
    public record PinInput([Required] string ConfigId, [Required, MinLength(1), MaxLength(MaxKeywords)] string[] KeywordIds, bool Pinned);
    public record HistoryInput([Required] string ConfigId, [Required] string TrackingKeywordId, [Range(1, 730)] int SinceDays = 365);
    public record TrendInput([Required] string ConfigId, [AllowedValues("desktop", "mobile")] string Device, [Range(1, 730)] int SinceDays = 365);
    public record MatrixInput([Required] string ConfigId, [AllowedValues("desktop", "mobile")] string Device, [Range(1, 26)] int RunLimit = 12);

    public record ConfigView(string Id, string ProjectId, string Domain, int LocationCode, string LanguageCode, string? LocationName, string Devices, int SerpDepth, string ScheduleInterval,
        bool IsActive, string? LastCheckedAt, string? NextCheckAt, string? LastSkipReason, string CreatedAt);
    static ConfigView View(RankTrackingConfig c) => new(c.Id, c.ProjectId, c.Domain, c.LocationCode, c.LanguageCode, c.LocationName, c.Devices, Math.Clamp(c.SerpDepth, 10, 100), c.ScheduleInterval,
        c.IsActive, c.LastCheckedAt, c.NextCheckAt, c.LastSkipReason, c.CreatedAt);

    public async Task<RankTrackingConfig> Find(Ctx ctx, string id) =>
        await db.RankTrackingConfigs.FirstOrDefaultAsync(c => c.Id == id && c.ProjectId == ctx.ProjectId) ?? throw new AppError("NOT_FOUND", "Rank tracking config not found");

    [Rpc("rank-tracking/getRankTrackingConfigs")]
    public async Task<List<ConfigView>> List(Ctx ctx) =>
        (await db.RankTrackingConfigs.AsNoTracking().Where(c => c.ProjectId == ctx.ProjectId && c.IsActive).OrderBy(c => c.CreatedAt).ToListAsync()).Select(View).ToList();

    [Rpc("rank-tracking/getRankTrackingConfigSummaries")]
    public async Task<object> Summaries(Ctx ctx)
    {
        var configs = await List(ctx);
        var ids = configs.Select(c => c.Id).ToArray();
        var counts = await db.RankTrackingKeywords.Where(k => ids.Contains(k.ConfigId)).GroupBy(k => k.ConfigId).Select(g => new { g.Key, Count = g.Count() }).ToDictionaryAsync(g => g.Key, g => g.Count);
        var runs = await db.RankCheckRuns.FromSql($"select distinct on (config_id) * from rank_check_runs where config_id = any({ids}) order by config_id, started_at desc").AsNoTracking().ToDictionaryAsync(r => r.ConfigId);
        return configs.Select(c => (c, run: runs.GetValueOrDefault(c.Id))).Select(x => new
        {
            x.c.Id, x.c.ProjectId, x.c.Domain, x.c.LocationCode, x.c.LanguageCode, x.c.LocationName, x.c.Devices, x.c.SerpDepth, x.c.ScheduleInterval, x.c.IsActive, x.c.LastCheckedAt, x.c.NextCheckAt,
            x.c.LastSkipReason, x.c.CreatedAt, KeywordCount = counts.GetValueOrDefault(x.c.Id), LastRunCompletedAt = x.run?.CompletedAt, LastRunIncomplete = !string.IsNullOrEmpty(x.run?.ErrorMessage),
            CheckRunning = x.run?.Status is "pending" or "running",
        });
    }

    [Rpc("rank-tracking/getScheduledRankChecksPaused", Scope.User)]
    public bool Paused() => false;

    [Rpc("rank-tracking/createRankTrackingConfig")]
    public Task<object> Create(Ctx ctx, CreateInput input) => Create(ctx, input, true);
    public async Task<object> Create(Ctx ctx, CreateInput input, bool check)
    {
        if (input.SerpDepth % 10 != 0) throw AppError.Invalid("Depth goes in steps of 10.");
        var domain = Targets.Domain(input.Domain);
        var (location, language) = Markets.Resolve(input.LocationCode, input.LanguageCode, ctx.Project.LocationCode, ctx.Project.LanguageCode);
        if (!Markets.Locations.ContainsKey(location)) throw AppError.Invalid("Unsupported country");
        if (!Markets.Languages.ContainsKey(language)) throw AppError.Invalid("Unsupported language code");
        var interval = input.ScheduleInterval ?? "weekly";
        var next = Schedule.First(interval, input.ScheduleTime);
        if (input.LocationName is { } place && await api.LocationProblem(place, language) is { } problem)
            throw AppError.Invalid(DataForSeo.InvalidField(problem) == "location_name" ? $"\"{place}\" is not a Google location name. Pick one from the list." : $"DataForSEO rejected this tracker: {problem}");
        var config = await db.RankTrackingConfigs.FirstOrDefaultAsync(c => c.ProjectId == ctx.ProjectId && c.Domain == domain && c.LocationCode == location && c.LanguageCode == language && c.LocationName == input.LocationName);
        if (config is { IsActive: true }) throw AppError.Invalid($"This domain + {(input.LocationName is null ? "country" : "city")} + language combination is already being tracked");
        // An archived tracker comes back with its history.
        if (config is null) db.Add(config = new() { Id = Guid.NewGuid().ToString(), ProjectId = ctx.ProjectId, Domain = domain, LocationCode = location, LanguageCode = language, LocationName = input.LocationName });
        (config.IsActive, config.Devices, config.SerpDepth, config.ScheduleInterval, config.NextCheckAt, config.LastSkipReason) = (true, input.Devices ?? "both", input.SerpDepth, interval, next, null);
        var (copied, over) = (0, (object?)null);
        if (input.CopyKeywordsFromConfigId is { } source && source != config.Id)
        {
            await Find(ctx, source);
            var from = await db.RankTrackingKeywords.AsNoTracking().Where(k => k.ConfigId == source).OrderBy(k => k.CreatedAt).ToListAsync();
            var added = await NewKeywords(config, from.Select(k => (k.Keyword, k.MatchCase, k.PinnedAt)));
            (copied, over) = (added.Rows.Count, added.OverLimit);
        }
        await db.SaveChangesAsync();
        await db.Entry(config).ReloadAsync();
        var auto = check ? await AutoCheck(config, null) : null;
        if (copied > 0) await TryRefresh(ctx, config.Id);
        var v = View(config);
        return new
        {
            v.Id, v.ProjectId, v.Domain, v.LocationCode, v.LanguageCode, v.LocationName, v.Devices, v.SerpDepth, v.ScheduleInterval, v.IsActive, v.LastCheckedAt, v.NextCheckAt, v.LastSkipReason, v.CreatedAt,
            CopiedKeywords = copied, OverLimit = over, CheckScheduledSoon = auto == "scheduled_soon",
        };
    }

    [Rpc("rank-tracking/updateRankTrackingConfig")]
    public async Task<object> Update(Ctx ctx, UpdateInput input)
    {
        var config = await Find(ctx, input.ConfigId);
        if (input.LocationCode is { } l && l != config.LocationCode || input.LanguageCode is { } g && g != config.LanguageCode || input.LocationName is { } n && n != config.LocationName)
            throw AppError.Invalid("Location and language can't be changed on an existing tracker. Add a new location to track somewhere else.");
        if (input.Domain is not null) config.Domain = Targets.Domain(input.Domain);
        config.Devices = input.Devices ?? config.Devices;
        config.SerpDepth = input.SerpDepth ?? config.SerpDepth;
        config.IsActive = input.IsActive ?? config.IsActive;
        var interval = input.ScheduleInterval ?? config.ScheduleInterval;
        if (input.ScheduleTime is not null || interval != config.ScheduleInterval || interval != "manual" && config.NextCheckAt is null)
            (config.ScheduleInterval, config.NextCheckAt) = (interval, Schedule.First(interval, input.ScheduleTime));
        await db.SaveChangesAsync();
        return new { Success = true };
    }

    [Rpc("rank-tracking/triggerRankCheck")]
    public async Task<object> Trigger(Ctx ctx, TriggerInput input)
    {
        var config = await Find(ctx, input.ConfigId);
        var keywords = await db.RankTrackingKeywords.Where(k => k.ConfigId == config.Id).Select(k => k.Keyword).ToListAsync();
        if (keywords.Count == 0) throw AppError.Invalid("No keywords to track. Add keywords to this domain first.");
        if (input.MaxCostCredits is { } max && Cost(keywords, config.Devices, config.SerpDepth).Credits is var now && now > max)
            throw AppError.Invalid($"This check now costs up to {now} credits, above the approved maximum of {max}. Review the updated estimate before starting a check.");
        return await checks.Begin(config, input.KeywordIds is { Length: > 0 } ids ? ids.Length : keywords.Count, input.KeywordIds) is { } run
            ? new { Ok = true, RunId = run }
            : new { Ok = false, Reason = "already_running", BlockingRunId = await db.RankCheckRuns.Where(r => r.ConfigId == config.Id && (r.Status == "pending" || r.Status == "running")).Select(r => r.Id).FirstOrDefaultAsync() };
    }

    /// <summary>Checks new keywords right away, unless the schedule gets to them within the hour.</summary>
    async Task<string> AutoCheck(RankTrackingConfig config, string[]? only)
    {
        if (config.NextCheckAt is { } at && Schedule.Parse(at) - DateTime.UtcNow <= TimeSpan.FromHours(1)) return "scheduled_soon";
        var count = only?.Length ?? await db.RankTrackingKeywords.CountAsync(k => k.ConfigId == config.Id);
        return count == 0 ? "no_keywords" : await checks.Begin(config, count, only) is null ? "already_running" : "started";
    }

    async Task TryRefresh(Ctx ctx, string configId)
    {
        try { await RefreshMetrics(ctx, new(configId)); }
        catch (AppError e) { log.LogWarning("Search volumes were not fetched: {Message}", e.Message); }
    }

    [Rpc("rank-tracking/addTrackingKeywords")]
    public Task<object> Add(Ctx ctx, AddInput input) => Add(ctx, input, true);
    public async Task<object> Add(Ctx ctx, AddInput input, bool check)
    {
        if (input.Keywords.Any(k => k.Length > 200)) throw AppError.Invalid("A keyword can have up to 200 characters.");
        var config = await Find(ctx, input.ConfigId);
        var (rows, over) = await NewKeywords(config, input.Keywords.Select(k => (k, input.MatchCase, (string?)null)));
        await db.SaveChangesAsync();
        var ids = rows.Select(r => r.Id).ToArray();
        var auto = check && ids.Length > 0 ? await AutoCheck(config, ids) : null;
        if (ids.Length > 0) await TryRefresh(ctx, config.Id);
        var all = await db.RankTrackingKeywords.Where(k => k.ConfigId == config.Id).Select(k => k.Keyword).ToListAsync();
        return new
        {
            Added = ids.Length, AddedIds = ids, OverLimit = over, CheckTriggered = auto == "started", CheckScheduledSoon = auto == "scheduled_soon",
            ScheduledEstimate = config.ScheduleInterval == "manual" || ids.Length == 0 ? null : Scheduled(all, config.Devices, config.SerpDepth, config.ScheduleInterval),
        };
    }

    async Task<(List<RankTrackingKeyword> Rows, object? OverLimit)> NewKeywords(RankTrackingConfig config, IEnumerable<(string Text, bool MatchCase, string? PinnedAt)> wanted)
    {
        var have = (await db.RankTrackingKeywords.Where(k => k.ConfigId == config.Id).Select(k => k.Keyword).ToListAsync()).ToHashSet();
        var before = have.Count;
        var culture = CultureInfo.GetCultureInfo(config.LanguageCode);
        var rows = new List<RankTrackingKeyword>();
        foreach (var (text, matchCase, pinned) in wanted)
        {
            var clean = string.Join(' ', text.Split((char[]?)null, StringSplitOptions.RemoveEmptyEntries));
            var keyword = matchCase ? clean : clean.ToLower(culture);
            if (keyword == "" || !matchCase && have.Contains(clean.ToLowerInvariant()) || !have.Add(keyword)) continue;
            rows.Add(new() { Id = Guid.NewGuid().ToString(), ConfigId = config.Id, Keyword = keyword, MatchCase = matchCase, PinnedAt = pinned });
        }
        var room = Math.Max(0, MaxKeywords - before);
        db.RankTrackingKeywords.AddRange(rows.Take(room));
        return (rows.Take(room).ToList(), rows.Count > room ? new { Limit = MaxKeywords, NotAdded = rows.Count - room } : null);
    }

    [Rpc("rank-tracking/removeTrackingKeywords")]
    public async Task<object> Remove(Ctx ctx, KeywordsInput input)
    {
        await Find(ctx, input.ConfigId);
        var rows = await db.RankTrackingKeywords.Where(k => k.ConfigId == input.ConfigId && input.KeywordIds.Contains(k.Id)).ToListAsync();
        db.RemoveRange(rows);
        await db.SaveChangesAsync();
        return new { Removed = rows.Count, RemovedIds = rows.Select(r => r.Id) };
    }

    [Rpc("rank-tracking/setTrackingKeywordsPinned")]
    public async Task<object> Pin(Ctx ctx, PinInput input)
    {
        await Find(ctx, input.ConfigId);
        var rows = await db.RankTrackingKeywords.Where(k => k.ConfigId == input.ConfigId && input.KeywordIds.Contains(k.Id)).ToListAsync();
        foreach (var row in rows) row.PinnedAt = input.Pinned ? Clock.NowIso() : null;
        await db.SaveChangesAsync();
        return new { Updated = rows.Count, UpdatedIds = rows.Select(r => r.Id) };
    }

    [Rpc("rank-tracking/refreshTrackingKeywordMetrics")]
    public async Task<object> RefreshMetrics(Ctx ctx, ConfigInput input)
    {
        var config = await Find(ctx, input.ConfigId);
        var rows = await db.RankTrackingKeywords.Where(k => k.ConfigId == config.Id).ToListAsync();
        if (rows.Count == 0) return new { Updated = 0 };
        var found = (await data.Metrics(rows.Select(r => KeywordData.Normalize(r.Keyword)).Distinct().ToList(), config.LocationCode, Markets.KeywordLanguage(config.LocationCode, config.LanguageCode), config.LocationName))
            .DistinctBy(m => m.Keyword).ToDictionary(m => m.Keyword);
        var updated = 0;
        foreach (var row in rows)
        {
            if (!found.TryGetValue(KeywordData.Normalize(row.Keyword), out var m)) continue;
            (row.SearchVolume, row.KeywordDifficulty, row.Cpc, row.MetricsFetchedAt) = (m.SearchVolume, m.KeywordDifficulty, (float?)m.Cpc, Clock.NowIso());
            updated++;
        }
        await db.SaveChangesAsync();
        return new { Updated = updated };
    }

    // Google counts these as search operators, and the provider charges five times as much for them.
    [GeneratedRegex("(allinanchor|allintext|allintitle|allinurl|cache|define|definition|filetype|id|inanchor|info|intext|intitle|inurl|link|site):", RegexOptions.IgnoreCase)] private static partial Regex Operators();

    /// <summary>The most a check can cost: every result read twice. One credit is a tenth of a cent.</summary>
    public static (double Usd, int Credits) Cost(IReadOnlyCollection<string> keywords, string devices, int depth)
    {
        var perRead = 2 * 0.0006 + (depth / 10 - 1) * 0.00045;
        var usd = keywords.Sum(k => perRead * (Operators().IsMatch(k) ? 5 : 1)) * (devices == "both" ? 2 : 1) * 2;
        return (usd, (int)Math.Ceiling(Math.Round(usd * 1000, 6)));
    }
    public static object Scheduled(IReadOnlyCollection<string> keywords, string devices, int depth, string interval)
    {
        var (usd, credits) = Cost(keywords, devices, depth);
        var times = Schedule.PerMonth(interval);
        return new { ScheduleInterval = interval, CostUsd = usd, CostCredits = credits, ChecksPerMonth = times, MonthlyCostUsd = usd * times, MonthlyCostCredits = credits * times };
    }

    [Rpc("rank-tracking/estimateRankCheckCost")]
    public async Task<object> Estimate(Ctx ctx, ConfigInput input)
    {
        var config = await Find(ctx, input.ConfigId);
        var keywords = await db.RankTrackingKeywords.Where(k => k.ConfigId == config.Id).Select(k => k.Keyword).ToListAsync();
        var (usd, credits) = Cost(keywords, config.Devices, config.SerpDepth);
        var devices = config.Devices == "both" ? 2 : 1;
        return new
        {
            CostUsd = usd, CostCredits = credits, KeywordCount = keywords.Count, DevicesCount = devices, TotalChecks = keywords.Count * devices, ExistingKeywordCount = keywords.Count, AdditionalKeywordCount = 0,
            ScheduledEstimate = config.ScheduleInterval == "manual" ? null : Scheduled(keywords, config.Devices, config.SerpDepth, config.ScheduleInterval),
        };
    }

    [Rpc("rank-tracking/previewRankCheckCost")]
    public async Task<object> Preview(Ctx ctx, PreviewInput input)
    {
        List<string> keywords = [];
        if (input.ConfigId is not null) { await Find(ctx, input.ConfigId); keywords = await db.RankTrackingKeywords.Where(k => k.ConfigId == input.ConfigId).Select(k => k.Keyword).ToListAsync(); }
        double Usd(IReadOnlyCollection<string> list) => Cost(list, input.Devices, input.SerpDepth).Usd;
        return keywords.Count > 0 ? new { KeywordCount = keywords.Count, PerCheck = Usd(keywords), PerScheduledCheck = Usd(keywords) }
            : new { KeywordCount = 0, PerCheck = Usd([""]), PerScheduledCheck = Usd(Enumerable.Repeat("", 50).ToArray()) };
    }

    [Rpc("rank-tracking/getLatestRankRun")]
    public async Task<object?> LatestRun(Ctx ctx, ConfigInput input)
    {
        await Find(ctx, input.ConfigId);
        var r = await db.RankCheckRuns.AsNoTracking().Where(r => r.ConfigId == input.ConfigId).OrderByDescending(r => r.StartedAt).FirstOrDefaultAsync();
        return r is null ? null : new
        {
            r.Id, r.Status, r.KeywordsTotal, r.KeywordsChecked, r.IsSubsetRun, r.ErrorMessage, r.StartedAt, r.CompletedAt,
            IsDelayed = r is { Status: "running", KeywordsChecked: 0 } && DateTime.UtcNow - Schedule.Parse(r.StartedAt) > TimeSpan.FromHours(1), MaybeStale = false, StaleReason = (string?)null,
        };
    }

    public record DeviceResult(int? Position, int? PreviousPosition, string? RankingUrl, string[] SerpFeatures, string? CheckedAt);
    public record ResultRow(string TrackingKeywordId, string Keyword, bool MatchCase, bool Pinned, int? SearchVolume, int? KeywordDifficulty, float? Cpc, DeviceResult Desktop, DeviceResult Mobile);
    public record ResultRun(string Id, string? LastCheckedAt, string? CompletedAt, string Status, string? ErrorMessage);
    public record Results(List<ResultRow> Rows, ResultRun? Run);

    [Rpc("rank-tracking/getLatestRankResults")]
    public async Task<Results> Latest(Ctx ctx, ResultsInput input)
    {
        await Find(ctx, input.ConfigId);
        var since = Clock.Iso(DateTime.UtcNow.AddDays(-int.Parse(input.ComparePeriod[..^1])));
        var keywords = await db.RankTrackingKeywords.AsNoTracking().Where(k => k.ConfigId == input.ConfigId).OrderBy(k => k.CreatedAt).ThenBy(k => k.Id).ToListAsync();
        var now = await db.RankSnapshots.FromSql($"""
            select distinct on (s.tracking_keyword_id, s.device) s.* from rank_snapshots s join rank_check_runs r on r.id = s.run_id
            where r.config_id = {input.ConfigId} and r.status = 'completed' order by s.tracking_keyword_id, s.device, s.checked_at desc
            """).AsNoTracking().ToListAsync();
        // The last check before the period, or the first one ever for keywords added since.
        var before = await db.RankSnapshots.FromSql($"""
            select distinct on (s.tracking_keyword_id, s.device) s.* from rank_snapshots s join rank_check_runs r on r.id = s.run_id
            where r.config_id = {input.ConfigId} and r.status = 'completed' order by s.tracking_keyword_id, s.device, (s.checked_at <= {since}) desc,
              case when s.checked_at <= {since} then s.checked_at end desc, s.checked_at asc
            """).AsNoTracking().ToListAsync();
        var current = now.ToDictionary(s => (s.TrackingKeywordId, s.Device));
        var previous = before.ToDictionary(s => (s.TrackingKeywordId, s.Device), s => s.Position);
        DeviceResult Device(string id, string device)
        {
            var was = previous.GetValueOrDefault((id, device));
            return current.TryGetValue((id, device), out var s) ? new(s.Position, was, s.Url, Json.Read<string[]>(s.SerpFeatures) ?? [], s.CheckedAt) : new(null, was, null, [], null);
        }
        var run = await db.RankCheckRuns.AsNoTracking().Where(r => r.ConfigId == input.ConfigId).OrderByDescending(r => r.StartedAt).FirstOrDefaultAsync();
        return new(keywords.Select(k => new ResultRow(k.Id, k.Keyword, k.MatchCase, k.PinnedAt is not null, k.SearchVolume, k.KeywordDifficulty, k.Cpc, Device(k.Id, "desktop"), Device(k.Id, "mobile"))).ToList(),
            run is null ? null : new(run.Id, now.Max(s => s.CheckedAt), run.CompletedAt, run.Status, run.Status is "completed" or "failed" ? run.ErrorMessage : null));
    }

    [Rpc("rank-tracking/getRankKeywordHistory")]
    public async Task<object> History(Ctx ctx, HistoryInput input)
    {
        await Find(ctx, input.ConfigId);
        var since = Clock.Iso(DateTime.UtcNow.AddDays(-input.SinceDays));
        return await db.RankSnapshots.Where(s => s.Run.ConfigId == input.ConfigId && s.Run.Status == "completed" && s.TrackingKeywordId == input.TrackingKeywordId && s.CheckedAt.CompareTo(since) >= 0)
            .OrderBy(s => s.CheckedAt).Select(s => new { s.Device, s.CheckedAt, s.Position }).ToListAsync();
    }

    public record TrendPoint(string RunId, string CheckedAt, int Top3, int Top4to10, int Top11to20, int NotRanking, int NotChecked);

    [Rpc("rank-tracking/getRankConfigTrend")]
    public async Task<List<TrendPoint>> Trend(Ctx ctx, TrendInput input)
    {
        await Find(ctx, input.ConfigId);
        var since = Clock.Iso(DateTime.UtcNow.AddDays(-input.SinceDays));
        var rows = await db.RankSnapshots.Where(s => s.Run.ConfigId == input.ConfigId && s.Run.Status == "completed" && !s.Run.IsSubsetRun && s.Device == input.Device && s.Run.StartedAt.CompareTo(since) >= 0)
            .GroupBy(s => new { s.RunId, s.Run.StartedAt, s.Run.KeywordsTotal }).OrderBy(g => g.Key.StartedAt)
            .Select(g => new { g.Key, Total = g.Count(), A = g.Count(s => s.Position <= 3), B = g.Count(s => s.Position >= 4 && s.Position <= 10), C = g.Count(s => s.Position >= 11 && s.Position <= 20) }).ToListAsync();
        return rows.Select(r => new TrendPoint(r.Key.RunId, r.Key.StartedAt, r.A, r.B, r.C, r.Total - r.A - r.B - r.C, Math.Max(0, r.Key.KeywordsTotal - r.Total))).ToList();
    }

    [Rpc("rank-tracking/getRankPositionMatrix")]
    public async Task<object> Matrix(Ctx ctx, MatrixInput input)
    {
        await Find(ctx, input.ConfigId);
        var runs = await db.RankCheckRuns.AsNoTracking().Where(r => r.ConfigId == input.ConfigId && r.Status == "completed" && !r.IsSubsetRun).OrderByDescending(r => r.StartedAt).Take(input.RunLimit).ToListAsync();
        var ids = runs.Select(r => r.Id).ToArray();
        var found = await db.RankSnapshots.Where(s => ids.Contains(s.RunId) && s.Device == input.Device).ToDictionaryAsync(s => (s.RunId, s.TrackingKeywordId), s => s.Position);
        var keywords = await db.RankTrackingKeywords.Where(k => k.ConfigId == input.ConfigId).Select(k => new { k.Id, k.CreatedAt }).ToListAsync();
        return from r in runs
               from k in keywords
               let hit = found.TryGetValue((r.Id, k.Id), out var p) ? (Checked: true, Position: p) : (Checked: false, Position: null)
               where hit.Checked || string.CompareOrdinal(k.CreatedAt, r.StartedAt) <= 0
               select new { RunId = r.Id, CheckedAt = r.StartedAt, TrackingKeywordId = k.Id, hit.Position, hit.Checked };
    }
}
