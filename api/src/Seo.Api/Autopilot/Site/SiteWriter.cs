using System.Collections.Concurrent;
using System.Text.Json;
using Microsoft.EntityFrameworkCore;
using Seo.Api.Core;
using Seo.Api.Crawl;
using Seo.Api.Data;
using Seo.Api.Features;

namespace Seo.Api.Autopilot;

// Owned by the package "website".
public record SiteInfo(string? Root = null, string? Plugin = null, string? Uuid = null, bool Unfiltered = false, string? Repo = null, string? Branch = null, string? Folder = null);
public record SiteConnection(string ProjectId, string Kind, string Url, string? Username, string? Secret, string InfoJson, bool Ok, string? Message, DateTime? CheckedAt)
{
    public SiteInfo Info => Json.Read<SiteInfo>(InfoJson) ?? new();
}
/// <summary>What making a change left behind, kept in <c>site_changes.result</c>.</summary>
public record ChangeMemo(bool Undo = false, bool Created = false, string? ModifiedAt = null, int? Pr = null, string? Path = null, string? Branch = null, string? Old = null, string? New = null);
public record ChangeRow(string Id, string ProjectId, string Recipe, string? Url, string Title, string Reason, string EditJson, string? BeforeJson, string? AfterJson, string Status, string? Message, string? ResultJson, DateTime? AppliedAt)
{
    public PageEdit Edit => Json.Read<PageEdit>(EditJson) ?? new();
    public PageSnapshot? Before => Json.Read<PageSnapshot>(BeforeJson);
    public PageSnapshot? After => Json.Read<PageSnapshot>(AfterJson);
    public ChangeMemo Memo => Json.Read<ChangeMemo>(ResultJson) ?? new();
}
/// <summary>How one step ended: the row's new status and words for the owner.</summary>
public record Made(string Status, string Message, PageSnapshot? After = null, ChangeMemo? Memo = null, string? Url = null);

[Service]
public class SiteWriter(SeoDb db, AutopilotState state, PublicWeb web, Secrets secrets, IHttpClientFactory http, IServiceProvider services, ILogger<SiteWriter> log) : ISiteWriter
{
    // One write at a time per website: two changes of one page must not read and write across each other.
    static readonly ConcurrentDictionary<string, SemaphoreSlim> Turns = new();
    const string Paused = "The autopilot is paused. Start it again to make changes.";

    public async Task<SiteConnection?> Connection(string projectId) => (await db.Database.SqlQuery<SiteConnection>($"""
        select project_id as "ProjectId", kind as "Kind", url as "Url", username as "Username", secret as "Secret", info::text as "InfoJson", ok as "Ok", message as "Message", checked_at as "CheckedAt"
        from site_connections where project_id = {projectId}
        """).ToListAsync()).FirstOrDefault();

    public async Task<ChangeRow?> Change(string projectId, string id) => (await db.Database.SqlQuery<ChangeRow>($"""
        select id as "Id", project_id as "ProjectId", recipe as "Recipe", url as "Url", title as "Title", reason as "Reason", edit::text as "EditJson", before::text as "BeforeJson", after::text as "AfterJson",
          status as "Status", message as "Message", result::text as "ResultJson", applied_at as "AppliedAt"
        from site_changes where id = {id} and project_id = {projectId}
        """).ToListAsync()).FirstOrDefault();

    public async Task<string?> Kind(string projectId) => (await Connection(projectId))?.Kind;

    async Task<Data.Entities.Project> Project(string projectId) => await db.Projects.AsNoTracking().FirstOrDefaultAsync(p => p.Id == projectId && p.ArchivedAt == null) ?? throw AppError.NotFound();

    /// <summary>The connection, or "paste" for a website that has none: the owner can always do it by hand.</summary>
    static SiteConnection? Way(SiteConnection? found, Data.Entities.Project project) =>
        found ?? (project.Domain is { Length: > 0 } domain ? new(project.Id, "paste", domain.Contains("://") ? domain : "https://" + domain + "/", null, null, "{}", true, null, null) : null);

    /// <summary>The full address, only when it is a page of this very website. Credentials and writes never leave it.</summary>
    static string? OnSite(SiteConnection conn, Data.Entities.Project project, string? url)
    {
        if (string.IsNullOrWhiteSpace(url) || !Uri.TryCreate(new Uri(conn.Url), url.Trim(), out var full) || full.Scheme is not ("http" or "https") || full.UserInfo != "") return null;
        var host = SiteText.Host(full.Host);
        var domain = SiteText.Host((project.Domain ?? "").Split("://")[^1].Split('/')[0].Split(':')[0]);
        return host == SiteText.Host(new Uri(conn.Url).Host) || domain != "" && (host == domain || host.EndsWith("." + domain)) ? full.GetLeftPart(UriPartial.Query) : null;
    }

    WordPressClient Client(SiteConnection conn) => new(web, conn.Info.Root!, conn.Username!, secrets.Open(conn.Secret) ?? throw new SiteProblem("The saved password can't be read. Connect the website again."));
    GitHubSite GitHub(SiteConnection conn) => new(http.CreateClient("github"), conn.Info.Repo!, conn.Info.Branch!, secrets.Open(conn.Secret) ?? throw new SiteProblem("The saved key can't be read. Connect GitHub again."));

    public async Task<PageSnapshot?> Read(string projectId, string url, CancellationToken stop = default)
    {
        var project = await Project(projectId);
        var conn = Way(await Connection(projectId), project);
        if (conn is null || OnSite(conn, project, url) is not { } page) return null;
        if (conn.Kind == "wordpress")
        {
            try
            {
                var client = Client(conn);
                if (await client.Find(page, stop) is { } found) return await client.Load(found.Type, found.Id, conn.Info.Plugin, conn.Info.Unfiltered, stop);
            }
            catch (SiteProblem e) { log.LogInformation("Reading {Url} through WordPress failed: {Why}", page, e.Message); }
        }
        return await Seen(page);
    }

    /// <summary>The page as a visitor sees it, as a snapshot that nothing can be written back to.</summary>
    async Task<PageSnapshot?> Seen(string url, bool fresh = false) => await LivePage.Fetch(web, url, fresh) is { } p
        ? new(url, null, null, p.Heading, p.Title, p.Description, null, null, false) : null;

    public async Task<ChangeResult> Propose(string projectId, ProposedChange change, bool ask, CancellationToken stop = default)
    {
        var project = await Project(projectId);
        var conn = Way(await Connection(projectId), project) ?? throw AppError.Invalid("Add the website first.");
        var edit = change.Edit;
        if (edit is { SeoTitle: null, SeoDescription: null, Html: null, JsonLd: null, Create: null }) throw AppError.Invalid("There is nothing to change.");
        if (edit.SeoTitle is { } t && (t.Trim().Length is 0 or > 200) || edit.SeoDescription is { } m && (m.Trim().Length is 0 or > 500)) throw AppError.Invalid("The title or description is empty or too long.");
        // A plugin reads %%name%% as a variable.
        edit = edit with { SeoTitle = edit.SeoTitle?.Replace("%%", "%").Trim(), SeoDescription = edit.SeoDescription?.Replace("%%", "%").Trim() };
        if (edit.JsonLd is { } data) edit = edit with { JsonLd = SiteText.JsonLd(data) ?? throw AppError.Invalid("That data can't be added: it must be valid and must not claim reviews or ratings.") };
        if (edit.Create is { } create && (create.Title.Trim() == "" || create.Html.Trim() == "" || SiteText.Unsafe(null, create.Html) is not null)) throw AppError.Invalid("A new article needs a title and plain text without code.");
        var url = edit.Create is null ? OnSite(conn, project, change.Url) ?? throw AppError.Invalid("That page is not part of this website.") : null;

        if (url is not null && (await db.Database.SqlQuery<string>($"""
            select id as "Value" from site_changes where project_id = {projectId} and url = {url} and recipe = {change.Recipe} and status in ('waiting', 'byhand') limit 1
            """).ToListAsync()).FirstOrDefault() is { } open) return Result((await Change(projectId, open))!);

        var before = url is null ? null : await Read(projectId, url, stop);
        var problem = url is not null && before is null ? "The page could not be read, so nothing was changed."
            : edit.Html is { } html && url is not null ? (!before!.BodyEditable ? "This page's text can't be changed from here (page builder or no way in)." : SiteText.Unsafe(before.Html, html)) : null;
        var id = Guid.NewGuid().ToString("N");
        var status = problem is not null ? "failed" : "waiting";
        await db.Database.ExecuteSqlAsync($"""
            insert into site_changes (id, project_id, recipe, url, title, reason, edit, before, status, message, article_id, baseline)
            values ({id}, {projectId}, {change.Recipe}, {url}, {change.Title}, {change.Reason}, {Json.Write(edit)}::jsonb, {(before is null ? null : Json.Write(before))}::jsonb, {status},
              {problem ?? "Waits for you to approve it."}, {change.ArticleId}, {(change.Baseline is null ? null : Json.Write(change.Baseline))}::jsonb)
            """);
        if (problem is null && !ask && await state.Runs(projectId, Half.Seo)) return await Apply(projectId, id, stop);
        return Result((await Change(projectId, id))!);
    }

    static ChangeResult Result(ChangeRow row, string? message = null) => new(row.Id, row.Status, message ?? row.Message ?? "", row.Url);

    public async Task<ChangeResult> Apply(string projectId, string changeId, CancellationToken stop = default)
    {
        var row = await Change(projectId, changeId) ?? throw AppError.NotFound();
        if (row.Status == "byhand") return await Alone(projectId, changeId, Check);
        if (row.Status is not ("waiting" or "approved" or "failed" or "applying")) return Result(row);
        return await Alone(projectId, changeId, async (row, conn) =>
        {
            // Asked here, after waiting for our turn: the owner may have pressed pause meanwhile.
            if ((await state.Read(projectId)).PausedAt is not null) return Result(row, Paused);
            if (await db.Database.ExecuteSqlAsync($"""
                update site_changes set status = 'applying', claimed_at = now() where id = {changeId} and project_id = {projectId}
                  and (status in ('waiting', 'approved', 'failed') or status = 'applying' and claimed_at < now() - interval '5 minutes')
                """) == 0) return Result(row);
            var made = await Try(projectId, () => conn.Kind switch
            {
                "wordpress" => ApplyWordPress(conn, row, stop),
                "github" => ApplyGitHub(conn, row, stop),
                _ => ByHand(row, null, undo: false),
            }, new("failed", "Something went wrong, so nothing more was done. Try again."));
            return await Finish(row, made);
        });
    }

    public async Task<ChangeResult> Undo(string projectId, string changeId, CancellationToken stop = default)
    {
        _ = await Change(projectId, changeId) ?? throw AppError.NotFound();
        return await Alone(projectId, changeId, async (row, conn) =>
        {
            if (row.Status is "waiting" or "approved" or "failed") return Result(row, "Nothing has been changed yet.");
            if (row.Status is not ("applied" or "byhand")) return Result(row, row.Status == "undone" ? "This was already undone." : "This can't be undone right now.");
            var made = await Try(projectId, () => row.Status == "byhand" ? CancelByHand(conn, row, stop)
                : row.Memo.Pr is not null ? UndoGitHub(conn, row, stop)
                : row.After?.ObjectId is not null && conn.Kind == "wordpress" ? UndoWordPress(conn, row, stop)
                : UndoByHand(row), new(row.Status, "It could not be undone just now. Try again."));
            return await Finish(row, made);
        });
    }

    /// <summary>Runs one step while no other step runs for this website, on the row as it is then.</summary>
    async Task<ChangeResult> Alone(string projectId, string changeId, Func<ChangeRow, SiteConnection, Task<ChangeResult>> step)
    {
        var turn = Turns.GetOrAdd(projectId, _ => new(1, 1));
        await turn.WaitAsync();
        try
        {
            var project = await Project(projectId);
            var row = await Change(projectId, changeId) ?? throw AppError.NotFound();
            var conn = Way(await Connection(projectId), project);
            return conn is null ? Result(row, "Connect the website first.") : await step(row, conn);
        }
        finally { turn.Release(); }
    }

    async Task<Made> Try(string projectId, Func<Task<Made>> step, Made otherwise)
    {
        try { return await step(); }
        catch (SiteProblem e) { return otherwise with { Message = e.Message }; }
        catch (Exception e)
        {
            log.LogWarning(e, "A website change failed for {Project}", projectId);
            return otherwise;
        }
    }

    async Task<ChangeResult> Finish(ChangeRow row, Made made)
    {
        var url = made.Url ?? row.Url;
        var after = made.After is null ? null : Json.Write(made.After);
        var memo = made.Memo is null ? null : Json.Write(made.Memo);
        await db.Database.ExecuteSqlAsync($"""
            update site_changes set status = {made.Status}, message = {made.Message}, url = {url}, after = coalesce({after}::jsonb, after), result = coalesce({memo}::jsonb, result), claimed_at = null,
              applied_at = case when {made.Status} = 'applied' then coalesce(applied_at, now()) else applied_at end,
              undone_at = case when {made.Status} = 'undone' then now() else undone_at end
            where id = {row.Id} and project_id = {row.ProjectId}
            """);
        if (made.Status == "byhand")
            await state.Need(row.ProjectId, Half.Seo, "site-paste", "Some changes to your website wait for you to paste them.", $"/p/{row.ProjectId}/growth");
        else if ((await db.Database.SqlQuery<int>($"select count(*)::int as \"Value\" from site_changes where project_id = {row.ProjectId} and status = 'byhand'").ToListAsync())[0] == 0)
            await state.Answered(row.ProjectId, "site-paste");
        if (made.Status == "applied" && row.Status != "applied" && url is not null && (made.After?.Extra is null || made.After.Extra.Value.Deserialize<PageExtra>(Json.Options)?.Status is null or "publish"))
            await TellSearchEngines(row.ProjectId, url);
        return new(row.Id, made.Status, made.Message, url);
    }

    /// <summary>IndexNow, when the owner has set its key up. Never a reason for a change to fail.</summary>
    async Task TellSearchEngines(string projectId, string url)
    {
        try
        {
            var project = await Project(projectId);
            if (project.IndexnowKey is null) return;
            await services.GetRequiredService<IndexNow>().Submit(AutopilotState.Scope(project), new([url]));
        }
        catch (Exception e) { log.LogInformation(e, "IndexNow was not told about {Url}", url); }
    }

    // ---- WordPress ----

    /// <summary>The fields a change writes, as they stand in a snapshot. With an SEO plugin that can be read, its own fields count, not what is shown.</summary>
    static Dictionary<string, string> Fields(PageSnapshot page, PageEdit edit)
    {
        var extra = page.Extra?.Deserialize<PageExtra>(Json.Options);
        var raw = extra?.Plugin is WordPressClient.Yoast or WordPressClient.Aioseo;
        var fields = new Dictionary<string, string>();
        if (edit.SeoTitle is not null) fields["title"] = SiteText.Clean(raw ? extra!.RawTitle : page.SeoTitle);
        if (edit.SeoDescription is not null) fields["description"] = SiteText.Clean(raw ? extra!.RawDescription : page.SeoDescription);
        if (edit.Html is not null || edit.JsonLd is not null) fields["html"] = (page.Html ?? "").Replace("\r\n", "\n").Trim();
        return fields;
    }

    static bool All(Dictionary<string, string> a, Dictionary<string, string> b) => a.All(f => b.GetValueOrDefault(f.Key) == f.Value);

    async Task<PageSnapshot?> Reload(WordPressClient client, SiteConnection conn, string type, string id, CancellationToken stop)
    {
        try { return await client.Load(type, id, conn.Info.Plugin, conn.Info.Unfiltered, stop); }
        catch (SiteProblem) { return null; }
    }

    async Task<WordPressClient.Answer> WriteFields(WordPressClient client, string? plugin, string type, string id, string? title, string? description, string? html)
    {
        var body = new Dictionary<string, object>();
        if (html is not null) body["content"] = html;
        var meta = new Dictionary<string, object>();
        if (title is not null) meta[plugin == WordPressClient.Yoast ? "_yoast_wpseo_title" : plugin == WordPressClient.RankMath ? "rank_math_title" : "title"] = title;
        if (description is not null) meta[plugin == WordPressClient.Yoast ? "_yoast_wpseo_metadesc" : plugin == WordPressClient.RankMath ? "rank_math_description" : "description"] = description;
        if (meta.Count > 0 && plugin == WordPressClient.Yoast) body["meta"] = meta;
        if (meta.Count > 0 && plugin == WordPressClient.Aioseo) body["aioseo_meta_data"] = meta;
        if (meta.Count > 0 && plugin == WordPressClient.RankMath)
        {
            var told = await client.Send(HttpMethod.Post, "rankmath/v1/updateMeta", new { objectType = "post", objectID = int.Parse(id), meta });
            if (!told.Ok || body.Count == 0) return told;
        }
        return await client.Send(HttpMethod.Post, WordPressClient.Route(type, id), body);
    }

    async Task<Made> ApplyWordPress(SiteConnection conn, ChangeRow row, CancellationToken stop)
    {
        var client = Client(conn);
        var edit = row.Edit;
        if (edit.Create is { } create) return await CreatePost(conn, client, row, create, stop);

        var proposal = row.Before ?? throw new SiteProblem("There is no copy of the page from before, so it was not changed.");
        var (type, id) = proposal.ObjectId is { } known ? (proposal.ObjectType!, known) : await client.Find(row.Url!, stop) ?? ("", "");
        if (id == "") return await ByHand(row, "WordPress has no page or post behind this address.", undo: false);
        var now = await client.Load(type, id, conn.Info.Plugin, conn.Info.Unfiltered, stop);
        var extra = now.Extra!.Value.Deserialize<PageExtra>(Json.Options)!;
        var seo = edit.SeoTitle is not null || edit.SeoDescription is not null;
        var seoWritable = conn.Info.Plugin == WordPressClient.RankMath || conn.Info.Plugin is not null && extra.RawTitle is not null;
        if (seo && !seoWritable)
            return await ByHand(row, conn.Info.Plugin is null ? "Your WordPress has no SEO plugin, so it has no place for this. Install the free Yoast SEO plugin, or paste it by hand." : "Your SEO plugin is too old to be written to. Update it, or paste it by hand.", undo: false, now);
        var html = edit.Html;
        if (edit.JsonLd is { } data)
        {
            if (!now.BodyEditable || !extra.Unfiltered) return await ByHand(row, null, undo: false, now);
            html = (html ?? now.Html) + "\n<!-- wp:html -->\n<script type=\"application/ld+json\">" + data + "</script>\n<!-- /wp:html -->";
        }
        if (edit.Html is not null)
        {
            if (!now.BodyEditable) throw new SiteProblem("This page is made with a page builder, so its text is not changed from here.");
            if (SiteText.Unsafe(now.Html, edit.Html) is { } why) throw new SiteProblem(why);
        }

        var want = new Dictionary<string, string>();
        if (edit.SeoTitle is not null) want["title"] = SiteText.Clean(edit.SeoTitle);
        if (edit.SeoDescription is not null) want["description"] = SiteText.Clean(edit.SeoDescription);
        if (html is not null) want["html"] = html.Replace("\r\n", "\n").Trim();
        var current = Fields(now, edit);
        // A try that broke off after writing: the page already says it, and the copy from before that try is still the right one.
        if (All(want, current) || edit.JsonLd is { } added && (now.Html ?? "").Contains(added))
            // Only after a try of our own is this our writing; otherwise somebody else did it, and it is not ours to undo.
            return row.Status is "applying" or "failed" ? new("applied", "The change is on your website.", now) : new("rejected", "The page already says this, so nothing was changed.");
        // A copy taken from the outside (no object) can only be compared by what visitors see.
        var stale = proposal.Extra is null
            ? edit.SeoTitle is not null && !SiteText.Same(proposal.SeoTitle, now.SeoTitle) || edit.SeoDescription is not null && !SiteText.Same(proposal.SeoDescription, now.SeoDescription)
            : Fields(proposal, edit).Any(f => current[f.Key] != f.Value);
        if (stale) return new("rejected", "Somebody changed this page after the change was suggested, so it was left as it is.");

        // The copy from before goes into the row first; only then the website is touched.
        await db.Database.ExecuteSqlAsync($"update site_changes set before = {Json.Write(now)}::jsonb where id = {row.Id}");
        var wrote = await WriteFields(client, conn.Info.Plugin, type, id, edit.SeoTitle, edit.SeoDescription, html);
        var after = await Reload(client, conn, type, id, stop);
        if (after is null)
            return wrote.Ok ? new("applied", "The change was sent, but the page could not be read back to check it.", now with { Html = html ?? now.Html, SeoTitle = edit.SeoTitle ?? now.SeoTitle, SeoDescription = edit.SeoDescription ?? now.SeoDescription })
                : new("failed", WordPressClient.Explain(wrote));
        var got = Fields(after, edit);
        // Rank Math is judged by what visitors see, and a page cache can show the old text for a while.
        if (conn.Info.Plugin == WordPressClient.RankMath && wrote.Ok && html is null && !All(want, got))
            return new("applied", "The change was saved. Your website may show the old text for a while.", after with { SeoTitle = edit.SeoTitle ?? after.SeoTitle, SeoDescription = edit.SeoDescription ?? after.SeoDescription });
        if (All(want, got)) return new("applied", "The change is on your website.", after);
        if (All(current, got)) return new("failed", wrote.Ok ? "WordPress accepted the change but did not keep it, so nothing changed." : WordPressClient.Explain(wrote));
        return new("applied", "Only part of the change was kept by WordPress. Check the page; you can undo it.", after);
    }

    async Task<Made> CreatePost(SiteConnection conn, WordPressClient client, ChangeRow row, NewPost create, CancellationToken stop)
    {
        // An earlier try may have made the post and lost the answer: look before writing, so there is never a second one.
        async Task<string?> Existing()
        {
            var found = await client.Send(HttpMethod.Get, $"wp/v2/posts?context=edit&status=publish,draft,future,pending&search={Uri.EscapeDataString(create.Title)}", stop: stop);
            if (!found.Ok || found.Body is not System.Text.Json.Nodes.JsonArray list) throw new SiteProblem(WordPressClient.Explain(found));
            var same = list.FirstOrDefault(p => SiteText.Same(p?["title"]?["raw"]?.ToString(), create.Title));
            if (same is null) return null;
            return SiteText.SameHtml(same["content"]?["raw"]?.ToString(), create.Html) ? same["id"]!.ToString() : throw new SiteProblem("A post with this title is already on your website, so no new one was made.");
        }
        var id = await Existing();
        if (id is null)
        {
            var body = new Dictionary<string, object> { ["title"] = create.Title, ["content"] = create.Html, ["status"] = create.Publish ? "publish" : "draft" };
            if (create.Slug is { Length: > 0 }) body["slug"] = create.Slug;
            if (create.SeoDescription is { Length: > 0 } description) body["excerpt"] = description;
            var posted = await client.Send(HttpMethod.Post, "wp/v2/posts", body, stop);
            id = posted.Ok ? posted.Body!["id"]!.ToString() : await Existing() ?? throw new SiteProblem(WordPressClient.Explain(posted));
        }
        if (conn.Info.Plugin is not null && (create.SeoTitle ?? create.SeoDescription) is not null)
            await WriteFields(client, conn.Info.Plugin, "posts", id, create.SeoTitle, create.SeoDescription, null);
        var after = await Reload(client, conn, "posts", id, stop) ?? throw new SiteProblem("The post was sent, but it could not be read back. Try again; no second one will be made.");
        var live = after.Extra!.Value.Deserialize<PageExtra>(Json.Options)!.Status == "publish";
        return new("applied", live ? "The article is published." : "The article is saved as a draft in WordPress.", after, new(Created: true), after.Url);
    }

    async Task<Made> UndoWordPress(SiteConnection conn, ChangeRow row, CancellationToken stop)
    {
        var client = Client(conn);
        var (after, edit) = (row.After!, row.Edit);
        var (type, id) = (after.ObjectType!, after.ObjectId!);
        var now = await client.Load(type, id, conn.Info.Plugin, conn.Info.Unfiltered, stop);
        const string Touched = "Somebody changed this page after we did, so it was left as it is.";
        // Later changes of our own to the same page also move its date.
        var ours = await db.Database.SqlQuery<string>($"""
            select d as "Value" from site_changes c, lateral (values (c.after->>'modifiedAt'), (c.result->>'modifiedAt')) v(d)
            where c.project_id = {row.ProjectId} and c.url = {row.Url} and c.applied_at >= (select applied_at from site_changes where id = {row.Id}) and d is not null
            """).ToListAsync();
        var untouched = now.ModifiedAt is null || ours.Contains(now.ModifiedAt);

        if (row.Memo.Created)
        {
            var status = now.Extra!.Value.Deserialize<PageExtra>(Json.Options)!.Status;
            if (!untouched || !SiteText.SameHtml(now.Html, after.Html) || !SiteText.Same(now.Title, after.Title)) return new("applied", Touched);
            var hidden = await client.Send(HttpMethod.Post, WordPressClient.Route(type, id), new { status = "draft" }, stop);
            var then = await Reload(client, conn, type, id, stop);
            return then?.Extra?.Deserialize<PageExtra>(Json.Options)?.Status == "draft"
                ? new("undone", status == "draft" ? "It was never public; it stays in WordPress as a draft." : "The article is offline again. It stays in WordPress as a draft; nothing is deleted.", Memo: row.Memo with { ModifiedAt = then.ModifiedAt })
                : new("applied", WordPressClient.Explain(hidden));
        }

        var before = row.Before!;
        var (current, ourText, old) = (Fields(now, edit), Fields(after, edit), Fields(before, edit));
        if (All(old, current)) return new("undone", "The page already has its old text.");
        if (!untouched || !All(ourText, current)) return new("applied", Touched);
        var raw = before.Extra!.Value.Deserialize<PageExtra>(Json.Options)!;
        var readable = conn.Info.Plugin != WordPressClient.RankMath;
        var wrote = await WriteFields(client, conn.Info.Plugin, type, id,
            edit.SeoTitle is null ? null : (readable ? raw.RawTitle : before.SeoTitle) ?? "", edit.SeoDescription is null ? null : (readable ? raw.RawDescription : before.SeoDescription) ?? "",
            edit.Html is null && edit.JsonLd is null ? null : before.Html);
        var back = await Reload(client, conn, type, id, stop);
        var done = back is not null && (All(old, Fields(back, edit)) || conn.Info.Plugin == WordPressClient.RankMath && wrote.Ok && edit.Html is null);
        return done ? new("undone", "The old text is back on your website.", Memo: row.Memo with { ModifiedAt = back!.ModifiedAt })
            : new("applied", wrote.Ok ? "WordPress did not take the old text back. Try again." : WordPressClient.Explain(wrote));
    }

    // ---- By hand ----

    async Task<Made> ByHand(ChangeRow row, string? why, bool undo, PageSnapshot? before = null)
    {
        // The copy from before, as visitors see it, also for the owner who pastes.
        if (!undo && row.Url is not null)
        {
            var now = before ?? await Seen(row.Url, fresh: true) ?? row.Before;
            if (now is not null) await db.Database.ExecuteSqlAsync($"update site_changes set before = {Json.Write(now)}::jsonb where id = {row.Id}");
            before = now;
        }
        var page = row.Url is null ? null : await LivePage.Fetch(web, row.Url);
        var text = Paste.Text(row.Edit, undo ? row.Before : null, row.Url, page?.Platform ?? "", undo);
        return new("byhand", why is null ? text : why + "\n\n" + text, Memo: row.Memo with { Undo = undo });
    }

    /// <summary>Whether a hand-made change is live. Reading only.</summary>
    async Task<ChangeResult> Check(ChangeRow row, SiteConnection conn)
    {
        if (row.Memo.Pr is not null)
        {
            var asked = await Try(row.ProjectId, () => CheckGitHub(conn, row), new("byhand", "GitHub could not be asked just now."));
            return asked.Status == "byhand" ? Result(row, asked.Message) : await Finish(row, asked);
        }
        if (row.Url is null)
            return await Finish(row, new(row.Memo.Undo ? "undone" : "applied", "Marked as done. A new page without its address can't be checked from here."));
        if (await LivePage.Fetch(web, row.Url, fresh: true) is not { } page) return Result(row, "The page could not be read just now. Try again in a few minutes.\n\n" + row.Message);
        var undo = row.Memo.Undo;
        if (!Shows(page, row, old: undo)) return Result(row, "We don't see it on the page yet. A saved copy of the page can take a while to change.\n\n" + row.Message);
        return await Finish(row, new(undo ? "undone" : "applied", undo ? "The old text is back on your website." : "Checked: the change is on your website.",
            undo ? null : new(row.Url, null, null, page.Heading, page.Title, page.Description, null, null, false)));
    }

    static bool Shows(LivePage page, ChangeRow row, bool old)
    {
        var (edit, before) = (row.Edit, row.Before);
        if (edit.SeoTitle is not null && !SiteText.Same(page.Title, old ? before?.SeoTitle : edit.SeoTitle)) return false;
        if (edit.SeoDescription is not null && !SiteText.Same(page.Description, old ? before?.SeoDescription : edit.SeoDescription)) return false;
        if (edit.JsonLd is { } data && SiteText.HasJsonLd(page, data) == old) return false;
        return true;
    }

    async Task<Made> UndoByHand(ChangeRow row)
    {
        if (row.Url is null) return await ByHand(row, null, undo: true);
        if (await LivePage.Fetch(web, row.Url, fresh: true) is not { } page) return new("applied", "The page could not be read just now. Try again.");
        if (Shows(page, row, old: true) && (row.Edit.SeoTitle ?? row.Edit.SeoDescription ?? row.Edit.JsonLd) is not null) return new("undone", "The page already has its old text.");
        if (!Shows(page, row, old: false)) return new("applied", "Somebody changed this page after we did, so it was left as it is.");
        return await ByHand(row, null, undo: true);
    }

    /// <summary>Undo of a change that still waits to be pasted or accepted.</summary>
    async Task<Made> CancelByHand(SiteConnection conn, ChangeRow row, CancellationToken stop)
    {
        if (row.Memo.Pr is { } number)
        {
            if (row.Memo.Undo) return new("byhand", "The undo already waits for you on GitHub.");
            var github = GitHub(conn);
            if ((await github.Pull(number)).Merged) return await UndoGitHub(conn, row, stop);
            await github.Close(number);
            return new("undone", "The suggestion on GitHub was closed. Your website was not changed.");
        }
        if (row.Memo.Undo) return new("byhand", row.Message ?? "");
        if (row.Url is not null && (row.Edit.SeoTitle ?? row.Edit.SeoDescription ?? row.Edit.JsonLd) is not null
            && await LivePage.Fetch(web, row.Url, fresh: true) is { } page && Shows(page, row, old: false) && !Shows(page, row, old: true))
            return await ByHand(row, null, undo: true);
        return new("undone", "Nothing had been changed.");
    }

    // ---- GitHub ----

    async Task<Made> ApplyGitHub(SiteConnection conn, ChangeRow row, CancellationToken stop)
    {
        var edit = row.Edit;
        if (edit.Html is not null || edit.JsonLd is not null) return await ByHand(row, null, undo: false);
        var github = GitHub(conn);
        string path, text;
        string? old = null;
        if (edit.Create is { } create)
        {
            var folder = (conn.Info.Folder ?? "").Trim('/');
            if (folder == "") return await ByHand(row, "No folder for new articles was chosen on GitHub.", undo: false);
            path = $"{folder}/{GitHubSite.Name(create.Slug, create.Title)}.md";
            if (await github.File(path) is not null) throw new SiteProblem($"There is already a file {path}, so no new one was made.");
            text = GitHubSite.Article(create);
        }
        else
        {
            if (await github.Find(new Uri(row.Url!).AbsolutePath) is not { } found) return await ByHand(row, "We could not tell which file makes this page.", undo: false);
            path = found;
            var file = await github.File(path) ?? throw new SiteProblem("The file of this page could not be read from GitHub.");
            old = file.Text;
            if (GitHubSite.Change(path, file.Text, edit.SeoTitle, edit.SeoDescription) is not { } changed) return await ByHand(row, "The file of this page has no place for the title we could find.", undo: false);
            text = changed;
            if (row.Url is not null && await Seen(row.Url) is { } seen) await db.Database.ExecuteSqlAsync($"update site_changes set before = {Json.Write(seen)}::jsonb where id = {row.Id}");
        }
        // The file as it was goes into the row before GitHub is touched.
        var memo = new ChangeMemo(Path: path, Old: old, New: text, Branch: "seo-center/" + row.Id, Created: edit.Create is not null);
        await db.Database.ExecuteSqlAsync($"update site_changes set result = {Json.Write(memo)}::jsonb where id = {row.Id}");
        var pull = await github.Propose(memo.Branch!, path, text, row.Title, row.Reason);
        return new("byhand", $"We prepared the change. Open it on GitHub and press \"Merge\": {pull.Url}", Memo: memo with { Pr = pull.Number });
    }

    async Task<Made> CheckGitHub(SiteConnection conn, ChangeRow row)
    {
        var memo = row.Memo;
        var pull = await GitHub(conn).Pull(memo.Pr!.Value);
        if (!pull.Merged) return pull.Open ? new("byhand", row.Message ?? "") : memo.Undo ? new("applied", "The undo was closed on GitHub, so the change stays.", Memo: memo with { Undo = false, Pr = memo.Pr }) : new("rejected", "It was closed on GitHub, so nothing changed.");
        if (memo.Undo) return new("undone", "The old text is back on GitHub. Your website follows when it is built again.");
        if (row.Url is not null && !memo.Created && (await LivePage.Fetch(web, row.Url, fresh: true) is not { } page || !Shows(page, row, old: false)))
            return new("byhand", "Accepted on GitHub. We wait for your website to be built again.");
        return new("applied", "The change was accepted on GitHub.", row.Url is null ? null : await Seen(row.Url, fresh: true));
    }

    async Task<Made> UndoGitHub(SiteConnection conn, ChangeRow row, CancellationToken stop)
    {
        var (github, memo) = (GitHub(conn), row.Memo);
        var file = await github.File(memo.Path!);
        if (file is null || !SiteText.SameHtml(file.Value.Text, memo.New)) return new("applied", "Somebody changed this file after we did, so it was left as it is.");
        // A new article is hidden, not deleted.
        var back = memo.Created ? GitHubSite.Draft(memo.New!) : memo.Old!;
        var branch = $"seo-center/undo-{row.Id}";
        var pull = await github.Propose(branch, memo.Path!, back, "Undo: " + row.Title, "Puts back what was there.");
        return new("byhand", $"To undo, open this on GitHub and press \"Merge\": {pull.Url}", Memo: memo with { Undo = true, Pr = pull.Number, Branch = branch });
    }
}

/// <summary>Where WordPress sends the owner back after "Approve": GET /connect/wordpress.</summary>
public static class WebsiteReturn
{
    public static void Map(WebApplication app) => app.MapGet("/connect/wordpress", (HttpContext context, SiteConnect connect) => connect.Return(context));
}
