using Microsoft.EntityFrameworkCore;
using Seo.Api.Core;
using Seo.Api.Data;
using Seo.Api.Providers;

namespace Seo.Api.Features;

/// <summary>Keywords worth looking up first, from Search Console and what we know about the website.</summary>
public class KeywordSuggestions(SearchConsole console, SeoDb db, WebsiteResearch research, AiResearch ai)
{
    const int Most = 10, PerBand = 3, GoalClicks = 100;
    static readonly (string Reason, int First, int Last)[] Bands = [("close_to_top_three", 4, 6), ("close_to_page_one", 11, 20)];
    public record Suggestion(string Keyword, string Reason);

    static bool Short(string keyword) => keyword.Split(' ', StringSplitOptions.RemoveEmptyEntries).Length <= 3;
    public static string[] Topics(string? saved) => (saved ?? "").Split('\n', StringSplitOptions.RemoveEmptyEntries | StringSplitOptions.TrimEntries);

    [Rpc("keywords/getKeywordSuggestions")]
    public async Task<object> Get(Ctx ctx)
    {
        var topics = Topics(ctx.Project.AiResearchKeywords);
        var (found, goal, connected) = (new List<Suggestion>(), (Suggestion?)null, true);
        try
        {
            var (start, end) = SearchConsole.Range("last_28_days");
            var searches = SearchConsole.BestPages(await console.Query(await console.Open(ctx.ProjectId), new(start, end, ["query", "page"], RowLimit: 1000))).Where(r => Short(r.Query)).OrderByDescending(r => r.Impressions).ToList();
            var bands = Bands.Select(b => searches.Where(r => Math.Round(r.Position) >= b.First && Math.Round(r.Position) <= b.Last).Select(r => (Idea: new Suggestion(r.Query, b.Reason), r.Clicks)).ToList()).ToList();
            found.AddRange(bands.SelectMany(b => b.Take(PerBand)).Select(x => x.Idea));
            goal = bands.SelectMany(b => b).OrderByDescending(x => x.Clicks).FirstOrDefault(x => x.Clicks >= GoalClicks).Idea;
        }
        catch (SearchConsoleError e) when (e.LostAccess) { connected = false; }
        found.AddRange(topics.Where(Short).Select(t => new Suggestion(t, "from_your_site")));
        return new
        {
            goalKeyword = goal, suggestions = found.Select(s => s with { Keyword = KeywordData.Normalize(s.Keyword) }).DistinctBy(s => s.Keyword).Take(Most),
            canGenerate = !string.IsNullOrEmpty(ctx.Project.Domain) && topics.Length == 0, searchConsoleConnected = connected,
        };
    }

    /// <summary>Reads the website and keeps the topics it covers, for a project that has none.</summary>
    [Rpc("keywords/generateKeywordSuggestions")]
    public async Task Generate(Ctx ctx)
    {
        if (string.IsNullOrEmpty(ctx.Project.Domain)) throw AppError.Invalid("Add your website in project settings to get suggestions.");
        if (Topics(await db.Projects.Where(p => p.Id == ctx.ProjectId).Select(p => p.AiResearchKeywords).SingleAsync()).Length > 0) return;
        CostScope.Current = ctx;
        var found = await research.Run(ctx.Project.Domain, ctx.Project, skipCompetitors: true);
        await ai.SaveTopics(ctx.ProjectId, found.SuggestedTopics, found.SuggestedKeywords);
    }
}
