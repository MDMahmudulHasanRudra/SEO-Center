using Microsoft.EntityFrameworkCore;
using Seo.Api.Core;
using Seo.Api.Data;
using Seo.Api.Data.Entities;
using Seo.Api.Providers;

namespace Seo.Api.Features;

/// <summary>A look back at what improved: up to eight months against the same length before it.</summary>
public class Wrapped(SeoDb db, SearchConsole console, RankTracking ranks, ReadThrough fresh)
{
    const int LongestDays = 240, DailyRows = 500, ComparedRows = 1000;

    public record Period(string Mode, string InstalledOn, string StartDate, string EndDate, string BaselineStartDate, string BaselineEndDate, int Days);
    public record Gain(string Key, double Clicks, double PrevClicks, double[] WeeklyClicks, double[] PrevWeeklyClicks);
    public record Search(double Clicks, double Impressions, double? Position, double PrevClicks, double PrevImpressions, double? PrevPosition, double[] WeeklyClicks, double[] PrevWeeklyClicks, double[] WeeklyImpressions, Gain? TopQuery, Gain? TopPage);
    public record Climber(string Keyword, int? From, int To);
    public record Rankings(int Compared, int Top10Before, int Top10Now, int Improved, int Declined, List<Climber> Climbers, int?[] WeeklyTop10);
    public record Activity(int Audits, int PagesCrawled, int RankChecks, int AiChecks, int Reports, int SavedKeywords, Dictionary<string, int> Days);
    public record Site(string Name, string? Domain);
    public record Deck(Period Period, List<string> Wins, Site Project, Search? Search, Rankings? Rankings, Activity? Activity);

    static DateTime Day(string text) => DateTime.ParseExact(text[..10], "yyyy-MM-dd", null);

    public static Period PeriodFor(string installedAt, DateTime? today = null)
    {
        var (end, installed) = ((today ?? DateTime.UtcNow).Date.AddDays(-SearchConsole.LagDays), Day(installedAt));
        var since = (end - installed).Days + 1;
        var mode = since < 28 ? "new" : since <= LongestDays ? "since_install" : "recent";
        var days = mode == "since_install" ? since : LongestDays;
        var (start, last) = (SearchConsole.Day(end.AddDays(1 - days)), SearchConsole.Day(end));
        var before = SearchConsole.Before(start, last);
        return new(mode, SearchConsole.Day(installed), start, last, before.Start, before.End, days);
    }

    static double[] Weekly(IEnumerable<SearchRow> rows, string start, int days, Func<SearchRow, double> pick)
    {
        var weeks = new double[(days + 6) / 7];
        foreach (var row in rows.Where(r => r.Key is not null))
        {
            var offset = (Day(row.Key!) - Day(start)).Days;
            if (offset >= 0 && offset / 7 < weeks.Length) weeks[offset / 7] += pick(row);
        }
        return weeks;
    }

    static double? Average(List<SearchRow> rows)
    {
        var ranked = rows.Where(r => r.Position is not null).ToList();
        var weight = ranked.Sum(r => r.Impressions);
        return weight > 0 ? ranked.Sum(r => r.Position!.Value * r.Impressions) / weight : null;
    }

    static string Squash(string text) => string.Concat(text.ToLowerInvariant().Where(char.IsLetterOrDigit));

    async Task<Search?> ReadSearch(Project project, string domain, Period p)
    {
        try
        {
            var site = await console.Open(project.Id);
            var daily = (await console.Query(site, new(p.BaselineStartDate, p.EndDate, ["date"], RowLimit: DailyRows))).Where(r => r.Key is not null).ToList();
            var (now, before) = (daily.Where(r => r.Key!.CompareTo(p.StartDate) >= 0).ToList(), daily.Where(r => r.Key!.CompareTo(p.StartDate) < 0).ToList());
            if (daily.Sum(r => r.Impressions) == 0) return null;

            async Task<Gain?> Top(string by)
            {
                var current = console.Query(site, new(p.StartDate, p.EndDate, [by], RowLimit: ComparedRows));
                var previous = await console.Query(site, new(p.BaselineStartDate, p.BaselineEndDate, [by], RowLimit: ComparedRows));
                var gained = SearchPerformance.Changes(await current, previous, ComparedRows).Gained;
                // People searching your name is not a win to show off, unless there is no other.
                string[] names = [.. new[] { project.Name, domain.Split('.')[0] }.Select(Squash).Where(n => n.Length >= 4)];
                var best = by == "query" ? gained.Find(g => !names.Any(Squash(g.Key).Contains)) ?? gained.FirstOrDefault() : gained.FirstOrDefault();
                if (best is null) return null;
                var days = await console.Query(site, new(p.BaselineStartDate, p.EndDate, ["date"], [new(by, "equals", best.Key)], DailyRows));
                return new(best.Key, best.Clicks, best.PrevClicks, Weekly(days, p.StartDate, p.Days, r => r.Clicks), Weekly(days, p.BaselineStartDate, p.Days, r => r.Clicks));
            }
            var gains = await Task.WhenAll(Top("query"), Top("page"));
            return new(now.Sum(r => r.Clicks), now.Sum(r => r.Impressions), Average(now), before.Sum(r => r.Clicks), before.Sum(r => r.Impressions), Average(before),
                Weekly(now, p.StartDate, p.Days, r => r.Clicks), Weekly(before, p.BaselineStartDate, p.Days, r => r.Clicks), Weekly(now, p.StartDate, p.Days, r => r.Impressions), gains[0], gains[1]);
        }
        catch (SearchConsoleError e) when (e.LostAccess) { return null; }
    }

    async Task<Rankings?> ReadRankings(Ctx ctx, Period p)
    {
        if (ctx.Project.Domain is not { } domain) return null;
        var trackers = (await ranks.List(ctx)).Where(c => Targets.WithoutWww(c.Domain) == Targets.WithoutWww(domain)).ToList();
        List<(string Keyword, int? From, int? To)> pairs = [];
        List<List<RankTracking.TrendPoint>> runs = [];
        foreach (var t in trackers)
        {
            var found = await db.RankSnapshots.FromSql($"""
                (select distinct on (s.tracking_keyword_id, s.device) s.* from rank_snapshots s join rank_check_runs r on r.id = s.run_id join rank_tracking_keywords k on k.id = s.tracking_keyword_id
                 where r.config_id = {t.Id} and r.status = 'completed' and s.checked_at >= {p.StartDate} order by s.tracking_keyword_id, s.device, s.checked_at asc)
                union
                (select distinct on (s.tracking_keyword_id, s.device) s.* from rank_snapshots s join rank_check_runs r on r.id = s.run_id join rank_tracking_keywords k on k.id = s.tracking_keyword_id
                 where r.config_id = {t.Id} and r.status = 'completed' and s.checked_at >= {p.StartDate} order by s.tracking_keyword_id, s.device, s.checked_at desc)
                """).AsNoTracking().ToListAsync();
            foreach (var keyword in found.GroupBy(s => s.TrackingKeywordId))
            {
                var checks = keyword.GroupBy(s => s.Device).OrderBy(g => g.Key == "desktop" ? 0 : 1).First().OrderBy(s => s.CheckedAt, StringComparer.Ordinal).ToList();
                if (checks.Count > 1) pairs.Add((checks[^1].Keyword, checks[0].Position, checks[^1].Position));
            }
            runs.Add(await ranks.Trend(ctx, new(t.Id, t.Devices == "mobile" ? "mobile" : "desktop", Math.Clamp((DateTime.UtcNow - Day(p.StartDate)).Days + 1, 1, 730))));
        }
        if (pairs.Count == 0) return null;
        static int Rank(int? position) => position ?? int.MaxValue;
        var weekly = Enumerable.Range(1, (p.Days + 6) / 7).Select(week =>
        {
            var end = SearchConsole.Shift(p.StartDate, week * 7);
            var latest = runs.Select(r => r.LastOrDefault(x => x.CheckedAt.CompareTo(end) < 0)).OfType<RankTracking.TrendPoint>().ToList();
            return latest.Count == 0 ? (int?)null : latest.Sum(x => x.Top3 + x.Top4to10);
        }).ToArray();
        return new(pairs.Count, pairs.Count(x => x.From <= 10), pairs.Count(x => x.To <= 10), pairs.Count(x => Rank(x.To) < Rank(x.From)), pairs.Count(x => Rank(x.To) > Rank(x.From)),
            pairs.Where(x => x.To is not null && Rank(x.To) < Rank(x.From)).OrderByDescending(x => (x.From ?? 101) - x.To!.Value).ThenBy(x => x.To).Take(5).Select(x => new Climber(x.Keyword, x.From, x.To!.Value)).ToList(), weekly);
    }

    async Task<Activity> ReadActivity(string projectId, string since)
    {
        var audits = await db.Audits.Where(a => a.ProjectId == projectId && a.Status == "completed" && a.StartedAt.CompareTo(since) >= 0).Select(a => new { a.StartedAt, a.PagesCrawled }).ToListAsync();
        var checks = await db.RankCheckRuns.Where(r => r.ProjectId == projectId && r.Status == "completed" && r.StartedAt.CompareTo(since) >= 0).Select(r => r.StartedAt).ToListAsync();
        var ai = await db.AiRuns.Where(r => r.ProjectId == projectId && (r.Status == "completed" || r.Status == "partial") && r.CreatedAt.CompareTo(since) >= 0).Select(r => r.CreatedAt).ToListAsync();
        var reports = await db.Reports.Where(r => r.ProjectId == projectId && r.CreatedAt.CompareTo(since) >= 0).Select(r => r.CreatedAt).ToListAsync();
        var saved = await db.SavedKeywords.Where(k => k.ProjectId == projectId && k.CreatedAt.CompareTo(since) >= 0).Select(k => k.CreatedAt).ToListAsync();
        var days = audits.Select(a => a.StartedAt).Concat(checks).Concat(ai).Concat(reports).Concat(saved).GroupBy(d => d[..10]).ToDictionary(g => g.Key, g => g.Count());
        return new(audits.Count, audits.Sum(a => a.PagesCrawled), checks.Count, ai.Count, reports.Count, saved.Count, days);
    }

    static bool Grew(double now, double before, double least) => now - before >= least && now - before >= before * 0.1;

    async Task<Deck?> Load(Ctx ctx)
    {
        var project = ctx.Project;
        if (await console.Connection(project.Id) is not { } connection) return null;
        // Kept for good: the look back is a moment, not a live report. A new day after ninety builds it again.
        return (await fresh.Get("wrapped", ctx.OrganizationId, new { project.Id, connection.SiteUrl, connection.GscAccountId, connection.UpdatedAt }, async () =>
        {
            var (domain, period) = (project.Domain ?? SearchSites.Name(connection), PeriodFor(project.CreatedAt));
            var search = await ReadSearch(project, domain, period);
            var rankings = await ReadRankings(ctx, period);
            List<string> wins = [];
            if (search is not null && Grew(search.Clicks, search.PrevClicks, 10)) wins.Add("clicks");
            if (search is not null && Grew(search.Impressions, search.PrevImpressions, 100)) wins.Add("impressions");
            if (rankings is not null && rankings.Top10Now > rankings.Top10Before) wins.Add("top10");
            if (rankings is not null && rankings.Improved > rankings.Declined) wins.Add("climbers");
            return new Deck(period, wins, new(project.Name, domain), search, rankings, period.Mode == "new" ? null : await ReadActivity(project.Id, period.StartDate));
        }, deck => deck.Search is not null, TimeSpan.FromDays(3650))).Value;
    }

    [Rpc("wrapped/markSeoWrappedSeen")]
    public async Task<object> Seen(Ctx ctx)
    {
        var now = Clock.NowIso();
        await db.Database.ExecuteSqlAsync($"insert into user_onboarding_answers (user_id, organization_id, seo_wrapped_seen_at, updated_at) values ({ctx.UserId}, {ctx.OrganizationId}, {now}, {now}) on conflict (user_id) do update set seo_wrapped_seen_at = coalesce(user_onboarding_answers.seo_wrapped_seen_at, excluded.seo_wrapped_seen_at), updated_at = excluded.updated_at");
        return new { ok = true };
    }

    [Rpc("wrapped/getSeoWrapped")]
    public async Task<Deck?> Get(Ctx ctx)
    {
        var deck = await Load(ctx);
        await Seen(ctx);
        return deck;
    }

    [Rpc("wrapped/getSeoWrappedPopup")]
    public async Task<Deck?> Popup(Ctx ctx) =>
        await db.UserOnboardingAnswers.AnyAsync(a => a.UserId == ctx.UserId && a.SeoWrappedSeenAt != null) ? null : await Load(ctx) is { Wins.Count: > 0 } deck ? deck : null;
}
