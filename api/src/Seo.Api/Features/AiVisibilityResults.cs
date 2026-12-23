using System.ComponentModel.DataAnnotations;
using System.Text;
using System.Text.RegularExpressions;
using Microsoft.EntityFrameworkCore;
using Seo.Api.Core;
using Seo.Api.Data;
using Seo.Api.Data.Entities;
using Seo.Api.Providers;

namespace Seo.Api.Features;

/// <summary>What the AI products answered: rows, brands, cited pages, single answers, trends and exports.</summary>
public partial class AiVisibilityResults(SeoDb db, AiVisibility tracking, FileStore files)
{
    const int AnswerLimit = 24_000;

    public record Filter(string? RunId = null, string? Topic = null, string[]? Engines = null, string? PromptId = null, bool IncludeHistory = false, bool CompetitorGap = false,
        [RegularExpression("all|neutral|branded")] string Branded = "neutral", [RegularExpression(@"\d{1,9}")] string? Cursor = null, [Range(1, int.MaxValue)] int? Limit = null);
    public record SourcesInput(string? RunId = null, string? Topic = null, string[]? Engines = null, string? PromptId = null, bool IncludeHistory = false, bool CompetitorGap = false,
        [RegularExpression("all|neutral|branded")] string Branded = "neutral", [RegularExpression(@"\d{1,9}")] string? Cursor = null, [Range(1, 50)] int Limit = 25,
        [RegularExpression("url|domain")] string GroupBy = "url", [RegularExpression("all|own|competitor|other")] string Ownership = "all");
    public record ExportInput(string? RunId = null, string? Topic = null, string[]? Engines = null, string? PromptId = null, bool IncludeHistory = false, bool CompetitorGap = false,
        [RegularExpression("all|neutral|branded")] string Branded = "neutral", [RegularExpression("json|csv")] string Format = "json");
    public record AnswerInput([Required] string ObservationId);
    public record TrendInput([AllowedValues(7, 28, 90)] int Days = 7);
    public record BreakdownInput([Required] string End, [AllowedValues(7, 28, 90)] int Days = 7);

    public record BrandResult(string Name, string Domain, bool Own, bool Mentioned, bool Cited, int? FirstMention);
    public record Row(string Id, string RunId, string PromptId, string Prompt, string Topic, bool Branded, string Engine, string Status, string? AnswerStatus, BrandResult[] Brands, int CitationCount, string? CollectedAt, string? Error);
    public record BrandSummary(string Name, string Domain, bool Own, int Answers, int Mentions, int Citations, int PositionTotal, int PositionCount);
    public record Coverage(int Expected, int Completed, int NoAnswer, int Failed, int Pending);
    public record Results(string? RunId, AiVisibility.Run? Run, List<Row> Rows, int TotalCount, List<BrandSummary> Summaries, Coverage Coverage, object AppliedFilters, bool Truncated, string? NextCursor = null, object? HistoryRuns = null);
    record Found(Results Results, AiRun? Run, List<AiRun> History);
    public record SourceView(string Url, string Domain, string? Title, int Position);
    public record MentionView(string Domain, Span[] Spans);
    public record AnswerView(Row Observation, string? AnswerText, string? AnswerMarkdown, SourceView[] Sources, MentionView[] Mentions, int RequestedLocationCode, string RequestedLanguageCode, bool Truncated);

    async Task<Found> Load(Ctx ctx, Filter f)
    {
        if (f.IncludeHistory && f.PromptId is null) throw new AiVisibilityError("PROMPT_REQUIRED", "Provide promptId when requesting answer history.");
        var all = db.AiRuns.AsNoTracking().Where(r => r.ProjectId == ctx.ProjectId).OrderByDescending(r => r.CreatedAt).ThenByDescending(r => r.Id);
        var history = f.IncludeHistory ? await all.Take(50).ToListAsync() : [];
        var run = f.RunId is not null ? await all.FirstOrDefaultAsync(r => r.Id == f.RunId) ?? throw new AiVisibilityError("RUN_NOT_FOUND", "This run is not available in the selected project.")
            : f.IncludeHistory ? history.FirstOrDefault() : await all.FirstOrDefaultAsync(r => r.Trigger != "manual");
        var runIds = f.IncludeHistory && f.RunId is null ? history.Select(r => r.Id).ToArray() : run is null ? [] : new[] { run.Id };
        var scoped = await Rows(o => runIds.Contains(o.RunId) && (f.PromptId == null || o.PromptId == f.PromptId) && (f.Topic == null || o.Prompt.Topic == f.Topic)
            && (f.Engines == null || f.Engines.Contains(o.Engine)) && (f.Branded == "all" || o.Branded == (f.Branded == "branded")));
        var rows = f.CompetitorGap ? scoped.Where(r => r.Brands.Any(b => b.Own && !b.Mentioned && !b.Cited) && r.Brands.Any(b => !b.Own && (b.Mentioned || b.Cited))).ToList() : scoped;
        return new(new(run?.Id, run is null ? null : (await tracking.View([run]))[0], rows, rows.Count, Summarize(rows), CoverageOf(scoped),
            new { topic = f.Topic, engines = f.Engines, competitorGap = f.CompetitorGap, branded = f.Branded }, f.IncludeHistory && history.Count == 50), run, history);
    }

    async Task<List<Row>> Rows(System.Linq.Expressions.Expression<Func<AiObservation, bool>> which)
    {
        var found = await db.AiObservations.Where(which).OrderBy(o => o.Prompt.Topic).ThenBy(o => o.Prompt.Text).ThenBy(o => o.Engine).Select(o => new
        {
            o.Id, o.RunId, o.PromptId, o.Prompt.Text, o.Prompt.Topic, o.Branded, o.Engine, o.Status, HasAnswer = o.AnswerMarkdown != null && o.AnswerMarkdown != "", o.CollectedAt, o.Error, Citations = o.AiSources.Count,
            Brands = o.AiMatches.OrderByDescending(m => m.Own).ThenBy(m => m.Domain).Select(m => new BrandResult(m.Name == "" ? m.Domain : m.Name, m.Domain, m.Own, m.Mentioned, m.Cited, m.FirstMention)).ToArray(),
        }).AsSplitQuery().ToListAsync();
        return found.Select(o => new Row(o.Id, o.RunId, o.PromptId, o.Text, o.Topic, o.Branded, o.Engine, o.Status, o.Status != "completed" ? null : o.HasAnswer ? "answered" : "no_answer", o.Brands, o.Citations, o.CollectedAt, o.Error)).ToList();
    }

    public static List<BrandSummary> Summarize(IEnumerable<Row> rows)
    {
        var found = new Dictionary<string, BrandSummary>();
        foreach (var row in rows.Where(r => r.AnswerStatus == "answered"))
        {
            var order = row.Brands.Where(b => b.FirstMention is not null).OrderBy(b => b.FirstMention).Select(b => b.Domain).ToList();
            foreach (var b in row.Brands)
            {
                var (s, place) = (found.GetValueOrDefault(b.Domain) ?? new(b.Name, b.Domain, b.Own, 0, 0, 0, 0, 0), order.IndexOf(b.Domain) + 1);
                found[b.Domain] = s with { Answers = s.Answers + 1, Mentions = s.Mentions + (b.Mentioned ? 1 : 0), Citations = s.Citations + (b.Cited ? 1 : 0), PositionTotal = s.PositionTotal + place, PositionCount = s.PositionCount + (place > 0 ? 1 : 0) };
            }
        }
        return found.Values.OrderByDescending(s => s.Own).ThenBy(s => s.Name, StringComparer.CurrentCultureIgnoreCase).ToList();
    }

    static Coverage CoverageOf(List<Row> rows) => new(rows.Count, rows.Count(r => r.AnswerStatus == "answered"), rows.Count(r => r.AnswerStatus == "no_answer"), rows.Count(r => r.Status == "failed"), rows.Count(r => r.Status == "pending"));

    /// <summary>Everything the results page shows. Without a run it is the latest scheduled one.</summary>
    [Rpc("ai-visibility/getAiVisibilityResults")]
    public async Task<Results> Page(Ctx ctx, Filter input)
    {
        var (results, _, history) = await Load(ctx, input);
        return results with { Rows = results.Rows.Take(input.Limit ?? int.MaxValue).ToList(), HistoryRuns = history.Select(r => new { r.Id, r.CreatedAt, r.Trigger }).ToArray() };
    }

    /// <summary>The same results a page at a time, for tools.</summary>
    public async Task<Results> Paged(Ctx ctx, Filter input)
    {
        var (from, size, results) = (int.Parse(input.Cursor ?? "0"), Math.Clamp(input.Limit ?? 25, 1, 50), (await Load(ctx, input)).Results);
        return results with { Rows = results.Rows.Skip(from).Take(size).ToList(), NextCursor = from + size < results.TotalCount ? $"{from + size}" : null };
    }

    [Rpc("ai-visibility/getAiVisibilityAnswer")]
    public async Task<AnswerView> Answer(Ctx ctx, AnswerInput input) =>
        (await Answers(o => o.Id == input.ObservationId && o.Run.ProjectId == ctx.ProjectId, AnswerLimit)).SingleOrDefault() ?? throw new AiVisibilityError("ANSWER_NOT_FOUND", "This answer is not available in the selected project.");

    async Task<List<AnswerView>> Answers(System.Linq.Expressions.Expression<Func<AiObservation, bool>> which, int limit)
    {
        var rows = await Rows(which);
        var ids = rows.Select(r => r.Id).ToArray();
        var more = await db.AiObservations.Where(o => ids.Contains(o.Id)).Select(o => new { o.Id, o.AnswerMarkdown, o.Run.LocationCode, o.Run.LanguageCode, Sources = o.AiSources.OrderBy(s => s.Position).Select(s => new SourceView(s.Url, s.Domain, s.Title, s.Position)).ToArray() })
            .AsSplitQuery().ToDictionaryAsync(o => o.Id);
        return rows.Select(row =>
        {
            var o = more[row.Id];
            var text = string.IsNullOrEmpty(o.AnswerMarkdown) ? null : AiAnswer.Plain(o.AnswerMarkdown);
            var mentions = text is null ? [] : row.Brands.Where(b => b.Mentioned).Select(b => new MentionView(b.Domain, AiAnswer.Mentions(text, AiVisibility.NamesOf(new(b.Name, b.Domain, b.Own))).Where(s => s.End <= limit).ToArray())).ToArray();
            return new AnswerView(row, Cut(text, limit), Cut(o.AnswerMarkdown, limit), o.Sources, mentions, o.LocationCode, o.LanguageCode, o.AnswerMarkdown?.Length > limit);
        }).ToList();
    }
    static string? Cut(string? text, int limit) => text?.Length > limit ? text[..limit] : text;

    [Rpc("ai-visibility/getAiVisibilitySources")]
    public async Task<object> Sources(Ctx ctx, SourcesInput input)
    {
        var results = (await Load(ctx, new(input.RunId, input.Topic, input.Engines, input.PromptId, input.IncludeHistory, input.CompetitorGap, input.Branded))).Results;
        var answers = results.Rows.Where(r => r.AnswerStatus == "answered").ToDictionary(r => r.Id);
        var ids = answers.Keys.ToArray();
        var cited = await db.AiSources.AsNoTracking().Where(s => ids.Contains(s.ObservationId)).OrderBy(s => s.ObservationId).ThenBy(s => s.Position).ToListAsync();
        var rows = cited.Select(s => (Source: s, Answer: answers[s.ObservationId])).Select(x => (x.Source, x.Answer, Owner: Owner(x.Answer, x.Source.Domain)))
            .Where(x => input.Ownership == "all" || input.Ownership == x.Owner)
            .GroupBy(x => input.GroupBy == "domain" ? x.Source.Domain : x.Source.Url).Select(g =>
            {
                var (first, seen) = (g.First(), g.Select(x => x.Answer).DistinctBy(a => a.Id).ToList());
                var prompts = seen.Select(a => a.PromptId).Distinct().ToArray();
                return new
                {
                    key = g.Key, url = input.GroupBy == "url" ? first.Source.Url : null, domain = first.Source.Domain, title = input.GroupBy == "url" ? first.Source.Title : null, ownership = first.Owner,
                    answerCount = seen.Count, promptCount = prompts.Length, promptIds = prompts, engines = seen.GroupBy(a => a.Engine).Select(e => new { engine = e.Key, answerCount = e.Count() }).ToArray(),
                    observationIds = seen.Take(20).Select(a => a.Id).ToArray(), truncated = seen.Count > 20,
                };
            }).OrderByDescending(r => r.answerCount).ThenBy(r => r.key, StringComparer.Ordinal).ToList();
        var from = int.Parse(input.Cursor ?? "0");
        return new
        {
            runId = results.RunId, rows = rows.Skip(from).Take(input.Limit).ToArray(), totalCount = rows.Count, nextCursor = from + input.Limit < rows.Count ? $"{from + input.Limit}" : null, coverage = results.Coverage,
            appliedFilters = new { topic = input.Topic, engines = input.Engines, competitorGap = input.CompetitorGap, branded = input.Branded, ownership = input.Ownership }, groupBy = input.GroupBy, truncated = results.Truncated,
        };
    }
    static string Owner(Row answer, string host) => answer.Brands.Any(b => b.Own && Targets.Owns(b.Domain, host)) ? "own" : answer.Brands.Any(b => !b.Own && Targets.Owns(b.Domain, host)) ? "competitor" : "other";

    // ---- trend ----

    /// <summary>One prompt on one engine in one market. Only cells seen in both periods are compared.</summary>
    record Cell(string Prompt, string Engine, int Location, string Language, string? Brand, string? Domain);
    record Seen(string RunId, Cell Cell, bool Answered, bool Failed, bool Mentioned, bool Cited);
    public record TrendCoverage(int Runs, int Expected, int Answered, int NoAnswer, int Failed);
    public record Metric(double? Current, double? Previous, double? Change, int MatchedCells, int CurrentCells, int PreviousCells);
    static double? Round(double? v) => v is { } d ? Math.Floor(d * 10 + 0.5) / 10 : null;
    static double? Mean(ICollection<double> v) => v.Count == 0 ? null : v.Average();
    static Dictionary<Cell, double> Rates(IEnumerable<Seen> rows, Func<Seen, bool> hit) => rows.Where(r => r.Answered).GroupBy(r => r.Cell).ToDictionary(g => g.Key, g => 100.0 * g.Count(hit) / g.Count());
    static TrendCoverage Count(int runs, ICollection<Seen> rows) => new(runs, rows.Count, rows.Count(r => r.Answered), rows.Count(r => !r.Answered && !r.Failed), rows.Count(r => r.Failed));

    static Metric Measure(IEnumerable<Seen> now, IEnumerable<Seen> before, Func<Seen, bool> hit)
    {
        var (a, b) = (Rates(now, hit), Rates(before, hit));
        var both = a.Keys.Where(b.ContainsKey).ToList();
        var (current, previous) = (Mean(both.Count > 0 ? both.Select(k => a[k]).ToList() : a.Values), Mean(both.Select(k => b[k]).ToList()));
        return new(Round(current), Round(previous), Round(current - previous), both.Count, a.Count, b.Count);
    }

    IQueryable<AiRun> Finished(string projectId, string after, string until) => db.AiRuns.Where(r => r.ProjectId == projectId && r.Status != "queued" && r.Status != "running" && r.CreatedAt.CompareTo(after) > 0 && r.CreatedAt.CompareTo(until) <= 0 && (r.CompletedAt == null || r.CompletedAt.CompareTo(until) <= 0));

    [Rpc("ai-visibility/getAiVisibilityTrend")]
    public async Task<object> Trend(Ctx ctx, TrendInput input)
    {
        var end = DateTime.UtcNow;
        var (split, start, through) = (Clock.Iso(end.AddDays(-input.Days)), Clock.Iso(end.AddDays(-2 * input.Days)), Clock.Iso(end));
        var runs = await Finished(ctx.ProjectId, start, through).AsNoTracking().OrderByDescending(r => r.CreatedAt).ThenByDescending(r => r.Id).Take(400).ToListAsync();
        runs.Reverse();
        var ids = runs.Select(r => r.Id).ToArray();
        var rows = (await db.AiObservations.Where(o => ids.Contains(o.RunId) && !o.Branded).Select(o => new
        {
            o.RunId, o.PromptId, o.Engine, o.Status, HasAnswer = o.AnswerMarkdown != null, o.Run.LocationCode, o.Run.LanguageCode, Own = o.AiMatches.Where(m => m.Own).Select(m => new { m.Name, m.Domain, m.Mentioned, m.Cited }).FirstOrDefault(),
        }).ToListAsync()).Select(o => new Seen(o.RunId, new(o.PromptId, o.Engine, o.LocationCode, o.LanguageCode, o.Own?.Name, o.Own?.Domain), o.Status == "completed" && o.HasAnswer, o.Status != "completed", o.Own?.Mentioned == true, o.Own?.Cited == true)).ToLookup(r => r.RunId);
        var (nowRuns, thenRuns) = (runs.Where(r => r.CreatedAt.CompareTo(split) > 0).ToList(), runs.Where(r => r.CreatedAt.CompareTo(split) <= 0).ToList());
        var (now, before) = (nowRuns.SelectMany(r => rows[r.Id]).ToList(), thenRuns.SelectMany(r => rows[r.Id]).ToList());
        var (current, previous) = (Count(nowRuns.Count, now), Count(thenRuns.Count, before));
        bool Mentioned(Seen s) => s.Mentioned; bool Cited(Seen s) => s.Cited;
        var (mentions, citations) = (Measure(now, before, Mentioned), Measure(now, before, Cited));
        static bool Full(TrendCoverage c) => c.Expected > 0 && (double)c.Answered / c.Expected >= 0.9;
        var comparison = current.Runs == 0 ? "no_data" : previous.Runs == 0 ? "no_previous" : mentions.MatchedCells == 0 ? "scope_changed" : Full(current) && Full(previous) ? "comparable" : "incomplete";
        Metric Shown(Metric m) => comparison == "comparable" ? m : m with { Change = null };
        var matched = Rates(now, Mentioned).Keys.Intersect(Rates(before, Mentioned).Keys).ToHashSet();
        double? Rate(IEnumerable<Seen> of, Func<Seen, bool> hit) { var a = of.Where(r => r.Answered && (matched.Count == 0 || matched.Contains(r.Cell))).ToList(); return a.Count == 0 ? null : Round(100.0 * a.Count(hit) / a.Count); }
        return new
        {
            days = input.Days, comparison, current = new { start = split, end = through, coverage = current }, previous = new { start, end = split, coverage = previous }, mentions = Shown(mentions), citations = Shown(citations),
            engines = AiEngines.All.Where(e => now.Concat(before).Any(r => r.Cell.Engine == e)).Select(e => (e, now: now.Where(r => r.Cell.Engine == e).ToList(), before: before.Where(r => r.Cell.Engine == e).ToList()))
                .Select(x => new { engine = x.e, mentions = Shown(Measure(x.now, x.before, Mentioned)), citations = Shown(Measure(x.now, x.before, Cited)) }).ToArray(),
            runs = runs.Select(r => new { runId = r.Id, createdAt = r.CreatedAt, mentionRate = Rate(rows[r.Id], Mentioned), citationRate = Rate(rows[r.Id], Cited), coverage = Count(1, rows[r.Id].ToList()) }).ToArray(),
        };
    }

    [Rpc("ai-visibility/getAiVisibilityTrendBreakdown")]
    public async Task<object> Breakdown(Ctx ctx, BreakdownInput input)
    {
        if (!DateTime.TryParse(input.End, null, System.Globalization.DateTimeStyles.AdjustToUniversal | System.Globalization.DateTimeStyles.AssumeUniversal, out var end)) throw AppError.Invalid("Invalid end time");
        var answered = Finished(ctx.ProjectId, Clock.Iso(end.AddDays(-input.Days)), Clock.Iso(end)).SelectMany(r => r.AiObservations).Where(o => o.Status == "completed" && o.AnswerMarkdown != null && o.AnswerMarkdown != "");
        var brands = await answered.Where(o => !o.Branded).SelectMany(o => o.AiMatches).GroupBy(m => new { m.Domain, m.Own })
            .Select(g => new { g.Key.Domain, g.Key.Own, Answers = g.Count(), Mentions = g.Count(m => m.Mentioned), Citations = g.Count(m => m.Cited) }).OrderByDescending(b => b.Mentions).ThenByDescending(b => b.Own).ThenBy(b => b.Domain).ToListAsync();
        var pages = await answered.SelectMany(o => o.AiSources, (o, s) => new { s.Url, o.Id, o.PromptId }).GroupBy(s => s.Url)
            .Select(g => new { Url = g.Key, Answers = g.Select(s => s.Id).Distinct().Count(), Prompts = g.Select(s => s.PromptId).Distinct().Count() }).OrderByDescending(p => p.Answers).ThenBy(p => p.Url).Take(100).ToListAsync();
        var total = brands.Sum(b => b.Mentions);
        return new { brands = brands.Select(b => new { b.Domain, b.Own, b.Answers, b.Mentions, b.Citations, share = total == 0 ? (double?)null : 100.0 * b.Mentions / total }), pages };
    }

    // ---- export ----

    [GeneratedRegex(@"^\s*[=+@-]")] private static partial Regex Formula();
    // A cell that starts like a formula would run in a spreadsheet.
    static string Csv(object? value) { var text = value?.ToString() ?? ""; return $"\"{(Formula().IsMatch(text) ? "'" + text : text).Replace("\"", "\"\"")}\""; }

    [Rpc("ai-visibility/exportAiVisibilityData")]
    public async Task<object> Export(Ctx ctx, ExportInput input)
    {
        if (input.IncludeHistory) throw new AiVisibilityError("EXPORT_SCOPE", "Choose one run to export. Prompt history can be inspected separately.");
        var results = (await Load(ctx, new(input.RunId, input.Topic, input.Engines, input.PromptId, false, input.CompetitorGap, input.Branded))).Results;
        if (results.RunId is null) throw new AiVisibilityError("NO_RESULTS", "There is no baseline or scheduled run to export. Select a manual run explicitly if that is the evidence you want.");
        var ids = results.Rows.Select(r => r.Id).ToArray();
        var answers = await Answers(o => ids.Contains(o.Id), int.MaxValue);
        var text = input.Format == "json" ? Json.Write(new { exportedAt = Clock.NowIso(), projectId = ctx.ProjectId, run = results.Run, coverage = results.Coverage, answers })
            : string.Join("\r\n", new[] { "run_id,observation_id,prompt,engine,status,collected_at,brand_mentions,citation_urls,answer" }.Concat(answers.Select(a => string.Join(',', new object?[]
            {
                a.Observation.RunId, a.Observation.Id, a.Observation.Prompt, a.Observation.Engine, a.Observation.Status, a.Observation.CollectedAt,
                string.Join("; ", a.Observation.Brands.Where(b => b.Mentioned).Select(b => AiVisibility.Label(b.Name, b.Domain, b.Own))), string.Join("; ", a.Sources.Select(s => s.Url)), a.AnswerText,
            }.Select(Csv)))));
        var id = Guid.NewGuid();
        await files.Put($"{ExportPrefix}{ctx.ProjectId}/{id}.{input.Format}", Encoding.UTF8.GetBytes(text), input.Format == "json" ? "application/json" : "text/csv; charset=utf-8");
        return new { url = $"/api/ai-visibility/download?projectId={ctx.ProjectId}&exportId={id}.{input.Format}", expiresAt = Clock.Iso(DateTime.UtcNow.AddHours(1)), format = input.Format };
    }
    public const string ExportPrefix = "ai-export/";
    public static readonly TimeSpan ExportLife = TimeSpan.FromHours(1);

    public static void Map(WebApplication app) => app.MapGet("/api/ai-visibility/download", async (HttpContext http, string projectId, string exportId, Auth.CallerService callers, FileStore files) =>
    {
        var ctx = await callers.Resolve(http, projectId, true);
        var file = await files.Get($"{ExportPrefix}{ctx.ProjectId}/{exportId}", ExportLife) ?? throw AppError.NotFound();
        http.Response.Headers.CacheControl = "private, no-store";
        return Results_(file, $"ai-visibility.{(exportId.EndsWith(".csv") ? "csv" : "json")}");
    });
    static IResult Results_(StoredFile file, string name) => Microsoft.AspNetCore.Http.Results.File(file.Content, file.ContentType, name);
}
