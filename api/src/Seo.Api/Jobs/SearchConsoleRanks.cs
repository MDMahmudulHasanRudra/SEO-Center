using System.Text;
using Hangfire;
using Microsoft.EntityFrameworkCore;
using Seo.Api.Core;
using Seo.Api.Data;
using Seo.Api.Providers;

namespace Seo.Api.Jobs;

/// <summary>Reads each tracked keyword's daily average position from Search Console, past months included.</summary>
[Service]
public class SearchConsoleRanks(SeoDb db, SearchConsole console, IBackgroundJobClient jobs, ILogger<SearchConsoleRanks> log)
{
    record Word(string Id, string Keyword, bool History);
    record State(string SiteUrl, string Country, DateOnly? Day);

    /// <summary>Queues a sync unless one is already waiting or running.</summary>
    public async Task Start(string projectId)
    {
        await db.Database.ExecuteSqlAsync($"insert into free_rank_sync (project_id) values ({projectId}) on conflict do nothing");
        if (await db.Database.ExecuteSqlAsync($"update free_rank_sync set running_since = now() where project_id = {projectId} and (running_since is null or running_since < now() - interval '30 minutes')") == 1)
            jobs.Enqueue<SearchConsoleRanks>(j => j.Sync(projectId));
    }

    [Every("41 9 * * *")]
    public async Task Daily()
    {
        foreach (var projectId in await db.Database.SqlQuery<string>($"select distinct project_id as \"Value\" from free_rank_keywords").ToListAsync())
            await Start(projectId);
    }

    [AutomaticRetry(Attempts = 0)]
    public async Task Sync(string projectId)
    {
        if (!await db.Projects.AnyAsync(p => p.Id == projectId)) return;
        await db.Database.ExecuteSqlAsync($"insert into free_rank_sync (project_id) values ({projectId}) on conflict do nothing");
        try
        {
            await Read(projectId);
            await Finish(projectId, null);
        }
        catch (SearchConsoleError e)
        {
            await Finish(projectId, e.Code == "RATE_LIMITED" ? "Google's request limit is used up for now. The rest is fetched later by itself."
                : e.LostAccess ? "Google no longer lets the app read this website. Connect Search Console again." : "Search Console did not answer. It is tried again later.");
        }
        catch (Exception e)
        {
            if (!await db.Projects.AnyAsync(p => p.Id == projectId)) return;
            log.LogError(e, "Search Console ranks failed for project {Project}", projectId);
            await Finish(projectId, "Something went wrong while reading Search Console. It is tried again later.");
        }
    }

    Task Finish(string projectId, string? error) =>
        db.Database.ExecuteSqlAsync($"update free_rank_sync set synced_at = now(), running_since = null, error = {error} where project_id = {projectId}");

    async Task Read(string projectId)
    {
        var words = await db.Database.SqlQuery<Word>($"select id as \"Id\", keyword as \"Keyword\", history as \"History\" from free_rank_keywords where project_id = {projectId}").ToListAsync();
        if (words.Count == 0 || await console.Connection(projectId) is null) return;
        var site = await console.Open(projectId);
        var state = (await db.Database.SqlQuery<State>($"select site_url as \"SiteUrl\", country as \"Country\", day as \"Day\" from free_rank_sync where project_id = {projectId}").ToListAsync())[0];
        if (state.SiteUrl != site.Url)
        {
            // Another property's numbers must not be mixed in.
            if (state.SiteUrl != "") await Forget(projectId);
            if (state.SiteUrl != "") words = words.Select(w => w with { History = false }).ToList();
            state = state with { Day = null };
            await db.Database.ExecuteSqlAsync($"update free_rank_sync set site_url = {site.Url}, day = null where project_id = {projectId}");
        }

        var (first, last) = SearchConsole.Range("last_16_months");
        var (oldest, end) = (DateOnly.Parse(first), DateOnly.Parse(last));
        // A few days again, in case Google finished counting them late.
        var recent = (state.Day ?? oldest).AddDays(-3);
        await Days(site, state.Country, words.Where(w => w.History).ToList(), recent, end);
        var fresh = words.Where(w => !w.History).ToList();
        await Days(site, state.Country, fresh, oldest, end);
        var done = fresh.Select(w => w.Id).ToArray();
        await db.Database.ExecuteSqlAsync($"update free_rank_keywords set history = true where id = any({done})");
        await db.Database.ExecuteSqlAsync($"update free_rank_sync set day = {end} where project_id = {projectId}");
        await Pages(site, state.Country, words, end);
        // The country was changed while this ran: what it wrote is for the old one.
        if (await db.Database.ExecuteSqlAsync($"update free_rank_sync set day = null where project_id = {projectId} and country <> {state.Country}") == 1)
            await Forget(projectId);
    }

    public Task Forget(string projectId) => db.Database.ExecuteSqlAsync(
        $"with gone as (delete from free_rank_days where keyword_id in (select id from free_rank_keywords where project_id = {projectId})) update free_rank_keywords set history = false, page = null where project_id = {projectId}");

    // Newest first, so the table fills with what matters before the older months arrive.
    async Task Days(SearchConsole.Site site, string country, List<Word> words, DateOnly from, DateOnly to)
    {
        if (words.Count == 0) return;
        var ids = words.ToDictionary(w => w.Keyword, w => w.Id);
        for (var end = to; end >= from; end = end.AddMonths(-3))
        {
            var start = end.AddMonths(-3).AddDays(1);
            if (start < from) start = from;
            foreach (var pattern in Patterns(ids.Keys))
            {
                var rows = (await Ask(site, country, start, end, ["date", "query"], pattern))
                    .Where(r => r.Keys is [_, var q] && ids.ContainsKey(q) && r.Position is not null).ToList();
                if (rows.Count == 0) continue;
                var (keys, days, positions) = (rows.Select(r => ids[r.Keys![1]]).ToArray(), rows.Select(r => DateOnly.Parse(r.Keys![0])).ToArray(), rows.Select(r => r.Position!.Value).ToArray());
                var (clicks, seen) = (rows.Select(r => (int)r.Clicks).ToArray(), rows.Select(r => (int)r.Impressions).ToArray());
                await db.Database.ExecuteSqlAsync($"""
                    insert into free_rank_days (keyword_id, day, position, clicks, impressions)
                    select * from unnest({keys}, {days}, {positions}, {clicks}, {seen}) as t(k, d, p, c, i) where exists (select 1 from free_rank_keywords w where w.id = t.k)
                    on conflict (keyword_id, day) do update set position = excluded.position, clicks = excluded.clicks, impressions = excluded.impressions
                    """);
            }
        }
    }

    // The page shown most for each search in the last four weeks. Positions are not taken from here: grouping by page changes how Google counts.
    async Task Pages(SearchConsole.Site site, string country, List<Word> words, DateOnly end)
    {
        var ids = words.ToDictionary(w => w.Keyword, w => w.Id);
        foreach (var pattern in Patterns(ids.Keys))
            foreach (var best in (await Ask(site, country, end.AddDays(-27), end, ["query", "page"], pattern))
                .Where(r => r.Keys is [var q, _] && ids.ContainsKey(q)).GroupBy(r => r.Keys![0]).Select(g => g.MaxBy(r => r.Impressions)!))
                await db.Database.ExecuteSqlAsync($"update free_rank_keywords set page = {best.Keys![1]} where id = {ids[best.Keys![0]]}");
    }

    async Task<List<SearchRow>> Ask(SearchConsole.Site site, string country, DateOnly start, DateOnly end, string[] by, string pattern)
    {
        // Far below Google's 1,200 a minute, so other pages of the app keep working meanwhile.
        await Task.Delay(100);
        SearchFilter[] filters = [new("query", "includingRegex", pattern), .. country == "" ? [] : new SearchFilter[] { new("country", "equals", country) }];
        return await console.Query(site, new(start.ToString("yyyy-MM-dd"), end.ToString("yyyy-MM-dd"), by, filters, SearchConsole.MaxRows, DataState: "final"));
    }

    /// <summary>Exact-match expressions for the keywords, each within Google's 4096 characters and small enough that no answer is cut off.</summary>
    public static List<string> Patterns(IEnumerable<string> keywords)
    {
        var (patterns, part, count) = (new List<string>(), new StringBuilder(), 0);
        foreach (var keyword in keywords)
        {
            var word = new StringBuilder();
            foreach (var c in keyword) { if (@"\.+*?()|[]{}^$".Contains(c)) word.Append('\\'); word.Append(c); }
            if (count > 0 && (part.Length + word.Length > 4000 || count == 100)) { patterns.Add($"^(?:{part})$"); part.Clear(); count = 0; }
            part.Append(count++ > 0 ? "|" : "").Append(word);
        }
        if (count > 0) patterns.Add($"^(?:{part})$");
        return patterns;
    }
}
