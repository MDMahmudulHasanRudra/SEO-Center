using System.Security.Cryptography;
using System.Text;
using Hangfire;
using Microsoft.EntityFrameworkCore;
using Seo.Api.Core;
using Seo.Api.Data;
using Seo.Api.Data.Entities;
using Seo.Api.Providers;

namespace Seo.Api.Autopilot;

[Service(ServiceLifetime.Singleton)]
public class OutreachClock { public Func<DateTime> Now { get; set; } = () => DateTime.UtcNow; }

/// <summary>A row of lead_messages.</summary>
public record Msg(string Id, string ProjectId, string LeadId, string Direction, int? Step, string Status, string? Subject, string Body, string? FactsJson, string? Label,
    string? MessageId, string? InReplyTo, string? ApprovedBy, int Attempts, DateTime? SendAfter, DateTime? SentAt, string? Error, DateTime CreatedAt);
public record Facts(Signal[] Signals, bool Ai);
/// <param name="Cancel">The message can never go, as opposed to not now.</param>
public record Refusal(string Why, bool Cancel = false);
public record Limit(int Today, int Sent, int New, int MostNew, int Day, string Reason)
{
    public bool Reached => Sent >= Today;
    public bool NewReached => Reached || New >= MostNew;
}

/// <summary>Every message leaves through <see cref="Deliver"/>, which asks every question again at that moment.</summary>
[Service]
public class Outreach(SeoDb db, AutopilotState state, LeadBook book, IMailbox mailbox, ILeadReader reader, MessageWriter writer, Trouble trouble, AppAddress address, Secrets secrets, OutreachClock clock, ILogger<Outreach> log)
{
    public const int MostFormAnswers = 20;
    static readonly int[] WarmUp = [5, 10, 15, 25, 35, 50];

    public const string Columns = """
        m.id as "Id", m.project_id as "ProjectId", m.lead_id as "LeadId", m.direction as "Direction", m.step as "Step", m.status as "Status", m.subject as "Subject", m.body as "Body", m.facts::text as "FactsJson", m.label as "Label",
        m.message_id as "MessageId", m.in_reply_to as "InReplyTo", m.approved_by as "ApprovedBy", m.attempts as "Attempts", m.send_after as "SendAfter", m.sent_at as "SentAt", m.error as "Error", m.created_at as "CreatedAt"
        """;
#pragma warning disable EF1002
    public Task<List<Msg>> Messages(string condition, params object[] values) => db.Database.SqlQueryRaw<Msg>($"select {Columns} from lead_messages m where {condition}", values).ToListAsync();
#pragma warning restore EF1002
    public static string Hash(string email) => Convert.ToHexStringLower(SHA256.HashData(Encoding.UTF8.GetBytes(email.Trim().ToLowerInvariant())));
    public static string CompanyDomain(string email) => email[(email.IndexOf('@') + 1)..] is var host && LeadBook.SharedHosts.Contains(host) ? "" : Features.SiteMonitor.Registrable(host);

    // ---- what may happen today ----

    public async Task<Limit> Today(string organizationId, Profile profile)
    {
        var zone = OutreachRules.Zone(profile.TimeZone);
        var local = TimeZoneInfo.ConvertTimeFromUtc(clock.Now(), zone);
        var start = TimeZoneInfo.ConvertTimeToUtc(local.Date, zone);
        var days = await db.Database.SqlQuery<int>($"select count(distinct (at at time zone {zone.Id})::date)::int as \"Value\" from outreach_written where organization_id = {organizationId} and step > 0 and at < {start}").SingleAsync();
        var sent = await db.Database.SqlQuery<int>($"select count(*)::int as \"Value\" from outreach_written where organization_id = {organizationId} and step > 0 and at >= {start}").SingleAsync();
        var fresh = await db.Database.SqlQuery<int>($"select count(*)::int as \"Value\" from outreach_written where organization_id = {organizationId} and step = 1 and at >= {start}").SingleAsync();
        var day = days + 1;
        var cap = WarmUp[day <= 3 ? 0 : day <= 7 ? 1 : day <= 14 ? 2 : day <= 21 ? 3 : day <= 28 ? 4 : 5];
        var most = Math.Clamp(profile.MostNewPerDay, 0, 50);
        var reason = most < cap ? $"Your own limit is {most} new people a day."
            : day <= 28 ? $"Sending day {day}: a new sender starts slowly, so at most {cap} today. Mail providers trust it more this way."
            : "At most 50 a day, so your mail keeps arriving.";
        return new(cap, sent, fresh, most, day, reason);
    }

    /// <summary>3 to 10 minutes between two messages, not always the same.</summary>
    public static int GapMinutes(DateTime last) => 3 + (int)(Math.Abs(last.Ticks / 7919) % 8);
    async Task<bool> TooSoon(string organizationId)
    {
        var last = await db.Database.SqlQuery<DateTime?>($"select max(at) as \"Value\" from outreach_written where organization_id = {organizationId} and step > 0").SingleAsync();
        return last is { } l && clock.Now() < l.AddMinutes(GapMinutes(l));
    }

    /// <summary>The address in links. Null when it is one only this computer can open: nobody could unsubscribe there.</summary>
    public async Task<string?> PublicAddress() => await address.For("") is { } url && Uri.TryCreate(url, UriKind.Absolute, out var u) && !u.IsLoopback && u.Host.Contains('.') ? url.TrimEnd('/') : null;
    public async Task<string?> UnsubscribeLink(string organizationId, Lead lead) =>
        await PublicAddress() is { } url ? $"{url}/u/{secrets.Seal(string.Join('\n', "u1", organizationId, lead.ProjectId, lead.Id, lead.Email))}" : null;

    /// <summary>Where the lead's address was seen, and when.</summary>
    public static (string? Url, DateTime? At) SeenAt(Lead lead)
    {
        var seen = lead.Contacts.FirstOrDefault(c => c.Kind == "email" && string.Equals(c.Value, lead.Email, StringComparison.OrdinalIgnoreCase));
        var url = seen?.SourceUrl is { Length: > 0 } s ? s : lead.SourceUrl;
        return url is not null && url.StartsWith("http", StringComparison.OrdinalIgnoreCase) ? (url, seen?.At ?? lead.CreatedAt) : (null, null);
    }

    /// <summary>Why nothing at all can be written to strangers for this website. Empty when everything is in place.</summary>
    public async Task<List<string>> Blockers(AutopilotState.Row row, MailboxStatus box)
    {
        var list = new List<string>();
        if (row.PausedAt is not null) list.Add("The autopilot is paused. Nothing is sent until you start it again.");
        else if (!row.CustomersOn) list.Add("Finding customers is switched off.");
        if (row.ApprovedAt is null) list.Add("Read the sample messages and say yes first.");
        var s = row.Profile.Sender;
        if (new[] { s.Name, s.Business, s.PostalAddress }.Any(string.IsNullOrWhiteSpace)) list.Add("Add your name, business name and postal address. Every message must show them.");
        if (!box.Connected) list.Add("Connect your mailbox on the Integrations page.");
        else if (!box.MayWriteFirst) list.Add(box.WhyNot ?? "This mailbox may not write to new people.");
        else if (!box.DnsOk) list.Add(box.DnsProblem ?? "Your mail domain needs a setting before mail can be sent.");
        if (await PublicAddress() is null) list.Add("This app needs a public web address, so people can unsubscribe.");
        return list;
    }

    /// <summary>Every rule, asked at the moment of sending. Null means go.</summary>
    public async Task<Refusal?> Gate(Project project, Lead lead, Msg message, MailboxStatus box)
    {
        var row = await state.Read(project.Id);
        var form = await IsFormAnswer(lead, message);
        if (!await Allowed(project, message)) return new(row.PausedAt is null ? "Finding customers is switched off." : "The autopilot is paused.");
        if (lead.Email is not { } email) return new("There is no email address.", true);
        if (lead.Stage is Stage.Won or Stage.Lost) return new("This lead is closed.", true);
        if (await book.Blocked(project.OrganizationId, email, lead.Domain, lead.Phone)) return new("They asked not to be contacted.", true);
        if (!box.Connected) return new("No mailbox is connected.");
        if (message.Step is null)
        {
            // An answer: they wrote first, or asked in a form to be contacted.
            if (lead.Consent is null && !await Wrote(lead.Id)) return new("They have not written to you, so this would be writing first.", true);
            if (form && row.ApprovedAt is null) return new("The sample messages are not approved yet.");
            if (form && row.AskCustomers && message.ApprovedBy is null) return new("It waits for your yes.");
            // A form anybody can fill must not turn the mailbox into a way to bother strangers.
            if (form && await db.Database.SqlQuery<int>($"select count(*)::int as \"Value\" from outreach_written where organization_id = {project.OrganizationId} and step = 0 and at > {clock.Now().AddHours(-24)}").SingleAsync() >= MostFormAnswers)
                return new("Too many form answers today.");
            return null;
        }
        if (await Blockers(row, box) is { Count: > 0 } blockers) return new(blockers[0]);
        if (message.Step == 1)
        {
            if (lead.Stage != Stage.New) return new("This lead was already contacted.", true);
            if (row.AskCustomers && message.ApprovedBy is null) return new("It waits for your yes.");
        }
        else if (lead.Stage != Stage.Contacted) return new("The conversation moved on.", true);
        if (await Answered(lead.Id)) return new("They already wrote.", true);
        var (source, _) = SeenAt(lead);
        if (OutreachRules.Refuse(lead, source) is { } no) return new(no, true);
        if (lead.Consent is not null) return new("They asked to be contacted: they get an answer, not an offer.", true);
        var limit = await Today(project.OrganizationId, row.Profile);
        if (limit.Reached || message.Step == 1 && limit.NewReached) return new("Today's limit is reached.");
        if (CompanyDomain(email) is { Length: > 0 } domain)
        {
            var since = clock.Now().AddHours(-24);
            if (await db.Database.SqlQuery<int>($"select count(*)::int as \"Value\" from outreach_written where organization_id = {project.OrganizationId} and domain = {domain} and at > {since}").SingleAsync() >= 3)
                return new("That company already got three messages today.");
        }
        if (!OutreachRules.OfficeHours(lead.Country, row.Profile.TimeZone, clock.Now())) return new("It is not office hours where they are.");
        if (await TooSoon(project.OrganizationId)) return new("The last message only just left.");
        return null;
    }

    /// <summary>The first mail to somebody who asked in a form to be contacted.</summary>
    async Task<bool> IsFormAnswer(Lead lead, Msg message) => message.Step is null && lead.Consent is not null && !await Wrote(lead.Id)
        && !await db.Database.SqlQuery<bool>($"select exists (select 1 from lead_messages where lead_id = {lead.Id} and direction = 'out' and status in ('sent', 'unknown')) as \"Value\"").SingleAsync();

    /// <summary>A person pressing send only has to respect the pause button; the program also the switch of its half.</summary>
    async Task<bool> Allowed(Project project, Msg message) => message.Step is null && message.ApprovedBy is not null
        ? (await state.Read(project.Id)).PausedAt is null : await state.Runs(project.Id, Half.Customers);

    /// <summary>Whether they themselves wrote: an automatic reply or a returned mail is not them.</summary>
    Task<bool> Wrote(string leadId) => db.Database.SqlQuery<bool>($"select exists (select 1 from lead_messages where lead_id = {leadId} and direction = 'in' and coalesce(label, '') not in ('out-of-office', 'bounce')) as \"Value\"").SingleAsync();
    /// <summary>Anything at all came back, so no follow-up.</summary>
    Task<bool> Answered(string leadId) => db.Database.SqlQuery<bool>($"select exists (select 1 from lead_messages where lead_id = {leadId} and direction = 'in' and coalesce(label, '') <> 'out-of-office') as \"Value\"").SingleAsync();

    // ---- sending ----

    /// <summary>Sends one queued message if every rule allows it right now. Never the same one twice, whatever happens.</summary>
    /// <param name="fresh">The lead was read again just now.</param>
    public async Task<Refusal?> Deliver(Project project, string messageId, bool fresh = false, CancellationToken stop = default)
    {
        CostScope.Current = AutopilotState.Scope(project);
        if ((await Messages("m.id = {0} and m.project_id = {1} and m.direction = 'out' and m.status = 'queued'", messageId, project.Id)).FirstOrDefault() is not { } message) return new("Not waiting to be sent.");
        if (await book.Find(project.Id, message.LeadId) is not { } lead) return new("The lead is gone.", true);
        var box = await mailbox.Status(stop);
        if (await Gate(project, lead, message, box) is { } early) return await Refused(message, early);
        var row = await state.Read(project.Id);
        if (message.Step is { } step)
        {
            // Read their website again, so that what the message says is still true.
            if (!fresh)
            {
                if (await reader.Refresh(project.Id, lead.Id, stop) is not { } again) return await NoAnswer(message);
                lead = again;
            }
            var used = Json.Read<Facts>(message.FactsJson)?.Signals ?? [];
            if (used.Any(u => !lead.Signals.Any(s => s.Id == u.Id && s.Text == u.Text))) return await Rewrite(project, row, lead, message, step, stop);
            if (await mailbox.Reachable(lead.Email!, stop) == false) return await Refused(message, new("Their address does not take mail.", true));
            // Reading took a while: ask everything again, the pause button and the block list above all.
            box = await mailbox.Status(stop);
            if (await Gate(project, lead, message, box) is { } late) return await Refused(message, late);
        }

        var form = await IsFormAnswer(lead, message);
        var (text, unsubscribe) = (message.Body, (string?)null);
        if (message.Step is not null || form)
        {
            if (await UnsubscribeLink(project.OrganizationId, lead) is not { } link) return new("This app has no public address yet.");
            var (source, seen) = SeenAt(lead);
            (text, unsubscribe) = (message.Body.TrimEnd() + "\n\n" + MessageWriter.Footer(row.Profile, lead, source, seen, link), link);
        }
        var subject = (message.Step == 1 && lead.Consent is null ? OutreachRules.For(lead.Country)?.Subject ?? "" : "") + (message.Subject ?? "");
        var id = message.MessageId ?? $"{Guid.NewGuid():N}@{(box.Address is { } a && a.Contains('@') ? a[(a.IndexOf('@') + 1)..] : "localhost")}";
        var references = message.Step is > 1
            ? (await Messages("m.lead_id = {0} and m.direction = 'out' and m.status = 'sent' and m.step < {1} order by m.step", lead.Id, message.Step)).Select(m => m.MessageId!).ToArray()
            : message.InReplyTo is { } to ? [to] : [];

        // Claimed and written down before the line is opened: after a crash the row says "sending" and is never sent again.
        var key = form ? 0 : message.Step;
        var hash = Hash(lead.Email!);
        var now = clock.Now();
        await using (var tx = await db.Database.BeginTransactionAsync(stop))
        {
            if (await db.Database.ExecuteSqlAsync($"update lead_messages set status = 'sending', claimed_at = {now}, attempts = attempts + 1, message_id = {id} where id = {message.Id} and status = 'queued'", stop) == 0) return new("Somebody else is sending it.");
            if (key is not null && await db.Database.ExecuteSqlAsync($"insert into outreach_written (organization_id, email_hash, step, project_id, lead_id, domain, at) values ({project.OrganizationId}, {hash}, {key}, {project.Id}, {lead.Id}, {CompanyDomain(lead.Email!)}, {now}) on conflict do nothing", stop) == 0)
            {
                await db.Database.ExecuteSqlAsync($"update lead_messages set status = 'cancelled', error = 'This address already got this message.' where id = {message.Id}", stop);
                await tx.CommitAsync(stop);
                return new("This address already got this message.", true);
            }
            await tx.CommitAsync(stop);
        }
        // The last look at the pause button and the block list.
        if (!await Allowed(project, message) || await book.Blocked(project.OrganizationId, lead.Email, lead.Domain, lead.Phone))
        {
            await Release(project.OrganizationId, hash, key, message.Id, "queued");
            return new("The autopilot was paused.");
        }
        Sent sent;
        try
        {
            sent = await mailbox.Send(new(lead.Email!, subject, text, id, message.InReplyTo ?? references.LastOrDefault(), references.Length > 0 ? references : null, unsubscribe,
                message.Step is null && message.ApprovedBy is null), stop);
        }
        catch (Exception e)
        {
            // It may or may not have left: never try again.
            log.LogWarning(e, "Sending a message ended without an answer");
            sent = new("unknown", "The connection broke while sending.");
        }
        if (sent.State is "sent" or "unknown")
        {
            await db.Database.ExecuteSqlAsync($"update lead_messages set status = {sent.State}, sent_at = {clock.Now()}, body = {text}, subject = {subject}, error = {sent.Error} where id = {message.Id}");
            if (message.Step is 1 || form) await book.Move(project.Id, lead.Id, Stage.Contacted);
            await book.Event(lead.Id, "message", sent.State == "sent" ? $"Sent: {subject}" : $"May have been sent (the connection broke): {subject}");
            return null;
        }
        if (sent.Blocked)
        {
            await Release(project.OrganizationId, hash, key, message.Id, "queued");
            await trouble.PauseTeam(project.OrganizationId, $"Your mail server refuses to send: {sent.Error}");
            return new("The mail server refuses this sender.");
        }
        if (sent.Permanent)
        {
            await db.Database.ExecuteSqlAsync($"update lead_messages set status = 'failed', error = {sent.Error}, bounced_at = {clock.Now()} where id = {message.Id}");
            await db.Database.ExecuteSqlAsync($"update outreach_written set bounced = true where organization_id = {project.OrganizationId} and email_hash = {hash} and step = {key ?? -1}");
            await book.Block(project.Id, lead, "The address does not exist or refuses mail.");
            await trouble.CheckReturns(project.OrganizationId);
            return new("Their address refuses mail.", true);
        }
        await Release(project.OrganizationId, hash, key, message.Id, message.Attempts >= 2 ? "failed" : "queued", sent.Error);
        return new("The mail server is busy. It is tried again later.");
    }

    async Task Release(string organizationId, string hash, int? step, string messageId, string status, string? error = null)
    {
        await db.Database.ExecuteSqlAsync($"delete from outreach_written where organization_id = {organizationId} and email_hash = {hash} and step = {step ?? -1}");
        await db.Database.ExecuteSqlAsync($"update lead_messages set status = {status}, error = {error}, send_after = {clock.Now().AddHours(1)} where id = {messageId}");
    }

    async Task<Refusal> Refused(Msg message, Refusal refusal)
    {
        if (refusal.Cancel) await db.Database.ExecuteSqlAsync($"update lead_messages set status = 'cancelled', error = {refusal.Why} where id = {message.Id} and status in ('waiting', 'queued')");
        return refusal;
    }

    /// <summary>Their website is silent, so nobody knows whether the message is still true: it waits a day, and after two weeks it is given up.</summary>
    async Task<Refusal> NoAnswer(Msg message)
    {
        if (message.CreatedAt < clock.Now().AddDays(-14)) return await Refused(message, new("Their website has not answered for two weeks.", true));
        const string why = "Their website did not answer. It is tried again tomorrow.";
        await db.Database.ExecuteSqlAsync($"update lead_messages set send_after = {clock.Now().AddDays(1)}, error = {why} where id = {message.Id} and status = 'queued'");
        return new(why);
    }

    /// <summary>What was seen on their website changed: write it again, and ask again if a person had said yes to the old words.</summary>
    async Task<Refusal> Rewrite(Project project, AutopilotState.Row row, Lead lead, Msg message, int step, CancellationToken stop)
    {
        Draft draft;
        if (step == 1)
        {
            if (lead.Signals.Length == 0) return await Refused(message, new("What we saw on their website is fixed, so there is nothing to write about.", true));
            draft = await writer.First(row.Profile, lead, stop);
        }
        else draft = new(message.Subject ?? "", MessageWriter.FollowUp(row.Profile, lead, step, step == 2 ? lead.Signals.FirstOrDefault() : null), step == 2 ? lead.Signals.Take(1).ToArray() : [], false);
        var status = message.ApprovedBy is not null ? "waiting" : "queued";
        await db.Database.ExecuteSqlAsync($"update lead_messages set subject = {draft.Subject}, body = {draft.Body}, facts = {Json.Write(new Facts(draft.Used, draft.Ai))}::jsonb, status = {status}, approved_by = null, error = 'Their website changed, so the message was written again.' where id = {message.Id}");
        return new("Their website changed, so the message was written again.");
    }

    // ---- the plan ----

    /// <summary>Puts a written message in the table. Null when that step exists already.</summary>
    public async Task<string?> Add(string projectId, string leadId, int? step, string status, Draft draft, string? inReplyTo = null, DateTime? sendAfter = null, string? approvedBy = null)
    {
        var id = Guid.NewGuid().ToString();
        var added = await db.Database.ExecuteSqlAsync($"""
            insert into lead_messages (id, project_id, lead_id, direction, step, status, subject, body, facts, rule, in_reply_to, send_after, approved_by, created_at)
            values ({id}, {projectId}, {leadId}, 'out', {step}, {status}, {draft.Subject}, {draft.Body}, {Json.Write(new Facts(draft.Used, draft.Ai))}::jsonb, {(step == null ? "answer" : "email")}, {inReplyTo}, {sendAfter}, {approvedBy}, {clock.Now()})
            on conflict do nothing
            """);
        return added == 0 ? null : id;
    }

    /// <summary>New leads that may be written to, best first. Blocked, written and unsuitable ones are left out.</summary>
    public async Task<List<Lead>> Candidates(Project project, int count)
    {
        var leads = await book.Where("""
            l.project_id = {0} and l.stage = 'new' and l.email is not null and l.consent is null and l.signals <> '[]'::jsonb
            and (l.unreadable_at is null or l.unreadable_at < now() - interval '1 day')
            and not exists (select 1 from lead_messages m where m.lead_id = l.id)
            order by l.score desc nulls last, l.created_at limit 500
            """, project.Id);
        var found = new List<Lead>();
        foreach (var lead in leads)
        {
            if (found.Count == count) break;
            if (OutreachRules.Refuse(lead, SeenAt(lead).Url) is not null || await book.Blocked(project.OrganizationId, lead.Email, lead.Domain, lead.Phone)) continue;
            var hash = Hash(lead.Email!);
            if (await db.Database.SqlQuery<bool>($"select exists (select 1 from outreach_written where organization_id = {project.OrganizationId} and email_hash = {hash}) as \"Value\"").SingleAsync()) continue;
            found.Add(lead);
        }
        return found;
    }

    /// <summary>Reads the lead again and writes the first message. Null when their website gives no answer or there is nothing on it to write about.</summary>
    public async Task<(Lead Lead, Draft Draft)?> Compose(Project project, Profile profile, Lead candidate, CancellationToken stop)
    {
        if (await reader.Refresh(project.Id, candidate.Id, stop) is not { } lead) return null;
        if (lead.Signals.Length == 0 || lead.Stage != Stage.New || OutreachRules.Refuse(lead, SeenAt(lead).Url) is not null) return null;
        return (lead, await writer.First(profile, lead, stop));
    }

    async Task FollowUps(Project project, Profile profile)
    {
        var now = clock.Now();
        foreach (var (step, days) in new[] { (2, 4), (3, 10) })
        {
            var due = now.AddDays(-days);
            var old = now.AddDays(-30);
            var quiet = now.AddDays(-7);
            var recent = now.AddDays(-3);
            var ids = await db.Database.SqlQuery<string>($"""
                select l.id as "Value" from leads l join lead_messages f on f.lead_id = l.id and f.step = 1 and f.status = 'sent'
                where l.project_id = {project.Id} and l.stage = 'contacted' and f.sent_at <= {due} and f.sent_at > {old} and f.bounced_at is null
                  and ({step} = 2 or exists (select 1 from lead_messages p where p.lead_id = l.id and p.step = 2 and p.status = 'sent' and p.sent_at <= {recent}))
                  and not exists (select 1 from lead_messages n where n.lead_id = l.id and n.step = {step})
                  and not exists (select 1 from lead_messages r where r.lead_id = l.id and r.direction = 'in' and (coalesce(r.label, '') <> 'out-of-office' or r.created_at > {quiet}))
                limit 50
                """).ToListAsync();
            foreach (var id in ids)
            {
                if (await book.Find(project.Id, id) is not { } lead) continue;
                var first = (await Messages("m.lead_id = {0} and m.step = 1", id)).First();
                var signal = step == 2 ? (Json.Read<Facts>(first.FactsJson)?.Signals ?? []).FirstOrDefault(s => lead.Signals.Any(n => n.Id == s.Id && n.Text == s.Text)) : null;
                var subject = "Re: " + (first.Subject ?? "").Replace("<ADV> ", "");
                await Add(project.Id, id, step, "queued", new(subject, MessageWriter.FollowUp(profile, lead, step, signal), signal is null ? [] : [signal], false), first.MessageId);
            }
        }
    }

    /// <summary>One turn for one website: at most one message to a stranger leaves, and drafts are prepared when the owner wants to say yes first.</summary>
    public async Task Turn(Project project, CancellationToken stop = default)
    {
        CostScope.Current = AutopilotState.Scope(project);
        // A line that broke while sending, or a restart: it may have left, so it counts as sent and is never sent again.
        var stuck = clock.Now().AddMinutes(-10);
        foreach (var m in await Messages("m.project_id = {0} and m.status = 'sending' and m.claimed_at < {1}", project.Id, stuck))
        {
            await db.Database.ExecuteSqlAsync($"update lead_messages set status = 'unknown', error = 'Stopped while sending. It is not sent again.' where id = {m.Id} and status = 'sending'");
            if (m.Step == 1) await book.Move(project.Id, m.LeadId, Stage.Contacted);
        }
        var row = await state.Read(project.Id);
        if (!row.On(Half.Customers)) return;
        var box = await mailbox.Status(stop);
        if ((await Blockers(row, box)).Count > 0) return;
        // "Ask me each time" was switched on: what nobody has said yes to waits again.
        if (row.AskCustomers) await db.Database.ExecuteSqlAsync($"update lead_messages set status = 'waiting' where project_id = {project.Id} and direction = 'out' and status = 'queued' and approved_by is null and (step = 1 or step is null)");
        await FollowUps(project, row.Profile);
        if (row.AskCustomers) await Drafts(project, row.Profile, stop);

        var limit = await Today(project.OrganizationId, row.Profile);
        if (limit.Reached || await TooSoon(project.OrganizationId)) return;
        var now = clock.Now();
        foreach (var message in await Messages("m.project_id = {0} and m.direction = 'out' and m.status = 'queued' and m.step is not null and (m.send_after is null or m.send_after <= {1}) order by m.step desc, m.created_at limit 20", project.Id, now))
            if (await Deliver(project, message.Id, false, stop) is null) { await LogSent(project.Id, row.Profile); return; }
        if (row.AskCustomers || limit.NewReached) return;
        var read = 0;
        foreach (var candidate in await Candidates(project, 40))
        {
            // Reading a website takes a while: the rest wait for the next turn.
            if (read == 5) return;
            if (!OutreachRules.OfficeHours(candidate.Country, row.Profile.TimeZone, clock.Now())) continue;
            if (await mailbox.Reachable(candidate.Email!, stop) == false) { await Skip(project.Id, candidate, "Their address does not take mail."); continue; }
            read++;
            if (await Compose(project, row.Profile, candidate, stop) is not var (lead, draft)) continue;
            if (await Add(project.Id, lead.Id, 1, "queued", draft) is not { } id) continue;
            if (await Deliver(project, id, true, stop) is null) await LogSent(project.Id, row.Profile);
            return;
        }
    }

    Task Skip(string projectId, Lead lead, string why) => db.Database.ExecuteSqlAsync($"""
        insert into lead_messages (id, project_id, lead_id, direction, step, status, body, error, created_at)
        values ({Guid.NewGuid().ToString()}, {projectId}, {lead.Id}, 'out', 1, 'cancelled', '', {why}, {clock.Now()}) on conflict do nothing
        """);

    async Task Drafts(Project project, Profile profile, CancellationToken stop)
    {
        var limit = await Today(project.OrganizationId, profile);
        var open = (await Messages("m.project_id = {0} and m.step = 1 and m.status in ('waiting', 'queued')", project.Id)).Count;
        // A few at a time: a small model writes slowly.
        var wanted = Math.Min(3, Math.Min(limit.Today, limit.MostNew) - open);
        if (wanted > 0)
            foreach (var candidate in await Candidates(project, wanted))
                if (await Compose(project, profile, candidate, stop) is var (lead, draft))
                    await Add(project.Id, lead.Id, 1, "waiting", draft);
        await AskForYes(project.Id);
    }

    public async Task AskForYes(string projectId)
    {
        var waiting = (await Messages("m.project_id = {0} and m.status = 'waiting'", projectId)).Count;
        if (waiting == 0) await state.Answered(projectId, "drafts", "drafts");
        else await state.Need(projectId, Half.Customers, "drafts", waiting == 1 ? "1 message waits for your yes." : $"{waiting} messages wait for your yes.", $"/p/{projectId}/customers/messages", "drafts");
    }

    /// <summary>One line a day, kept up to date, rather than one per message.</summary>
    async Task LogSent(string projectId, Profile profile)
    {
        var zone = OutreachRules.Zone(profile.TimeZone);
        var date = TimeZoneInfo.ConvertTimeFromUtc(clock.Now(), zone).Date;
        var start = TimeZoneInfo.ConvertTimeToUtc(date, zone);
        var count = await db.Database.SqlQuery<int>($"select count(*)::int as \"Value\" from outreach_written where project_id = {projectId} and step > 0 and at >= {start}").SingleAsync();
        if (count == 0) return;
        var text = count == 1 ? "Wrote to 1 business today." : $"Wrote to {count} businesses today.";
        var day = date.ToString("yyyy-MM-dd");
        if (await db.Database.ExecuteSqlAsync($"update autopilot_log set text = {text}, at = now() where project_id = {projectId} and kind = 'outreach-sent' and ref = {day}") == 0)
            await state.Log(projectId, Half.Customers, "outreach-sent", text, $"/p/{projectId}/customers/messages", day);
    }

}

/// <summary>What stops the whole team's sending: their mailbox is what is at risk.</summary>
[Service]
public class Trouble(SeoDb db, AutopilotState state)
{
    public async Task PauseTeam(string organizationId, string reason)
    {
        foreach (var id in await db.Projects.Where(p => p.OrganizationId == organizationId).Select(p => p.Id).ToListAsync())
            if ((await state.Read(id)).CustomersOn) await state.Pause(id, reason);
    }

    /// <summary>Stops when more than 3 of 100 come back, and at least 3: going on would get the mailbox blocked.</summary>
    public async Task CheckReturns(string organizationId)
    {
        var last = await db.Database.SqlQuery<bool>($"select bounced as \"Value\" from outreach_written where organization_id = {organizationId} and step > 0 order by at desc limit 100").ToListAsync();
        var returned = last.Count(b => b);
        if (returned >= 3 && returned * 100 > 3 * last.Count) await PauseTeam(organizationId, $"{returned} of the last {last.Count} emails came back. Check where the addresses come from before starting again.");
    }
}
