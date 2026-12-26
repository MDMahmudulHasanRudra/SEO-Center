using System.ComponentModel.DataAnnotations;
using System.Text.Json.Nodes;
using Microsoft.EntityFrameworkCore;
using Seo.Api.Auth;
using Seo.Api.Core;
using Seo.Api.Data;
using Seo.Api.Providers;

namespace Seo.Api.Autopilot.Growth;

/// <summary>The list of changes to the website, and what the owner does with them.</summary>
public class Changes(SeoDb db, AutopilotState state, ISiteWriter writer, ILivePages live)
{
    public record Stored(string Id, string Recipe, string? Url, string Title, string Reason, string EditJson, string? BeforeJson, string Status, string? Message, string? BaselineJson, string? Verdict, string? ResultJson,
        DateTime CreatedAt, DateTime? AppliedAt, DateTime? UndoneAt);
    public record IdInput([Required, MaxLength(100)] string Id);
    public record Done(bool Ok, string Message);

    IQueryable<Stored> Rows(string projectId, string? id) => db.Database.SqlQuery<Stored>($"""
        select id as "Id", recipe as "Recipe", url as "Url", title as "Title", reason as "Reason", edit::text as "EditJson", before::text as "BeforeJson", status as "Status", message as "Message",
          baseline::text as "BaselineJson", verdict as "Verdict", result::text as "ResultJson", created_at as "CreatedAt", applied_at as "AppliedAt", undone_at as "UndoneAt"
        from site_changes where project_id = {projectId} and ({id}::text is null or id = {id})
        order by status in ('waiting', 'byhand') desc, created_at desc limit 100
        """);

    async Task<Stored> Find(Ctx ctx, string id) => (await Rows(ctx.ProjectId, id).ToListAsync()).FirstOrDefault() ?? throw AppError.NotFound();

    static JsonNode? Parse(string? json) => json is null ? null : JsonNode.Parse(json);
    /// <summary>A field of the edit: a PageEdit, a new post inside one, or a new post on its own.</summary>
    static string? Field(JsonNode? edit, string name) => (edit?["create"] ?? edit)?[name].Text();

    static object View(Stored c, bool whole)
    {
        var (edit, before, baseline) = (Parse(c.EditJson), Parse(c.BeforeJson), Parse(c.BaselineJson));
        var html = Field(edit, "html");
        return new
        {
            c.Id, c.Recipe, c.Url, c.Title, c.Reason, c.Status, c.Message, c.CreatedAt, c.AppliedAt, c.UndoneAt, c.Verdict,
            Result = Parse(c.ResultJson)?["text"].Text(),
            OldTitle = baseline?["oldTitle"].Text() ?? before?["seoTitle"].Text() ?? before?["title"].Text(),
            OldDescription = baseline?["oldDescription"].Text() ?? before?["seoDescription"].Text(),
            NewTitle = Field(edit, "seoTitle") ?? (edit?["create"] is null ? null : Field(edit, "title")),
            NewDescription = Field(edit, "seoDescription"),
            LinkText = baseline?["linkText"].Text(),
            LinkTo = baseline?["target"].Text(),
            // What somebody without a connection pastes.
            Html = whole ? html : null,
            JsonLd = whole || c.Status == "byhand" ? Field(edit, "jsonLd") : null,
            OldHtml = whole ? before?["html"].Text() : null,
        };
    }

    [Rpc("changes/list")]
    public async Task<object> List(Ctx ctx)
    {
        var rows = await Rows(ctx.ProjectId, null).ToListAsync();
        var row = await state.Read(ctx.ProjectId);
        return new { Site = await writer.Kind(ctx.ProjectId), On = row.SeoOn, Paused = row.PausedAt != null, Ask = row.AskSeo, Changes = rows.Select(c => View(c, c.Status == "byhand")) };
    }

    [Rpc("changes/get")]
    public async Task<object> Get(Ctx ctx, IdInput input) => View(await Find(ctx, input.Id), true);

    const string IsPaused = "The autopilot is paused. Start it again to change the website.";

    [Rpc("changes/approve")]
    public async Task<Done> Approve(Ctx ctx, IdInput input, CancellationToken stop)
    {
        ctx.Require(Permissions.ManageIntegrations);
        var change = await Find(ctx, input.Id);
        if (change.Status != "waiting") return new(false, "This change is no longer waiting.");
        if ((await state.Read(ctx.ProjectId)).PausedAt != null) return new(false, IsPaused);
        var result = await writer.Apply(ctx.ProjectId, change.Id, stop);
        await Settle(ctx.ProjectId);
        return new(result.Status is "applied" or "byhand", result.Message);
    }

    [Rpc("changes/approveAll")]
    public async Task<Done> ApproveAll(Ctx ctx, CancellationToken stop)
    {
        ctx.Require(Permissions.ManageIntegrations);
        // New articles are read one by one, on their own page.
        var waiting = (await Rows(ctx.ProjectId, null).ToListAsync()).Where(c => c.Status == "waiting" && c.Recipe != "article").ToList();
        var (done, failed) = (0, 0);
        foreach (var change in waiting)
        {
            // Read again each time: the pause button wins, also in the middle of a long list.
            if ((await state.Read(ctx.ProjectId)).PausedAt != null) return new(false, IsPaused);
            try { if ((await writer.Apply(ctx.ProjectId, change.Id, stop)).Status is "applied" or "byhand") done++; else failed++; }
            catch (AppError) { failed++; }
        }
        await Settle(ctx.ProjectId);
        return new(failed == 0, failed == 0 ? $"{done} approved." : $"{done} approved, {failed} could not be made. Each one says why.");
    }

    [Rpc("changes/reject")]
    public async Task<Done> Reject(Ctx ctx, IdInput input)
    {
        ctx.Require(Permissions.ManageIntegrations);
        var change = await Find(ctx, input.Id);
        var changed = await db.Database.ExecuteSqlAsync($"update site_changes set status = 'rejected' where id = {change.Id} and project_id = {ctx.ProjectId} and status in ('waiting', 'byhand')");
        await Settle(ctx.ProjectId);
        return changed == 1 ? new(true, "Rejected. Your website stays as it is.") : new(false, "This change is no longer waiting.");
    }

    [Rpc("changes/undo")]
    public async Task<Done> Undo(Ctx ctx, IdInput input, CancellationToken stop)
    {
        ctx.Require(Permissions.ManageIntegrations);
        var change = await Find(ctx, input.Id);
        if (change.Status != "applied") return new(false, "There is nothing to put back.");
        var result = await writer.Undo(ctx.ProjectId, change.Id, stop);
        return new(result.Status is "undone" or "byhand", result.Message);
    }

    /// <summary>"I pasted it, check": looks at the live page for what was to be pasted.</summary>
    [Rpc("changes/done")]
    public async Task<Done> Pasted(Ctx ctx, IdInput input, CancellationToken stop)
    {
        ctx.Require(Permissions.ManageIntegrations);
        var change = await Find(ctx, input.Id);
        if (change.Status != "byhand") return new(false, "This change is not waiting to be pasted.");
        if (change.Url is null || await live.Get(change.Url, stop) is not { } page) return new(false, "We couldn't open the page. Try again in a few minutes.");
        if (!Shows(page, Parse(change.EditJson), Parse(change.BaselineJson)))
            return new(false, "We don't see it on the page yet. Save it on your website, empty the cache if you have one, then check again.");
        await db.Database.ExecuteSqlAsync($"update site_changes set status = 'applied', applied_at = now(), message = 'Checked: it is on your website.' where id = {change.Id} and project_id = {ctx.ProjectId} and status = 'byhand'");
        await Settle(ctx.ProjectId);
        return new(true, "Found it. This change is now on your website.");
    }

    /// <summary>Whether every part of the edit that can be seen from outside is on the page.</summary>
    public static bool Shows(LivePage page, JsonNode? edit, JsonNode? baseline)
    {
        static string Flat(string? text) => string.Join(' ', (text ?? "").Split((char[]?)null, StringSplitOptions.RemoveEmptyEntries)).ToLowerInvariant();
        bool Has(string where, string? wanted) => wanted is null || Flat(where).Contains(Flat(wanted));
        if (!Has(page.Title, Field(edit, "seoTitle")) || !Has(page.Description, Field(edit, "seoDescription"))) return false;
        if (Parse(Field(edit, "jsonLd"))?["@type"].Text() is { } type && !page.JsonLd.Contains($"\"{type}\"")) return false;
        if (baseline?["target"].Text() is { } target) return page.Links.Any(l => Recipes.Key(l) == Recipes.Key(target));
        // A new post or other page text: its title or first words must be there.
        if (Field(edit, "title") is { } heading) return Has(page.All, heading);
        return true;
    }

    async Task Settle(string projectId)
    {
        var open = (await db.Database.SqlQuery<int>($"select count(*)::int as \"Value\" from site_changes where project_id = {projectId} and status in ('waiting', 'byhand') and recipe <> 'article'").ToListAsync())[0];
        if (open == 0) await state.Answered(projectId, "changes");
    }
}
