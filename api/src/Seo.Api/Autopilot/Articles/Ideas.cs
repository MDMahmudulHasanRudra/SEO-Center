using Microsoft.EntityFrameworkCore;
using Seo.Api.Core;
using Seo.Api.Data;
using Seo.Api.Features;
using Seo.Api.Providers;

namespace Seo.Api.Autopilot.Articles;

/// <summary>Where ideas come from: searches the website appears for without a fitting page, else what people type about what the business sells.</summary>
[Service]
public class ArticleIdeas(SeoDb db, SearchConsole console, IArticleWorld world)
{
    public const int Open = 8;

    /// <summary>Adds an idea unless one about the same thing exists already, rejected ones included.</summary>
    public async Task<bool> Add(string projectId, string topic, string why, string source, Profile profile)
    {
        topic = topic.Trim();
        var key = ArticleText.Key(topic, ArticleText.Places(profile));
        if (key == "") return false;
        var keys = await db.Database.SqlQuery<string>($"select key as \"Value\" from articles where project_id = {projectId}").ToListAsync();
        if (keys.Any(k => ArticleText.Same(k, key))) return false;
        var id = Guid.NewGuid().ToString("N");
        return await db.Database.ExecuteSqlAsync($"""
            insert into articles (id, project_id, topic, key, why, source, sort)
            values ({id}, {projectId}, {topic}, {key}, {why}, {source}, (select coalesce(max(sort), 0) + 1 from articles where project_id = {projectId}))
            on conflict (project_id, key) do nothing
            """) > 0;
    }

    /// <summary>Fills the list up to a handful. Returns how many were added.</summary>
    public async Task<int> Find(Data.Entities.Project project, Profile profile, CancellationToken stop)
    {
        var have = await db.Database.SqlQuery<int>($"select count(*)::int as \"Value\" from articles where project_id = {project.Id} and state = 'idea'").SingleAsync();
        var room = Open - have;
        if (room <= 0) return 0;
        var own = ArticleText.Words($"{profile.Business} {project.Domain?.Split('.')[0]}").Where(w => w.Length > 3).ToHashSet();
        var titles = project.Domain is { Length: > 0 } domain
            ? (await world.Pages(domain, 15)).Select(p => ArticleText.Meaning($"{p.Title} {Uri.UnescapeDataString(new Uri(p.Url).AbsolutePath)}")).ToList() : [];
        bool Fits(string topic)
        {
            var meaning = ArticleText.Meaning(topic, ArticleText.Places(profile));
            // A page that already says all of it is the page to improve, and a search for the business itself needs no article.
            return meaning.Count > 0 && !meaning.Overlaps(own) && !titles.Any(meaning.IsSubsetOf) && ArticleText.Words(topic).Count is >= 2 and <= 12;
        }

        var added = 0;
        foreach (var (query, seen) in await Searches(project.Id))
            if (added < room && Fits(query) && await Add(project.Id, query, $"People saw your website {seen:0} times for this search, but no page answers it well.", "search", profile)) added++;
        if (added >= room) return added;

        var seeds = profile.Sells.Split([',', ';', '.', '\n', '/'], StringSplitOptions.TrimEntries | StringSplitOptions.RemoveEmptyEntries)
            .Where(s => s.Length <= 60).Take(3);
        var country = profile.Areas.FirstOrDefault()?.Country is { Length: 2 } code ? code.ToLowerInvariant() : "us";
        var fromSuggest = 0;
        foreach (var seed in seeds)
            foreach (var query in KeywordIdeas.Queries(seed, profile.Language, "questions").Take(3))
            {
                if (added >= room || fromSuggest >= 5) return added;
                foreach (var phrase in await world.Typed(query, profile.Language, country, stop))
                    if (added < room && fromSuggest < 5 && Fits(phrase) && await Add(project.Id, phrase, $"People type this when they look into “{seed}”.", "suggest", profile)) (added, fromSuggest) = (added + 1, fromSuggest + 1);
            }
        return added;
    }

    /// <summary>Searches shown often where the best page sits past the second page of results.</summary>
    async Task<List<(string Query, double Impressions)>> Searches(string projectId)
    {
        try
        {
            if (await console.Connection(projectId) is null) return [];
            var (start, end) = SearchConsole.Range("last_28_days");
            var rows = await console.Query(await console.Open(projectId), new(start, end, ["query", "page"], RowLimit: 5000));
            return [.. rows.Where(r => r.Keys is [_, _] && r.Position is not null).GroupBy(r => r.Keys![0])
                .Where(g => g.Min(r => r.Position) > 20 && g.Sum(r => r.Impressions) >= 20)
                .Select(g => (g.Key, g.Sum(r => r.Impressions))).OrderByDescending(x => x.Item2).Take(30)];
        }
        catch (AppError) { return []; }
    }
}
