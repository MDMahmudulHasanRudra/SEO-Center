using Hangfire;
using Microsoft.EntityFrameworkCore;
using Seo.Api.Alerts;
using Seo.Api.Core;
using Seo.Api.Crawl;
using Seo.Api.Data;
using Seo.Api.Data.Entities;
using Seo.Api.Features;
using Seo.Api.Providers;

namespace Seo.Api.Autopilot.Growth;

/// <summary>Once a day, for every website whose improvements are switched on: judges older changes, warns about trouble and proposes a few new ones.</summary>
[Service]
public class Grower(SeoDb db, AutopilotState state, ISiteWriter writer, ILivePages live, TitleWriter titles, SearchConsole console, SiteAudit audits, AlertSender alerts, ILogger<Grower> log)
{
    record Data(SearchConsole.Site Site, List<SearchRow> Pages, List<SearchRow> Before, List<SearchRow> Queries);

    [Every("20 3 * * *"), AutomaticRetry(Attempts = 0), DisableConcurrentExecution(10)]
    public async Task Run()
    {
        foreach (var project in await state.Projects(Half.Seo))
        {
            CostScope.Current = AutopilotState.Scope(project);
            try { await Grow(project); }
            catch (Exception e) { log.LogError(e, "Daily improvements failed for project {Project}", project.Id); }
        }
    }

    public async Task Grow(Project project, CancellationToken stop = default)
    {
        if (string.IsNullOrEmpty(project.Domain) || !await state.Runs(project.Id, Half.Seo)) return;
        var kind = await writer.Kind(project.Id);
        var audit = await LatestAudit(project);
        var pages = audit is null ? [] : await db.AuditPages.AsNoTracking().Where(p => p.AuditId == audit.Id && p.StatusCode == 200 && p.FetchClass == "ok" && p.IsIndexable).OrderBy(p => p.Url.Length).ThenBy(p => p.Url).Take(2000).ToListAsync(stop);
        var data = await Load(project.Id);
        if (data is not null)
        {
            await Judge(project.Id, data, stop);
            await Falling(project.Id, data);
            await NotIndexed(project.Id, data, pages);
        }
        var link = $"/p/{project.Id}/growth";
        if (kind is null) { await state.Need(project.Id, Half.Seo, "connect-website", "Connect your website, so that improvements can be made to it.", $"{link}/website"); return; }
        await state.Answered(project.Id, "connect-website");
        await Improve(project, data, pages, stop);
    }

    /// <summary>The newest finished check of the website; starts one when none is recent.</summary>
    async Task<Audit?> LatestAudit(Project project)
    {
        var latest = await db.Audits.AsNoTracking().Where(a => a.ProjectId == project.Id && a.Status == "completed").OrderByDescending(a => a.StartedAt).FirstOrDefaultAsync();
        var week = Clock.Iso(DateTime.UtcNow.AddDays(-7));
        if (await db.Audits.AnyAsync(a => a.ProjectId == project.Id && (a.Status == "running" || a.StartedAt.CompareTo(week) > 0))) return latest;
        var owner = await db.Members.Where(m => m.OrganizationId == project.OrganizationId).OrderBy(m => m.Role == "owner" ? 0 : 1).Select(m => m.UserId).FirstOrDefaultAsync();
        try { if (owner is not null) await audits.Begin(project.Id, owner, new($"https://{project.Domain}", null, LighthouseStrategy: "none"), "scheduled"); }
        catch (AppError e) { log.LogInformation("No website check for {Domain}: {Message}", project.Domain, e.Message); }
        return latest;
    }

    /// <summary>Null when Search Console is not connected or does not answer.</summary>
    async Task<Data?> Load(string projectId)
    {
        try
        {
            var site = await console.Open(projectId);
            var dates = SearchConsole.Range("last_28_days");
            var before = SearchConsole.Before(dates.Start, dates.End);
            var found = await Task.WhenAll(
                console.Query(site, new(dates.Start, dates.End, ["page"], [], SearchConsole.MaxRows, 0, "web", "overall")),
                console.Query(site, new(before.Start, before.End, ["page"], [], SearchConsole.MaxRows, 0, "web", "overall")),
                console.Query(site, new(dates.Start, dates.End, ["query", "page"], [], SearchConsole.MaxRows, 0, "web", "overall")));
            return new(site, found[0], found[1], found[2]);
        }
        catch (AppError e) { log.LogInformation("No Search Console data for {Project}: {Message}", projectId, e.Message); return null; }
    }

    // ---- New changes ----

    record Candidate(string Url, Func<Task<ProposedChange?>> Make);

    async Task Improve(Project project, Data? data, List<AuditPage> pages, CancellationToken stop)
    {
        var all = Recipes.All;
        var today = (await db.Database.SqlQuery<int>($"select count(*)::int as \"Value\" from site_changes where project_id = {project.Id} and recipe = any({all}) and created_at > now() - interval '23 hours'").ToListAsync())[0];
        var waiting = await Waiting(project.Id);
        var room = Math.Min(Recipes.MostADay - today, Recipes.MostWaiting - waiting);
        if (room <= 0) return;
        var recent = (await db.Database.SqlQuery<string>($"select url as \"Value\" from site_changes where project_id = {project.Id} and url is not null and created_at > now() - make_interval(days => {Recipes.DaysBetween})").ToListAsync()).Select(Recipes.Key).ToHashSet();

        var row = await state.Read(project.Id);
        var (made, asked, failed, tries) = (0, 0, 0, 0);
        foreach (var candidate in Candidates(project, row.Profile, data, pages, stop))
        {
            // The number of tries is bounded too: each may read a page and ask the AI helper.
            // Failed ones count too; three of them mean the website is not taking changes today.
            if (made + asked + failed >= room || failed >= 3 || tries >= 25) break;
            if (recent.Contains(Recipes.Key(candidate.Url))) continue;
            tries++;
            try
            {
                if (await candidate.Make() is not { } change) continue;
                // Writing the text may have taken minutes; the pause button wins.
                if (!await state.Runs(project.Id, Half.Seo)) break;
                row = await state.Read(project.Id);
                var result = await writer.Propose(project.Id, change, row.AskSeo, stop);
                recent.Add(Recipes.Key(candidate.Url));
                if (result.Status == "applied") made++;
                else if (result.Status == "failed") failed++;
                else asked++;
            }
            catch (AppError e) { log.LogWarning("A change for {Url} was not possible: {Message}", candidate.Url, e.Message); }
        }
        var link = $"/p/{project.Id}/growth";
        static string Some(int n) => n == 1 ? "1 improvement" : $"{n} improvements";
        if (made > 0) await state.Log(project.Id, Half.Seo, "changes", $"Made {Some(made)} to your website.", link);
        if (asked > 0)
        {
            await state.Log(project.Id, Half.Seo, "changes", $"Prepared {Some(asked)} for your website.", link);
            var open = await Waiting(project.Id);
            await state.Need(project.Id, Half.Seo, "changes", open == 1 ? "1 website change waits for you." : $"{open} website changes wait for you.", link);
        }
    }

    async Task<int> Waiting(string projectId) => (await db.Database.SqlQuery<int>($"select count(*)::int as \"Value\" from site_changes where project_id = {projectId} and status in ('waiting', 'byhand') and recipe <> 'article'").ToListAsync())[0];

    /// <summary>Everything worth doing, most useful first. Each is only worked out when its turn comes.</summary>
    IEnumerable<Candidate> Candidates(Project project, Profile profile, Data? data, List<AuditPage> pages, CancellationToken stop)
    {
        var domain = project.Domain!;
        var home = $"https://{domain}/";
        var business = profile.Sender.Business is { Length: > 0 } name ? name : profile.Business;
        bool Ours(string url) => Urls.SameSite(url, home);
        var rows = data?.Queries.Where(r => r.Keys is [_, _] && Ours(r.Keys[1])).ToList() ?? [];
        var plain = rows.Where(r => !Recipes.Brand(r.Keys![0], domain, business)).ToList();
        var used = pages.Select(p => p.Title).OfType<string>().Where(t => t != "").ToHashSet(StringComparer.OrdinalIgnoreCase);
        string[] Searches(string url) => rows.Where(r => Recipes.Key(r.Keys![1]) == Recipes.Key(url)).OrderByDescending(r => r.Impressions).Take(5).Select(r => r.Keys![0]).ToArray();
        TitleAsk Ask(LivePage page, string[] searches) => new(Recipes.Path(page.Url), profile.Language, page.Title, page.Description, searches, Recipes.Cut(page.Text, 1200), business, profile.Facts.Take(6).ToArray(), used.Take(20).ToArray());

        foreach (var weak in Recipes.LowClicks(plain))
            yield return new(weak.Url, async () =>
            {
                if (await live.Get(weak.Url, stop) is not { } page) return null;
                if (await titles.Write(Ask(page, Searches(weak.Url)), stop) is not { } answer || answer.Title == page.Title) return null;
                used.Add(answer.Title!);
                return new("title", weak.Url, $"Better title for {Recipes.Path(weak.Url)}",
                    $"People see this page in Google when they search \"{weak.Query}\" (place {weak.Numbers.Position:0}), but only {weak.Numbers.Ctr * 100:0.#}% click it. Your other pages at that place get about {weak.Usual * 100:0.#}%.",
                    new(answer.Title, answer.Description), Baseline: new { oldTitle = page.Title, oldDescription = page.Description, query = weak.Query, weak.Numbers.Clicks, weak.Numbers.Impressions, weak.Numbers.Position });
            });

        // Missing or repeated titles and descriptions, from the latest website check, confirmed on the page as it is now.
        var duplicateTitles = pages.Where(p => !string.IsNullOrWhiteSpace(p.Title)).GroupBy(p => p.Title!).SelectMany(g => g.Skip(1)).Select(p => p.Id).ToHashSet();
        var duplicateDescriptions = pages.Where(p => !string.IsNullOrWhiteSpace(p.MetaDescription)).GroupBy(p => p.MetaDescription!).SelectMany(g => g.Skip(1)).Select(p => p.Id).ToHashSet();
        foreach (var found in pages.Where(p => Ours(p.Url) && (p.CanonicalUrl is null || Recipes.Key(p.CanonicalUrl) == Recipes.Key(p.Url)) && (string.IsNullOrWhiteSpace(p.Title) || string.IsNullOrWhiteSpace(p.MetaDescription) || duplicateTitles.Contains(p.Id) || duplicateDescriptions.Contains(p.Id))))
            yield return new(found.Url, async () =>
            {
                if (await live.Get(found.Url, stop) is not { } page) return null;
                var badTitle = page.Title == "" || duplicateTitles.Contains(found.Id) && page.Title == found.Title;
                var badDescription = page.Description == "" || duplicateDescriptions.Contains(found.Id) && page.Description == found.MetaDescription;
                if (!badTitle && !badDescription) return null;
                var answer = await titles.Write(Ask(page, Searches(found.Url)), stop);
                var title = badTitle ? answer?.Title ?? Recipes.PlainTitle(page, business) : null;
                var description = badDescription ? answer?.Description ?? Recipes.PlainDescription(page) : null;
                if (title is not null && (title == page.Title || !used.Add(title))) title = null;
                if (title is null && description is null) return null;
                var recipe = page.Title == "" || page.Description == "" ? "missing-meta" : badTitle ? "duplicate-title" : "duplicate-description";
                var what = title is not null && description is not null ? "title and description" : title is not null ? "title" : "description";
                var reason = recipe switch
                {
                    "missing-meta" => $"This page has no {(page.Title == "" ? "title" : "description")}, so Google has to make one up.",
                    "duplicate-title" => "Another page has the same title, so people can't tell them apart in Google.",
                    _ => "Another page has the same description.",
                };
                return new(recipe, found.Url, $"{(recipe == "missing-meta" ? "Add a" : "Give its own")} {what} to {Recipes.Path(found.Url)}", reason, new(title, description), Baseline: new { oldTitle = page.Title, oldDescription = page.Description });
            });

        foreach (var candidate in LinkCandidates(project.Id, pages, plain, Ours, stop)) yield return candidate;

        yield return new(home, async () =>
        {
            if (await live.Get(home, stop) is not { } page || page.JsonLd.Contains("Organization") || page.JsonLd.Contains("LocalBusiness")) return null;
            if (Recipes.Organization(page, business, profile.Sender.Phone, profile.Sender.PostalAddress) is not { } data) return null;
            return new("schema", home, "Tell Google who runs this website", $"The home page shows your business's name{(data.Type == "LocalBusiness" ? " and address" : "")}, but not in the form search engines read. Visitors see no difference.", new(JsonLd: data.Json), Baseline: new { type = data.Type });
        });

        // Blog posts that don't say they are articles.
        foreach (var post in pages.Where(p => Ours(p.Url) && !p.HasStructuredData && p.WordCount >= 300 && Recipes.Key(p.Url) != Recipes.Key(home)).Take(10))
            yield return new(post.Url, async () =>
            {
                if ((await writer.Read(project.Id, post.Url, stop))?.ObjectType != "post") return null;
                if (await live.Get(post.Url, stop) is not { } page || page.JsonLd != "" || Recipes.Article(page) is not { } json) return null;
                return new("schema", post.Url, $"Mark {Recipes.Path(post.Url)} as an article", "Search engines read this form to know the page is an article. Visitors see no difference.", new(JsonLd: json), Baseline: new { type = "Article" });
            });
    }

    /// <summary>One link to a page that needs help, from a page that already uses the words for it.</summary>
    IEnumerable<Candidate> LinkCandidates(string projectId, List<AuditPage> pages, List<SearchRow> queries, Func<string, bool> ours, CancellationToken stop)
    {
        // Almost on the first page of Google, or hard to reach within the website.
        var near = queries.GroupBy(r => r.Keys![1]).Select(g => (Url: g.Key, Numbers: Recipes.Sum(g))).Where(p => p.Numbers.Position is >= 8 and <= 20 && p.Numbers.Impressions >= 100).OrderByDescending(p => p.Numbers.Impressions)
            .Select(p => (p.Url, Why: $"This page is at place {p.Numbers.Position:0} in Google. A link from another of your pages helps Google see that it matters."));
        var hidden = pages.Where(p => ours(p.Url) && (p.CrawlDepth >= 3 || p.CrawlDepth is null && p.InSitemap)).Select(p => (p.Url, Why: "Visitors and Google can hardly find this page: it takes many clicks, or none of your pages links to it."));
        var sources = pages.Where(p => ours(p.Url) && p.WordCount >= 150).OrderByDescending(p => p.WordCount).Take(15).ToList();
        var bodies = new Dictionary<string, PageSnapshot?>();
        foreach (var (target, why) in near.Concat(hidden).DistinctBy(t => Recipes.Key(t.Url)).Take(10))
        {
            var page = pages.FirstOrDefault(p => Recipes.Key(p.Url) == Recipes.Key(target));
            var phrases = queries.Where(r => Recipes.Key(r.Keys![1]) == Recipes.Key(target)).OrderByDescending(r => r.Impressions).Take(3).Select(r => r.Keys![0])
                .Concat([page?.Title?.Split('|', '–', '—', '-', ':')[0] ?? ""]).Where(p => p.Trim().Contains(' ')).ToArray();
            if (phrases.Length == 0) continue;
            foreach (var source in sources.Where(s => Recipes.Key(s.Url) != Recipes.Key(target)))
                yield return new(source.Url, async () =>
                {
                    if (!bodies.TryGetValue(source.Url, out var body)) bodies[source.Url] = body = await writer.Read(projectId, source.Url, stop);
                    if (body is not { BodyEditable: true, Html: { } html }) return null;
                    // One link to the same page is enough.
                    if (await live.Get(source.Url, stop) is not { } seen || seen.Links.Any(l => Recipes.Key(l) == Recipes.Key(target)) || new Uri(target).AbsolutePath != "/" && html.Contains(new Uri(target).AbsolutePath + "\"")) return null;
                    if (Recipes.AddLink(html, target, phrases) is not { } linked) return null;
                    return new("internal-link", source.Url, $"Add a link on {Recipes.Path(source.Url)} to {Recipes.Path(target)}", why, new(Html: linked.Html), Baseline: new { target, linkText = linked.Words });
                });
        }
    }

    // ---- Older changes ----

    record Applied(string Id, string Recipe, string Url, string? BaselineJson, DateTime AppliedAt);

    async Task Judge(string projectId, Data data, CancellationToken stop)
    {
        var all = Recipes.All;
        // Four weeks after, plus the days Google is still counting.
        var due = await db.Database.SqlQuery<Applied>($"""
            select id as "Id", recipe as "Recipe", url as "Url", baseline::text as "BaselineJson", applied_at as "AppliedAt" from site_changes
            where project_id = {projectId} and status = 'applied' and judged_at is null and url is not null and recipe = any({all}) and applied_at < now() - interval '33 days'
            order by applied_at limit 10
            """).ToListAsync();
        foreach (var change in due)
        {
            var target = change.Recipe == "internal-link" ? (Json.Read<Dictionary<string, object>>(change.BaselineJson)?.GetValueOrDefault("target")?.ToString() ?? change.Url) : change.Url;
            var old = change.AppliedAt < DateTime.UtcNow.AddDays(-90);
            var applied = SearchConsole.Day(change.AppliedAt);
            (Numbers Page, Numbers Others) before, after;
            try
            {
                var seen = (await console.Inspect(data.Site, [change.Url]))[0].Result?["indexStatusResult"]?["lastCrawlTime"].Text();
                // Google has not read the page since: there is nothing to judge yet.
                if (!old && DateTime.TryParse(seen, null, System.Globalization.DateTimeStyles.AdjustToUniversal, out var crawled) && crawled < change.AppliedAt) continue;
                before = await Window(data.Site, SearchConsole.Shift(applied, -28), SearchConsole.Shift(applied, -1), target);
                after = await Window(data.Site, SearchConsole.Shift(applied, 3), SearchConsole.Shift(applied, 30), target);
            }
            catch (AppError e) { log.LogInformation("A change was not judged: {Message}", e.Message); return; }
            var title = Recipes.Titles.Contains(change.Recipe);
            var judged = Recipes.Judge(title, before.Page, after.Page, before.Others, after.Others) ?? (old ? ("none", "Not enough people see this page in Google to tell.") : null);
            if (judged is not { } verdict) continue;
            if (verdict.Verdict == "hurt" && title)
            {
                if (!await state.Runs(projectId, Half.Seo)) return;
                var undone = await writer.Undo(projectId, change.Id, stop);
                var back = undone.Status == "undone";
                verdict.Text += back ? " The old title was put back." : $" {undone.Message}";
                await state.Log(projectId, Half.Seo, "undone", back ? $"Put back the old title of {Recipes.Path(change.Url)}: after the change fewer people clicked it." : $"The new title of {Recipes.Path(change.Url)} did worse, but the old one could not be put back.", $"/p/{projectId}/growth");
            }
            await db.Database.ExecuteSqlAsync($"update site_changes set verdict = {verdict.Verdict}, result = {Json.Write(new { verdict.Text })}::jsonb, judged_at = now() where id = {change.Id} and project_id = {projectId}");
        }
    }

    async Task<(Numbers Page, Numbers Others)> Window(SearchConsole.Site site, string from, string to, string url)
    {
        var rows = await console.Query(site, new(from, to, ["page"], [], SearchConsole.MaxRows, 0, "web", "overall"));
        bool Own(SearchRow r) => r.Key is not null && Recipes.Key(r.Key) == Recipes.Key(url);
        return (Recipes.Sum(rows.Where(Own)), Recipes.Sum(rows.Where(r => !Own(r))));
    }

    // ---- Warnings ----

    async Task Falling(string projectId, Data data)
    {
        var fresh = new List<Recipes.Falling>();
        foreach (var page in Recipes.Fallen(data.Pages, data.Before))
            if (await db.Database.ExecuteSqlAsync($"""
                insert into growth_seen (project_id, kind, url) values ({projectId}, 'falling', {page.Url})
                on conflict (project_id, kind, url) do update set at = now() where growth_seen.at < now() - make_interval(days => {Recipes.DaysBetween})
                """) > 0) fresh.Add(page);
        if (fresh.Count == 0) return;
        var worst = fresh[0];
        var text = $"{(fresh.Count == 1 ? "A page gets" : $"{fresh.Count} pages get")} fewer visitors from Google. {Recipes.Path(worst.Url)} went from {worst.Before:0} to {worst.Now:0} visits in four weeks: {worst.Reason}.";
        await state.Log(projectId, Half.Seo, "falling", text, $"/p/{projectId}/search-performance");
        await alerts.Raise(projectId, new("autopilot", "Fewer visitors from Google", text, alerts.Link($"/p/{projectId}/search-performance")));
    }

    record Missing(string Url, string Detail);

    /// <summary>Asks Google about ten sitemap pages a day. One it still does not have two weeks after we first saw it is worth telling.</summary>
    async Task NotIndexed(string projectId, Data data, List<AuditPage> pages)
    {
        var listed = pages.Where(p => p.InSitemap).Select(p => p.Url).Take(500).ToArray();
        foreach (var url in listed) await db.Database.ExecuteSqlAsync($"insert into growth_seen (project_id, kind, url, at) values ({projectId}, 'inspect', {url}, 'epoch') on conflict do nothing");
        var due = (await db.Database.SqlQuery<string>($"""
            select url as "Value" from growth_seen where project_id = {projectId} and kind = 'inspect' and url = any({listed}) and first_at < now() - interval '14 days' and at < now() - interval '7 days' order by at limit 10
            """).ToListAsync()).ToArray();
        if (due.Length > 0)
        {
            try
            {
                foreach (var answer in await console.Inspect(data.Site, due))
                {
                    if (answer.Result?["indexStatusResult"] is not { } status) continue;
                    var detail = status["verdict"].Text() == "PASS" ? null : status["coverageState"].Text() ?? "not in Google";
                    await db.Database.ExecuteSqlAsync($"update growth_seen set at = now(), detail = {detail} where project_id = {projectId} and kind = 'inspect' and url = {answer.Url}");
                }
            }
            catch (AppError e) { log.LogInformation("Google could not be asked about pages: {Message}", e.Message); }
        }
        var missing = await db.Database.SqlQuery<Missing>($"select url as \"Url\", detail as \"Detail\" from growth_seen where project_id = {projectId} and kind = 'inspect' and url = any({listed}) and detail is not null order by url").ToListAsync();
        if (missing.Count == 0) { await state.Answered(projectId, "not-indexed"); return; }
        var examples = string.Join("; ", missing.Take(3).Select(m => $"{Recipes.Path(m.Url)} ({m.Detail})"));
        await state.Need(projectId, Half.Seo, "not-indexed", $"{(missing.Count == 1 ? "1 page is" : $"{missing.Count} pages are")} not in Google: {examples}. Check that the page is useful and linked from your other pages.", $"/p/{projectId}/search-performance");
    }
}
