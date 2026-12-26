using System.ComponentModel.DataAnnotations;
using Hangfire;
using Microsoft.EntityFrameworkCore;
using Seo.Api.Auth;
using Seo.Api.Core;
using Seo.Api.Crawl;
using Seo.Api.Data;
using Seo.Api.Providers;

namespace Seo.Api.Autopilot.Articles;

/// <summary>The articles page's functions and the work behind them: writing, publishing and the hourly round.</summary>
[Service]
public class ArticleDesk(SeoDb db, AutopilotState state, ArticleIdeas ideas, IArticleModel model, IArticleWorld world, ISiteWriter site, SearchConsole console, Cache cache,
    IBackgroundJobClient jobs, ILogger<ArticleDesk> log)
{
    public record Row(string Id, string Topic, string Why, string Source, string State, string? Title, string? Description, string? Body, string ChecksJson, bool Blocked,
        string? ChangeId, string? Url, string? Message, DateTime? SentAt, string? ChangeStatus, string? ChangeUrl);
    public record IdInput([Required, MaxLength(64)] string Id);
    public record AddInput([Required, MaxLength(120)] string Topic);
    public record MoveInput([Required, MaxLength(64)] string Id, bool Up);
    public record SaveInput([Required, MaxLength(64)] string Id, [Required, MaxLength(150)] string Title, [MaxLength(300)] string? Description, [Required, MaxLength(30_000)] string Body);
    public record PublishInput([Required, MaxLength(64)] string Id, bool Draft = false);

    static readonly string Columns = """
        a.id as "Id", a.topic as "Topic", a.why as "Why", a.source as "Source", a.state as "State", a.title as "Title", a.description as "Description", a.body as "Body", a.checks::text as "ChecksJson",
        a.blocked as "Blocked", a.change_id as "ChangeId", a.url as "Url", a.message as "Message", a.sent_at as "SentAt", c.status as "ChangeStatus", c.url as "ChangeUrl"
        from articles a left join site_changes c on c.id = a.change_id and c.project_id = a.project_id
        """;

    // Only the fixed column list is written into the SQL; values are parameters.
#pragma warning disable EF1002
    Task<List<Row>> Rows(string projectId) => db.Database.SqlQueryRaw<Row>($"select {Columns} where a.project_id = {{0}} and a.state <> 'rejected' order by a.sort", projectId).ToListAsync();
    async Task<Row> One(string projectId, string id) =>
        (await db.Database.SqlQueryRaw<Row>($"select {Columns} where a.project_id = {{0}} and a.id = {{1}}", projectId, id).ToListAsync()).FirstOrDefault() ?? throw AppError.NotFound();

#pragma warning restore EF1002

    static string[] Facts(Profile p) => [.. p.Facts.Where(f => !string.IsNullOrWhiteSpace(f))];
    static int PerWeek(Profile p) => Math.Clamp(p.MostArticlesPerWeek, 0, 2);
    // A change the owner rejected, undid or that failed leaves the article theirs to decide again.
    static string Where(Row r) => r.State != "sent" ? r.State : r.ChangeStatus switch { "rejected" or "undone" or "failed" => "ready", "waiting" or "byhand" => "waiting-change", _ => "published" };
    string Link(string projectId) => $"/p/{projectId}/growth/articles";

    [Rpc("articles/list")]
    public async Task<object> List(Ctx ctx, CancellationToken stop)
    {
        await Unstick(ctx.ProjectId);
        var auto = await state.Read(ctx.ProjectId);
        var (seen, connected) = await Seen(ctx.ProjectId);
        var rows = await Rows(ctx.ProjectId);
        return new
        {
            AiReady = model.Configured, FactCount = Facts(auto.Profile).Length, Website = await site.Kind(ctx.ProjectId), SearchConsole = connected, PerWeek = PerWeek(auto.Profile), Paused = auto.PausedAt is not null,
            Ideas = rows.Where(r => r.State == "idea").Select(r => new { r.Id, r.Topic, r.Why, r.Message }),
            Writing = rows.Where(r => r.State is "writing").Select(r => new { r.Id, r.Topic }),
            Waiting = rows.Where(r => Where(r) is "ready" or "publishing" or "waiting-change").Select(r => new
            {
                r.Id, r.Topic, Title = r.Title ?? r.Topic, Checks = Json.Read<string[]>(r.ChecksJson) ?? [], r.Blocked, r.Message,
                OnWebsite = Where(r) == "waiting-change" ? r.ChangeStatus : null,
            }),
            Published = rows.Where(r => Where(r) == "published").OrderByDescending(r => r.SentAt).Select(r => new
            {
                r.Id, Title = r.Title ?? r.Topic, Url = r.ChangeUrl ?? r.Url, r.SentAt, Draft = r.Message == "draft", Result = Result(r, seen, connected),
            }),
        };
    }

    [Rpc("articles/get")]
    public async Task<object> Get(Ctx ctx, IdInput input)
    {
        var r = await One(ctx.ProjectId, input.Id);
        return new { r.Id, r.Topic, Title = r.Title ?? r.Topic, Description = r.Description ?? "", Body = r.Body ?? "", Checks = Json.Read<string[]>(r.ChecksJson) ?? [], r.Blocked };
    }

    [Rpc("articles/addIdea")]
    public async Task<object> AddIdea(Ctx ctx, AddInput input)
    {
        var profile = (await state.Read(ctx.ProjectId)).Profile;
        return await ideas.Add(ctx.ProjectId, input.Topic, "You asked for this one.", "owner", profile)
            ? new { Ok = true, Message = "Added to the list." } : new { Ok = false, Message = "There is already an idea or article about this." };
    }

    [Rpc("articles/findIdeas")]
    public async Task<object> FindIdeas(Ctx ctx, CancellationToken stop)
    {
        CostScope.Current = ctx;
        var added = await ideas.Find(ctx.Project, (await state.Read(ctx.ProjectId)).Profile, stop);
        return new { Ok = added > 0, Message = added > 0 ? $"Added {added} new {(added == 1 ? "idea" : "ideas")}." : "No new ideas right now. You can add your own." };
    }

    /// <summary>Changes places with the idea above or below.</summary>
    [Rpc("articles/move")]
    public async Task Move(Ctx ctx, MoveInput input)
    {
        var list = (await Rows(ctx.ProjectId)).Where(r => r.State == "idea").Select(r => r.Id).ToList();
        var from = list.IndexOf(input.Id);
        if (from < 0) throw AppError.NotFound();
        var to = from + (input.Up ? -1 : 1);
        if (to < 0 || to >= list.Count) return;
        await db.Database.ExecuteSqlAsync($"""
            update articles a set sort = b.sort, updated_at = now() from articles b
            where a.project_id = {ctx.ProjectId} and b.project_id = a.project_id and ((a.id = {list[from]} and b.id = {list[to]}) or (a.id = {list[to]} and b.id = {list[from]}))
            """);
    }

    [Rpc("articles/reject")]
    public async Task Reject(Ctx ctx, IdInput input)
    {
        var r = await One(ctx.ProjectId, input.Id);
        if (Where(r) is not ("idea" or "ready")) throw AppError.Invalid("This one can no longer be removed here.");
        await db.Database.ExecuteSqlAsync($"update articles set state = 'rejected', updated_at = now() where id = {r.Id} and project_id = {ctx.ProjectId}");
        await state.Answered(ctx.ProjectId, "article-ready", r.Id);
    }

    [Rpc("articles/write")]
    public async Task<object> WriteNow(Ctx ctx, IdInput input)
    {
        var r = await One(ctx.ProjectId, input.Id);
        var profile = (await state.Read(ctx.ProjectId)).Profile;
        if (!model.Configured) return new { Ok = false, Message = "Connect an AI helper first. Writing needs one." };
        if (Facts(profile).Length < 2) return new { Ok = false, Message = "Add at least two true facts about your business first, so the article says something real." };
        if (await db.Database.ExecuteSqlAsync($"update articles set state = 'writing', message = null, updated_at = now() where id = {r.Id} and project_id = {ctx.ProjectId} and state = 'idea'") == 0)
            return new { Ok = false, Message = "This one is already being written." };
        var (projectId, id) = (ctx.ProjectId, r.Id);
        jobs.Enqueue<ArticleDesk>(d => d.Write(projectId, id, CancellationToken.None));
        return new { Ok = true, Message = "Writing now. This takes a few minutes." };
    }

    [Rpc("articles/save")]
    public async Task<object> Save(Ctx ctx, SaveInput input)
    {
        var r = await One(ctx.ProjectId, input.Id);
        if (Where(r) != "ready") throw AppError.Invalid("This article can no longer be edited here.");
        var profile = (await state.Read(ctx.ProjectId)).Profile;
        var failed = ArticleGate.Check(ArticleWriter.Input(r.Topic, input.Title.Trim(), input.Description?.Trim() ?? "", input.Body, profile, await Pages(ctx.Project.Domain), ctx.Project.Domain));
        await db.Database.ExecuteSqlAsync($"""
            update articles set state = 'ready', change_id = null, title = {input.Title.Trim()}, description = {input.Description?.Trim() ?? ""}, body = {input.Body},
              checks = {Json.Write(failed.Select(f => f.Text))}::jsonb, blocked = {failed.Any(f => f.Blocking)}, message = null, updated_at = now() where id = {r.Id} and project_id = {ctx.ProjectId}
            """);
        return new { Checks = failed.Select(f => f.Text), Blocked = failed.Any(f => f.Blocking) };
    }

    /// <summary>The owner's own yes. The checks that are a matter of judgment were shown to them; the others still hold.</summary>
    [Rpc("articles/publish")]
    public async Task<object> Publish(Ctx ctx, PublishInput input, CancellationToken stop)
    {
        ctx.Require(Permissions.ManageIntegrations);
        var r = await One(ctx.ProjectId, input.Id);
        if (Where(r) != "ready") throw AppError.Invalid("This article is not waiting to be published.");
        if (r.Blocked) return new { Ok = false, Message = "Fix the problems listed on this article first." };
        if ((await state.Read(ctx.ProjectId)).PausedAt is not null) return new { Ok = false, Message = "The autopilot is paused. Start it again to publish." };
        if (await site.Kind(ctx.ProjectId) is null) return new { Ok = false, Message = "Connect your website first." };
        CostScope.Current = ctx;
        var result = await Send(ctx.ProjectId, ctx.Project.Domain, r, publish: !input.Draft, ask: false, stop);
        return new { Ok = result is { Status: not "failed" }, Message = result?.Message ?? "It is already being published." };
    }

    /// <summary>Hands the article to the website writer once. Null when somebody else is doing that.</summary>
    async Task<ChangeResult?> Send(string projectId, string? domain, Row r, bool publish, bool ask, CancellationToken stop)
    {
        // The row is claimed first, so two clicks or two jobs never make two posts.
        if (await db.Database.ExecuteSqlAsync($"update articles set state = 'publishing', updated_at = now() where id = {r.Id} and project_id = {projectId} and state in ('ready', 'sent') and change_id is not distinct from {r.ChangeId}") == 0) return null;
        var profile = (await state.Read(projectId)).Profile;
        ChangeResult result;
        try
        {
            var post = new NewPost(r.Title!, ArticleText.Html(r.Body!, domain), null, r.Title, r.Description, profile.Language, publish);
            result = await site.Propose(projectId, new("article", null, $"New article: {r.Title}", r.Why, new PageEdit(Create: post), r.Id), ask, stop);
        }
        catch (Exception e)
        {
            var why = e is AppError app ? app.Message : "The website could not be reached. Try again.";
            log.LogWarning(e, "Article {Article} was not published", r.Id);
            await db.Database.ExecuteSqlAsync($"update articles set state = 'ready', change_id = null, message = {why}, updated_at = now() where id = {r.Id}");
            return new("", "failed", why, null);
        }
        if (result.Status == "failed")
        {
            await db.Database.ExecuteSqlAsync($"update articles set state = 'ready', change_id = null, message = {result.Message}, updated_at = now() where id = {r.Id}");
            return result;
        }
        var note = publish ? null : "draft";
        await db.Database.ExecuteSqlAsync($"update articles set state = 'sent', change_id = {result.Id}, url = {result.Url}, message = {note}, sent_at = now(), updated_at = now() where id = {r.Id}");
        await state.Answered(projectId, "article-ready", r.Id);
        if (result.Status == "applied") await state.Log(projectId, Half.Seo, "article", publish ? $"Published an article: {r.Title}" : $"Saved a draft on your website: {r.Title}", Link(projectId), r.Id);
        return result;
    }

    async Task<List<SitePage>> Pages(string? domain) => domain is { Length: > 0 } ? await world.Pages(domain, 6) : [];

    /// <summary>A restart in the middle of writing or publishing must not leave a row stuck.</summary>
    Task Unstick(string projectId) => db.Database.ExecuteSqlAsync($"""
        update articles set state = case state when 'writing' then 'idea' else 'ready' end,
          message = case state when 'writing' then 'Writing was interrupted. Start it again.' else 'Publishing was interrupted. Look at your website before you try again.' end, updated_at = now()
        where project_id = {projectId} and state in ('writing', 'publishing') and updated_at < now() - interval '1 hour'
        """);

    /// <summary>Writes one article whose row already says "writing". Queued by the owner or called by the hourly round.</summary>
    [AutomaticRetry(Attempts = 0)]
    public async Task Write(string projectId, string articleId, CancellationToken stop)
    {
        var project = await db.Projects.AsNoTracking().FirstOrDefaultAsync(p => p.Id == projectId && p.ArchivedAt == null, stop);
        if (project is null) return;
        CostScope.Current = AutopilotState.Scope(project);
        try
        {
            var row = await One(projectId, articleId);
            if (row.State != "writing") return;
            var profile = (await state.Read(projectId)).Profile;
            var draft = await ArticleWriter.Write(model, row.Topic, profile, await Pages(project.Domain), project.Domain, stop)
                ?? throw new AppError("UPSTREAM_UNAVAILABLE", "The AI helper gave an unusable answer. Try again.");
            var checks = Json.Write(draft.Failed.Select(f => f.Text));
            var blocked = draft.Failed.Any(f => f.Blocking);
            await db.Database.ExecuteSqlAsync($"""
                update articles set state = 'ready', title = {draft.Title}, description = {draft.Description}, body = {draft.Body}, checks = {checks}::jsonb, blocked = {blocked},
                  message = null, written_at = now(), updated_at = now() where id = {articleId} and state = 'writing'
                """);
            await state.Log(projectId, Half.Seo, "article", $"Wrote an article: {draft.Title}", Link(projectId), articleId);

            var auto = await state.Read(projectId);
            if (draft.Failed.Count == 0 && !auto.AskArticles && await site.Kind(projectId) is not null && await state.Runs(projectId, Half.Seo))
                await Send(projectId, project.Domain, await One(projectId, articleId), publish: true, ask: auto.AskArticles, stop);
            else
                await state.Need(projectId, Half.Seo, "article-ready", draft.Failed.Count == 0 ? $"An article is ready to read: {draft.Title}" : $"An article needs your look before it can go out: {draft.Title}", Link(projectId), articleId);
        }
        catch (Exception e) when (e is not OperationCanceledException)
        {
            var why = e is AppError app ? app.Message : "Writing did not work. Try again.";
            log.LogWarning(e, "Article {Article} was not written", articleId);
            await db.Database.ExecuteSqlAsync($"update articles set state = 'idea', message = {why}, updated_at = now() where id = {articleId} and state = 'writing'");
        }
    }

    /// <summary>One website's turn: keep ideas coming, and write the next one when the week has room.</summary>
    public async Task Round(Data.Entities.Project project, CancellationToken stop)
    {
        var id = project.Id;
        var auto = await state.Read(id);
        var profile = auto.Profile;
        await Unstick(id);

        var daily = $"articles:ideas:{id}";
        if (await cache.Get<string>(daily) is null)
        {
            var added = await ideas.Find(project, profile, stop);
            await cache.Set(daily, "done", TimeSpan.FromHours(23));
            if (added > 0) await state.Log(id, Half.Seo, "article-ideas", $"Found {added} {(added == 1 ? "idea" : "ideas")} for new articles", Link(id));
        }

        if (PerWeek(profile) == 0 || !model.Configured) return;
        if (Facts(profile).Length < 2)
        {
            await state.Need(id, Half.Seo, "article-facts", "Tell us at least two true facts about your business (prices, area you serve, years), so articles can be written.", $"/p/{id}/autopilot/setup");
            return;
        }
        await state.Answered(id, "article-facts");

        var busy = await db.Database.SqlQuery<int>($"""
            select (count(*) filter (where written_at > now() - interval '7 days' or state = 'writing'))::int * 10 + (count(*) filter (where state = 'ready'))::int as "Value" from articles where project_id = {id}
            """).SingleAsync(stop);
        // Unread articles are not piled up.
        if (busy / 10 >= PerWeek(profile) || busy % 10 >= 2 || await Unseen(id)) return;

        var next = await db.Database.SqlQuery<string>($"select id as \"Value\" from articles where project_id = {id} and state = 'idea' and message is null order by sort limit 1").ToListAsync(stop);
        if (next.Count == 0 || !await state.Runs(id, Half.Seo)) return;
        if (await db.Database.ExecuteSqlAsync($"update articles set state = 'writing', updated_at = now() where id = {next[0]} and state = 'idea'") > 0)
            await Write(id, next[0], stop);
    }

    /// <summary>When more than 3 in 10 older articles are never shown by Google, writing more does not help.</summary>
    async Task<bool> Unseen(string projectId)
    {
        var (seen, connected) = await Seen(projectId);
        if (!connected) return false;
        var old = (await Rows(projectId)).Where(r => Where(r) == "published" && r.Message != "draft" && r.SentAt < DateTime.UtcNow.AddDays(-45)).Select(r => r.ChangeUrl ?? r.Url).OfType<string>().ToList();
        return old.Count >= 3 && old.Count(u => !seen.ContainsKey(Urls.Loose(u))) > old.Count * 0.3;
    }

    public record Numbers(double Impressions, double Clicks);

    /// <summary>Each page's last 28 days on Google.</summary>
    async Task<(Dictionary<string, Numbers> Pages, bool Connected)> Seen(string projectId)
    {
        try
        {
            if (await console.Connection(projectId) is not { } connection) return ([], false);
            var key = Cache.Key("articles:pages", new { projectId, connection.SiteUrl });
            if (await cache.Get<Dictionary<string, Numbers>>(key) is { } hit) return (hit, true);
            var (start, end) = SearchConsole.Range("last_28_days");
            var rows = await console.Query(await console.Open(projectId), new(start, end, ["page"], RowLimit: 5000));
            var pages = rows.Where(r => r.Key is not null).GroupBy(r => Urls.Loose(r.Key!)).ToDictionary(g => g.Key, g => new Numbers(g.Sum(r => r.Impressions), g.Sum(r => r.Clicks)));
            await cache.Set(key, pages, TimeSpan.FromHours(6));
            return (pages, true);
        }
        catch (AppError) { return ([], false); }
    }

    static string Result(Row r, Dictionary<string, Numbers> seen, bool connected)
    {
        if (r.Message == "draft") return "Saved as a draft on your website.";
        if (!connected) return "Connect Google Search Console to see how it does.";
        if ((r.ChangeUrl ?? r.Url) is { } url && seen.TryGetValue(Urls.Loose(url), out var n)) return $"Shown on Google {n.Impressions:0} times, {n.Clicks:0} clicks in 28 days.";
        return r.SentAt > DateTime.UtcNow.AddDays(-14) ? "Too early to tell." : "Not shown on Google yet.";
    }
}

/// <summary>The hourly round over every website whose Google half runs.</summary>
[Service]
public class ArticleRounds(AutopilotState state, IServiceScopeFactory scopes, ILogger<ArticleRounds> log)
{
    [Every("17 * * * *"), AutomaticRetry(Attempts = 0), DisableConcurrentExecution(10)]
    public async Task Run()
    {
        foreach (var project in await state.Projects(Half.Seo))
        {
            try
            {
                using var scope = scopes.CreateScope();
                CostScope.Current = AutopilotState.Scope(project);
                await scope.ServiceProvider.GetRequiredService<ArticleDesk>().Round(project, CancellationToken.None);
            }
            catch (Exception e) { log.LogWarning(e, "Articles for project {Project} did not finish", project.Id); }
        }
    }
}
