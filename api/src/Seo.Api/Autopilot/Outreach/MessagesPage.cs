using System.ComponentModel.DataAnnotations;
using Microsoft.EntityFrameworkCore;
using Seo.Api.Auth;
using Seo.Api.Core;
using Seo.Api.Data;

namespace Seo.Api.Autopilot;

/// <summary>What the Messages page and the lead's details ask for.</summary>
public class MessagesPage(SeoDb db, AutopilotState state, LeadBook book, IMailbox mailbox, ILeadReader reader, MessageWriter writer, Outreach outreach)
{
    public record Input;
    public record LeadInput([Required] string LeadId);
    public record MessageInput([Required] string MessageId);
    public record EditInput([Required] string MessageId, [Required, StringLength(150)] string Subject, [Required, StringLength(4000)] string Body);
    public record ReplyInput([Required] string LeadId, [Required, StringLength(4000)] string Text);

    public record Item(string Id, string LeadId, string LeadName, string? Email, string Direction, int? Step, string Status, string? Subject, string Body, string? Label, string? Error, DateTime At);
    public record Talk(string LeadId, string LeadName, string Stage, string LastText, DateTime LastAt, bool FromThem, bool NeedsYou);

    const string Items = """
        select m.id as "Id", m.lead_id as "LeadId", l.name as "LeadName", l.email as "Email", m.direction as "Direction", m.step as "Step", m.status as "Status", m.subject as "Subject", m.body as "Body",
          m.label as "Label", m.error as "Error", coalesce(m.sent_at, m.created_at) as "At" from lead_messages m join leads l on l.id = m.lead_id where m.project_id = {0}
        """;
#pragma warning disable EF1002, EF1003
    Task<List<Item>> Query(string rest, params object[] values) => db.Database.SqlQueryRaw<Item>(Items + rest, values).ToListAsync();
#pragma warning restore EF1002, EF1003

    async Task<Lead> Find(Ctx ctx, string leadId) => await book.Find(ctx.ProjectId, leadId) ?? throw AppError.NotFound();
    static object Say(bool ok, string message) => new { Ok = ok, Message = message };

    [Rpc("messages/list")]
    public async Task<object> List(Ctx ctx, Input _, CancellationToken stop)
    {
        var profile = (await state.Read(ctx.ProjectId)).Profile;
        var waiting = await Query(" and m.status = 'waiting' order by m.step nulls first, m.created_at limit 100", ctx.ProjectId);
        var cards = new List<object>();
        foreach (var m in waiting)
        {
            var lead = await Find(ctx, m.LeadId);
            var (url, seen) = Outreach.SeenAt(lead);
            cards.Add(new { m.Id, m.LeadId, m.LeadName, m.Email, m.Subject, m.Body, m.Step, Note = m.Error, Footer = m.Step is null ? null : MessageWriter.Footer(profile, lead, url, seen, "(unsubscribe link)") });
        }
        var talks = await db.Database.SqlQuery<Talk>($"""
            select l.id as "LeadId", l.name as "LeadName", l.stage as "Stage", left(x.body, 160) as "LastText", x.created_at as "LastAt", x.direction = 'in' as "FromThem",
              exists (select 1 from autopilot_log a where a.project_id = l.project_id and a.ref = l.id and a.needs and a.answered_at is null) as "NeedsYou"
            from leads l join lateral (select body, created_at, direction from lead_messages m where m.lead_id = l.id and m.status in ('sent', 'unknown', 'received') order by created_at desc limit 1) x on true
            where l.project_id = {ctx.ProjectId} and exists (select 1 from lead_messages r where r.lead_id = l.id and r.direction = 'in')
            order by 7 desc, x.created_at desc limit 100
            """).ToListAsync(stop);
        var sent = await Query(" and m.direction = 'out' and m.status in ('sent', 'unknown', 'failed') order by coalesce(m.sent_at, m.created_at) desc limit 100", ctx.ProjectId);
        var queued = (await outreach.Messages("m.project_id = {0} and m.status = 'queued'", ctx.ProjectId)).Count;
        return new { Waiting = cards, Conversations = talks, Sent = sent, Queued = queued };
    }

    [Rpc("messages/status")]
    public async Task<object> Status(Ctx ctx, Input _, CancellationToken stop)
    {
        var row = await state.Read(ctx.ProjectId);
        var box = await mailbox.Status(stop);
        var limit = await outreach.Today(ctx.OrganizationId, row.Profile);
        return new { Today = limit.Today, limit.Sent, limit.New, limit.MostNew, limit.Day, limit.Reason, Blockers = await outreach.Blockers(row, box), Ask = row.AskCustomers, box.Address };
    }

    [Rpc("messages/thread")]
    public async Task<object> Thread(Ctx ctx, LeadInput input, CancellationToken stop)
    {
        var lead = await Find(ctx, input.LeadId);
        var messages = await Query(" and m.lead_id = {1} and m.status <> 'cancelled' order by coalesce(m.sent_at, m.created_at), m.created_at limit 100", ctx.ProjectId, lead.Id);
        var why = lead.Email is null ? "There is no email address." : await book.Blocked(ctx.OrganizationId, lead.Email, lead.Domain, lead.Phone) ? "They asked not to be contacted."
            : lead.Consent is null && !messages.Any(m => m.Direction == "in" && m.Label is not ("bounce" or "out-of-office")) ? "You can answer once they have written to you." : null;
        return new { Messages = messages, CanReply = why is null, Why = why, CanDraft = messages.Count == 0 && lead.Stage == Stage.New && lead.Consent is null };
    }

    [Rpc("messages/reply")]
    public async Task<object> Reply(Ctx ctx, ReplyInput input, CancellationToken stop)
    {
        ctx.Require(Permissions.ManageIntegrations);
        var lead = await Find(ctx, input.LeadId);
        if ((await state.Read(ctx.ProjectId)).PausedAt is not null) return Say(false, "The autopilot is paused. Start it again to send.");
        var last = (await outreach.Messages("m.lead_id = {0} and m.direction = 'in' and coalesce(m.label, '') not in ('bounce', 'out-of-office') order by m.created_at desc limit 1", lead.Id)).FirstOrDefault();
        if (last is null && lead.Consent is null) return Say(false, "You can answer once they have written to you.");
        var subject = "Re: " + System.Text.RegularExpressions.Regex.Replace(last?.Subject ?? "Your message", @"^\s*(re:\s*)+", "", System.Text.RegularExpressions.RegexOptions.IgnoreCase);
        if (await outreach.Add(ctx.ProjectId, lead.Id, null, "queued", new(subject, input.Text.Trim(), [], false), last?.MessageId, approvedBy: ctx.UserEmail) is not { } id) return Say(false, "It could not be saved.");
        await db.Database.ExecuteSqlAsync($"update lead_messages set rule = 'person' where id = {id}", stop);
        var refusal = await outreach.Deliver(ctx.Project, id, stop: stop);
        if (refusal is not null)
        {
            // A person is waiting: say why now, rather than try again later behind their back.
            await db.Database.ExecuteSqlAsync($"update lead_messages set status = 'cancelled' where id = {id} and status = 'queued'", stop);
            return Say(false, refusal.Why);
        }
        foreach (var kind in new[] { "reply", "interested", "complaint", "form" }) await state.Answered(ctx.ProjectId, kind, lead.Id);
        return Say(true, "Sent.");
    }

    [Rpc("messages/draft")]
    public async Task<object> Draft(Ctx ctx, LeadInput input, CancellationToken stop)
    {
        var lead = await Find(ctx, input.LeadId);
        if (lead.Stage != Stage.New || lead.Consent is not null) return Say(false, "This lead was already in touch.");
        if (await book.Blocked(ctx.OrganizationId, lead.Email, lead.Domain, lead.Phone)) return Say(false, "They asked not to be contacted.");
        if (OutreachRules.Refuse(lead, Outreach.SeenAt(lead).Url) is { } no) return Say(false, no);
        if (await db.Database.SqlQuery<bool>($"select exists (select 1 from lead_messages where lead_id = {lead.Id}) as \"Value\"").SingleAsync(stop)) return Say(false, "There is a message for this lead already.");
        if (await outreach.Compose(ctx.Project, (await state.Read(ctx.ProjectId)).Profile, lead, stop) is not var (_, draft)) return Say(false, "Their website did not answer, or we saw nothing on it to write about.");
        await outreach.Add(ctx.ProjectId, lead.Id, 1, "waiting", draft);
        await outreach.AskForYes(ctx.ProjectId);
        return Say(true, "Written. It waits for your yes on the Messages page.");
    }

    [Rpc("messages/edit")]
    public async Task<object> Edit(Ctx ctx, EditInput input, CancellationToken stop)
    {
        var changed = await db.Database.ExecuteSqlAsync($"update lead_messages set subject = {input.Subject.ReplaceLineEndings(" ").Trim()}, body = {input.Body.Trim()} where id = {input.MessageId} and project_id = {ctx.ProjectId} and status = 'waiting'", stop);
        return changed > 0 ? Say(true, "Saved.") : Say(false, "This message is no longer waiting.");
    }

    [Rpc("messages/approve")]
    public async Task<object> Approve(Ctx ctx, MessageInput input, CancellationToken stop)
    {
        ctx.Require(Permissions.ManageIntegrations);
        var changed = await db.Database.ExecuteSqlAsync($"update lead_messages set status = 'queued', approved_by = {ctx.UserEmail}, send_after = null, error = null where id = {input.MessageId} and project_id = {ctx.ProjectId} and status = 'waiting'", stop);
        await outreach.AskForYes(ctx.ProjectId);
        return changed > 0 ? Say(true, "It will be sent in the next office hours, within today's limit.") : Say(false, "This message is no longer waiting.");
    }

    [Rpc("messages/approveAll")]
    public async Task<object> ApproveAll(Ctx ctx, Input _, CancellationToken stop)
    {
        ctx.Require(Permissions.ManageIntegrations);
        var changed = await db.Database.ExecuteSqlAsync($"update lead_messages set status = 'queued', approved_by = {ctx.UserEmail}, send_after = null, error = null where project_id = {ctx.ProjectId} and status = 'waiting'", stop);
        await outreach.AskForYes(ctx.ProjectId);
        return Say(true, changed == 1 ? "1 message will be sent." : $"{changed} messages will be sent, a few at a time.");
    }

    [Rpc("messages/reject")]
    public async Task<object> Reject(Ctx ctx, MessageInput input, CancellationToken stop)
    {
        var changed = await db.Database.ExecuteSqlAsync($"update lead_messages set status = 'cancelled', error = 'You said no.' where id = {input.MessageId} and project_id = {ctx.ProjectId} and status in ('waiting', 'queued')", stop);
        await outreach.AskForYes(ctx.ProjectId);
        return changed > 0 ? Say(true, "It will not be sent.") : Say(false, "This message is no longer waiting.");
    }

    /// <summary>Three real drafts for real leads, so the owner sees what would be said. Nothing is kept or sent.</summary>
    [Rpc("messages/samples")]
    public async Task<object> Samples(Ctx ctx, Input _, CancellationToken stop)
    {
        var profile = (await state.Read(ctx.ProjectId)).Profile;
        var picked = await outreach.Candidates(ctx.Project, 3);
        var allowed = picked.Count;
        if (picked.Count < 3)
            picked.AddRange((await book.Where("l.project_id = {0} and l.stage = 'new' order by (l.signals <> '[]'::jsonb) desc, l.score desc nulls last limit 10", ctx.ProjectId))
                .Where(l => picked.All(p => p.Id != l.Id)).Take(3 - picked.Count));
        var samples = new List<object>();
        foreach (var candidate in picked)
        {
            var lead = await reader.Refresh(ctx.ProjectId, candidate.Id, stop) ?? candidate;
            var draft = await writer.First(profile, lead, stop);
            var (url, seen) = Outreach.SeenAt(lead);
            samples.Add(new { LeadId = lead.Id, LeadName = lead.Name, draft.Subject, Body = draft.Body + "\n\n" + MessageWriter.Footer(profile, lead, url, seen, "(unsubscribe link)") });
        }
        var message = samples.Count == 0 ? "No businesses have been found yet. Find some first, then read the messages."
            : allowed == 0 ? "These show the wording only. None of these businesses may be written to first yet: the country or the kind of address does not allow it."
            : "This is what would be sent. Nothing has been sent.";
        return new { Samples = samples, Message = message };
    }
}
