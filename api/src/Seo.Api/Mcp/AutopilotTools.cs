using Microsoft.EntityFrameworkCore;
using Seo.Api.Autopilot;
using Seo.Api.Core;
using Seo.Api.Data;

namespace Seo.Api.Mcp;

/// <summary>The autopilot for assistants: they look, pause and start again. They never send, publish or approve.</summary>
public class AutopilotTools(SeoDb db, AutopilotState state)
{
    record Entry(DateTime At, string Text, string? Link);
    record Found(string Name, string? City, string? Category, string Stage, int? Score, DateTime CreatedAt);
    record Changed(string Title, string Status, string? Verdict, string? Url, string Reason, DateTime CreatedAt);
    record Waiting(int Messages, int Changes);

    Task<List<Entry>> Done(string projectId) => db.Database.SqlQuery<Entry>($"""
        select at as "At", text as "Text", link as "Link" from autopilot_log where project_id = {projectId} and not needs and at > now() - interval '24 hours' order by id desc limit 15
        """).ToListAsync();
    Task<List<Entry>> Open(string projectId) => db.Database.SqlQuery<Entry>($"""
        select at as "At", text as "Text", link as "Link" from autopilot_log where project_id = {projectId} and needs and answered_at is null order by id desc limit 15
        """).ToListAsync();

    static object Status(AutopilotState.Row row, List<Entry> done, int needs) => new
    {
        findingCustomers = row.CustomersOn, improvingWebsite = row.SeoOn, paused = row.PausedAt is not null, row.PauseReason,
        setUp = row.ApprovedAt is not null || row.SeoOn, waitingForYou = needs, lastDay = done.Select(e => e.Text),
    };

    [Tool("get_autopilot_status")]
    public async Task<object> Read(Call call) =>
        new Answer(Status(await state.Read(call.ProjectId), await Done(call.ProjectId), (await Open(call.ProjectId)).Count), "/autopilot");

    [Tool("pause_autopilot")]
    public async Task<object> PauseTool(Call call) => new Answer(new { message = await Pause(call.Ctx) }, "/autopilot");

    [Tool("resume_autopilot")]
    public async Task<object> ResumeTool(Call call) => new Answer(new { message = await Resume(call.Ctx) }, "/autopilot");

    [Tool("get_latest_leads")]
    public async Task<object> Leads(Call call) => new Answer(new
    {
        leads = await db.Database.SqlQuery<Found>($"""
            select name as "Name", city as "City", category as "Category", stage as "Stage", score as "Score", created_at as "CreatedAt" from leads where project_id = {call.ProjectId} order by created_at desc limit 10
            """).ToListAsync(),
    }, "/customers");

    [Tool("get_autopilot_needs")]
    public async Task<object> Needs(Call call)
    {
        var waiting = (await db.Database.SqlQuery<Waiting>($"""
            select (select count(*)::int from lead_messages where project_id = {call.ProjectId} and direction = 'out' and status = 'waiting') as "Messages",
              (select count(*)::int from site_changes where project_id = {call.ProjectId} and status in ('waiting', 'byhand')) as "Changes"
            """).ToListAsync())[0];
        return new Answer(new { todo = (await Open(call.ProjectId)).Select(e => new { e.Text, e.Link }), messagesWaiting = waiting.Messages, websiteChangesWaiting = waiting.Changes }, "/autopilot");
    }

    [Tool("get_website_changes")]
    public async Task<object> Changes(Call call) => new Answer(new
    {
        changes = await db.Database.SqlQuery<Changed>($"""
            select title as "Title", status as "Status", verdict as "Verdict", url as "Url", reason as "Reason", created_at as "CreatedAt" from site_changes where project_id = {call.ProjectId} order by created_at desc limit 10
            """).ToListAsync(),
    }, "/growth");

    public async Task<string> Pause(Ctx ctx)
    {
        var row = await state.Read(ctx.ProjectId);
        if (row.PausedAt is not null) return "The autopilot is already paused.";
        if (!row.CustomersOn && !row.SeoOn) return "The autopilot is not switched on for this website, so nothing is running.";
        await state.Pause(ctx.ProjectId, "Paused from the chat.", ctx.UserEmail);
        return "Paused. Nothing is sent or changed until you start it again.";
    }

    public async Task<string> Resume(Ctx ctx)
    {
        var row = await state.Read(ctx.ProjectId);
        if (row.PausedAt is null) return row.CustomersOn || row.SeoOn ? "The autopilot is already running." : "The autopilot is not set up yet. Open the Autopilot page to start it.";
        // It stopped for a reason a person should read first.
        if (row.PausedBy == "autopilot") return $"The autopilot stopped itself: {row.PauseReason} Please read that on the Autopilot page and press Resume there.";
        await db.Database.ExecuteSqlAsync($"update autopilot set paused_at = null, paused_by = null, pause_reason = null, updated_at = now() where project_id = {ctx.ProjectId}");
        await state.Answered(ctx.ProjectId, "paused");
        await state.Log(ctx.ProjectId, Autopilot.Half.System, "resumed", "The autopilot was started again.");
        return "Started again.";
    }

    /// <summary>The last day in plain sentences, for when there is no model to tell it.</summary>
    public async Task<string> Told(string projectId)
    {
        var (row, done, open) = (await state.Read(projectId), await Done(projectId), await Open(projectId));
        var lines = new List<string> { row.PausedAt is not null ? "The autopilot is paused." : row.CustomersOn || row.SeoOn ? "The autopilot is running." : "The autopilot is not switched on for this website." };
        lines.Add(done.Count == 0 ? "Nothing was done in the last day." : "In the last day:\n\n" + string.Join('\n', done.Select(e => "- " + e.Text)));
        if (open.Count > 0) lines.Add("Waiting for you:\n\n" + string.Join('\n', open.Select(e => "- " + e.Text)));
        return string.Join("\n\n", lines);
    }
}
