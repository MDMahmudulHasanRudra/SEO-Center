using System.ComponentModel.DataAnnotations;
using Seo.Api.Core;
using Seo.Api.Providers;

namespace Seo.Api.Features;

/// <summary>Clicks, impressions and positions from Search Console.</summary>
public class SearchPerformance(SearchConsole console)
{
    const int DailyRows = 200, ComparedRows = 1000;

    public record TextFilter([Required, AllowedValues("contains", "equals")] string Operator, [Required, MaxLength(4096)] string Expression);

    /// <summary>The filters all six functions share, plus what a single one needs.</summary>
    public record Ask(
        [AllowedValues("last_7_days", "last_28_days", "last_3_months")] string DateRange = "last_28_days", [RegularExpression(@"^\d{4}-\d{2}-\d{2}$")] string? Through = null,
        [AllowedValues("web", "webMultimodal", "discover", "googleNews")] string SearchType = "web", [AllowedValues("overall", "generativeAi")] string SearchScope = "overall",
        [AllowedValues(null, "DESKTOP", "MOBILE", "TABLET")] string? Device = null, [AllowedValues(null, "BRANDED", "NON_BRANDED")] string? Brand = null, [StringLength(3, MinimumLength = 3)] string? Country = null,
        TextFilter? PageFilter = null, TextFilter? QueryFilter = null, [Range(1, double.MaxValue)] double? MinPosition = null, [Range(1, double.MaxValue)] double? MaxPosition = null,
        [AllowedValues("query", "page")] string Dimension = "query", [Range(1, 1000)] int Page = 1, [AllowedValues(25, 50, 100)] int PageSize = 25, [MaxLength(4096)] string? Key = null)
    {
        public string Scope => SearchScope == "generativeAi" && SearchType != "googleNews" ? "generativeAi" : "overall";
        public bool HasQueries => SearchType == "web" && Scope == "overall";
        public (string Start, string End) Dates => Through is { } last && DateRange == "last_7_days" ? (SearchConsole.Shift(last, -6), last) : SearchConsole.Range(DateRange);

        public SearchFilter[] Filters(string? without = null)
        {
            var list = new List<SearchFilter>();
            if (Device is not null && SearchType != "discover") list.Add(new("device", "equals", Device));
            if (PageFilter is { } page) list.Add(new("page", page.Operator, page.Expression));
            if (HasQueries && QueryFilter is { } query) list.Add(new("query", query.Operator, query.Expression));
            else if (HasQueries && Brand is not null) list.Add(new("brandedClassification", "equals", Brand));
            if (Country is not null) list.Add(new("country", "equals", Country.ToLowerInvariant()));
            return list.Where(f => f.Dimension != without).ToArray();
        }

        public SearchQuery Query((string Start, string End) dates, string[] by, int rows, SearchFilter[]? filters = null, int skip = 0) => new(dates.Start, dates.End, by, filters ?? Filters(), rows, skip, SearchType, Scope);
        public void Check(string dimension) { if (dimension == "query" && !HasQueries) throw AppError.Invalid("This Search Console view does not report individual queries."); }
    }

    public record Totals(double Clicks, double Impressions, double Ctr, double Position);
    public record Row(string Key, double Clicks, double Impressions, double Ctr, double Position);
    public record TrendDay(string Date, double Clicks, double Impressions, double Ctr, double? Position);
    public record Change(string Key, double Clicks, double PrevClicks, double? Position, double? PrevPosition);

    public static Totals Sum(IReadOnlyCollection<SearchRow> rows)
    {
        var (clicks, seen) = (rows.Sum(r => r.Clicks), rows.Sum(r => r.Impressions));
        var ranked = rows.Where(r => r.Position is not null).ToList();
        var weight = ranked.Sum(r => r.Impressions);
        return new(clicks, seen, seen > 0 ? clicks / seen : 0, weight > 0 ? ranked.Sum(r => r.Position!.Value * r.Impressions) / weight : 0);
    }

    public static List<Row> Rows(IEnumerable<SearchRow> rows) => rows.Where(r => !string.IsNullOrEmpty(r.Key)).Select(r => new Row(r.Key!, r.Clicks, r.Impressions, r.Ctr, r.Position ?? 0)).ToList();

    /// <summary>One entry per day; Search Console leaves out days without impressions.</summary>
    public static List<TrendDay> Trend(IEnumerable<SearchRow> rows, (string Start, string End) dates)
    {
        var byDay = rows.Where(r => r.Key is not null).ToDictionary(r => r.Key!);
        var days = new List<TrendDay>();
        for (var day = dates.Start; day.CompareTo(dates.End) <= 0; day = SearchConsole.Shift(day, 1))
        {
            var row = byDay.GetValueOrDefault(day);
            days.Add(new(day, row?.Clicks ?? 0, row?.Impressions ?? 0, row?.Ctr ?? 0, row?.Impressions > 0 ? row.Position : null));
        }
        return days;
    }

    // A key missing from a full page may still have had clicks. Only a short list, or one that reached zero, proves none.
    static bool MissingIsZero(IReadOnlyCollection<SearchRow> rows, int limit) => rows.Count < limit || rows.Any(r => r.Clicks == 0);

    /// <summary>The five biggest gains and losses in clicks.</summary>
    public static (List<Change> Gained, List<Change> Lost) Changes(IReadOnlyCollection<SearchRow> now, IReadOnlyCollection<SearchRow> before, int limit = ComparedRows)
    {
        var (current, previous) = (now.Where(r => r.Key is not null).ToDictionary(r => r.Key!), before.Where(r => r.Key is not null).ToDictionary(r => r.Key!));
        var changes = new List<Change>();
        foreach (var (key, row) in current)
            if (previous.TryGetValue(key, out var old) || MissingIsZero(before, limit)) changes.Add(new(key, row.Clicks, old?.Clicks ?? 0, row.Position, old?.Position));
        if (MissingIsZero(now, limit)) changes.AddRange(previous.Where(p => !current.ContainsKey(p.Key)).Select(p => new Change(p.Key, 0, p.Value.Clicks, null, p.Value.Position)));
        return (changes.Where(c => c.Clicks > c.PrevClicks).OrderByDescending(c => c.Clicks - c.PrevClicks).Take(5).ToList(), changes.Where(c => c.Clicks < c.PrevClicks).OrderBy(c => c.Clicks - c.PrevClicks).Take(5).ToList());
    }

    /// <summary>Runs a report, or says the project isn't connected so the page can offer to connect it.</summary>
    async Task<object> Connected(string projectId, Func<SearchConsole.Site, Task<object>> load)
    {
        try { return await load(await console.Open(projectId)); }
        catch (SearchConsoleError e) when (e.LostAccess) { return new { connected = false }; }
    }

    [Rpc("searchPerformance/getSearchPerformanceReport")]
    public Task<object> Report(Ctx ctx, Ask ask) => Connected(ctx.ProjectId, async site =>
    {
        var dates = ask.Dates;
        var before = SearchConsole.Before(dates.Start, dates.End);
        var current = console.Query(site, ask.Query(dates, ["date"], DailyRows));
        var previous = console.Query(site, ask.Query(before, ["date"], DailyRows));
        var countries = console.Query(site, ask.Query(dates, ["country"], 25, ask.Filters("country")));
        var brands = ask.HasQueries && ask.QueryFilter is null ? console.Query(site, ask.Query(dates, ["brandedClassification"], 250, ask.Filters("brandedClassification"))) : null;
        await Task.WhenAll(new Task[] { current, previous, countries, brands ?? Task.CompletedTask });
        return new
        {
            connected = true, range = new { startDate = dates.Start, endDate = dates.End, prevStartDate = before.Start, prevEndDate = before.End },
            totals = Sum(current.Result), prevTotals = Sum(previous.Result), trend = Trend(current.Result, dates), prevTrend = Trend(previous.Result, before), countries = Rows(countries.Result), brandClassified = brands is null ? (bool?)null : brands.Result.Count > 0,
        };
    });

    [Rpc("searchPerformance/getSearchPerformanceOpportunities")]
    public Task<object> Opportunities(Ctx ctx, Ask ask)
    {
        ask.Check("query");
        if (ask.MinPosition > ask.MaxPosition) throw AppError.Invalid("Minimum position must be at most maximum position.");
        var (min, max) = ask.MinPosition is null && ask.MaxPosition is null ? (5, 20) : (ask.MinPosition ?? 0, ask.MaxPosition ?? double.MaxValue);
        return Connected(ctx.ProjectId, async site =>
        {
            var found = SearchConsole.BestPages(await console.Query(site, ask.Query(ask.Dates, ["query", "page"], SearchConsole.MaxRows))).Where(r => r.Position >= min && r.Position <= max).OrderByDescending(r => r.Impressions).ToList();
            return new { connected = true, rows = found.Take(100), hasMore = found.Count > 100 };
        });
    }

    [Rpc("searchPerformance/getSearchPerformanceTable")]
    public Task<object> Table(Ctx ctx, Ask ask)
    {
        ask.Check(ask.Dimension);
        return Connected(ctx.ProjectId, async site =>
        {
            var (dates, skip) = (ask.Dates, (ask.Page - 1) * ask.PageSize);
            var now = console.Query(site, ask.Query(dates, [ask.Dimension], ask.PageSize + 1, skip: skip));
            var before = console.Query(site, ask.Query(SearchConsole.Before(dates.Start, dates.End), [ask.Dimension], ComparedRows));
            await Task.WhenAll(now, before);
            var previous = before.Result.Where(r => r.Key is not null).ToDictionary(r => r.Key!, r => r.Clicks);
            var missing = MissingIsZero(before.Result, ComparedRows) ? 0 : (double?)null;
            var found = Rows(now.Result);
            var (more, rows) = (found.Count > ask.PageSize, found.Take(ask.PageSize).ToList());
            return new
            {
                connected = true, dimension = ask.Dimension, page = ask.Page, pageSize = ask.PageSize, hasNextPage = more, totalCount = !more && (skip == 0 || rows.Count > 0) ? skip + rows.Count : (int?)null,
                rows = rows.Select(r => new { r.Key, r.Clicks, r.Impressions, r.Ctr, r.Position, prevClicks = previous.TryGetValue(r.Key, out var old) ? old : missing }),
            };
        });
    }

    [Rpc("searchPerformance/exportSearchPerformanceTable")]
    public async Task<object> Export(Ctx ctx, Ask ask)
    {
        ask.Check(ask.Dimension);
        return new { dimension = ask.Dimension, rows = Rows(await console.Query(await console.Open(ctx.ProjectId), ask.Query(ask.Dates, [ask.Dimension], ComparedRows))) };
    }

    [Rpc("searchPerformance/getSearchPerformanceChanges")]
    public Task<object> BiggestChanges(Ctx ctx, Ask ask)
    {
        ask.Check(ask.Dimension);
        return Connected(ctx.ProjectId, async site =>
        {
            var dates = ask.Dates;
            var found = await Task.WhenAll(console.Query(site, ask.Query(dates, [ask.Dimension], ComparedRows)), console.Query(site, ask.Query(SearchConsole.Before(dates.Start, dates.End), [ask.Dimension], ComparedRows)));
            var (gained, lost) = Changes(found[0], found[1]);
            return new { connected = true, gained, lost };
        });
    }

    [Rpc("searchPerformance/getSearchPerformanceDetail")]
    public Task<object> Detail(Ctx ctx, Ask ask)
    {
        ask.Check(ask.Dimension);
        if (string.IsNullOrEmpty(ask.Key)) throw AppError.Invalid("key is required");
        var exact = new TextFilter("equals", ask.Key);
        var filters = (ask.Dimension == "page" ? ask with { PageFilter = exact } : ask with { QueryFilter = exact }).Filters();
        return Connected(ctx.ProjectId, async site =>
        {
            var dates = ask.Dates;
            var before = SearchConsole.Before(dates.Start, dates.End);
            var found = await Task.WhenAll(console.Query(site, ask.Query(dates, ["date"], DailyRows, filters)), console.Query(site, ask.Query(before, ["date"], DailyRows, filters)),
                ask.HasQueries ? console.Query(site, ask.Query(dates, [ask.Dimension == "page" ? "query" : "page"], 10, filters)) : Task.FromResult(new List<SearchRow>()));
            return new { connected = true, totals = Sum(found[0]), prevTotals = Sum(found[1]), trend = Trend(found[0], dates), prevTrend = Trend(found[1], before), related = Rows(found[2]) };
        });
    }
}
