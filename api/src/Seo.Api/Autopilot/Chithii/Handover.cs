using System.Net;
using System.Text;
using System.Text.Json.Nodes;
using Hangfire;
using Microsoft.EntityFrameworkCore;
using Seo.Api.Core;
using Seo.Api.Crawl;
using Seo.Api.Data;
using Seo.Api.Integrations;
using Seo.Api.Providers;

namespace Seo.Api.Autopilot;

/// <summary>
/// Posts an interested lead to Chithii, once. Chithii has no duplicate check, so a post whose outcome is unknown is never
/// repeated; one that clearly did not arrive waits and is tried again.
/// </summary>
[Service(As = typeof(IHandover))]
public class Handover(SeoDb db, AutopilotState state, LeadBook book, IConfiguration config, PublicWeb web, ILogger<Handover> log) : IHandover
{
    const int MostTries = 24;
    record Due(string LeadId, string ProjectId, string Summary, int Tries);

    // The keys are the team's own: they are only readable with the team in scope, set in the method that reads them.
    async Task<Ctx?> Team(string projectId) => await db.Projects.AsNoTracking().FirstOrDefaultAsync(p => p.Id == projectId && p.ArchivedAt == null) is { } project ? AutopilotState.Scope(project) : null;

    public async Task<bool> Connected(string projectId)
    {
        if (await Team(projectId) is not { } team) return false;
        CostScope.Current = team;
        return config["Chithii:ApiKey"] is { Length: > 0 };
    }

    public async Task Give(Lead lead, string summary, CancellationToken stop = default)
    {
        if (!await Connected(lead.ProjectId) || await book.Find(lead.ProjectId, lead.Id) is not { ChithiiId: null }) return;
        await db.Database.ExecuteSqlAsync($"insert into chithii_handovers (lead_id, project_id, summary) values ({lead.Id}, {lead.ProjectId}, {summary}) on conflict do nothing");
        await Send(lead.ProjectId, lead.Id, stop);
    }

    /// <summary>What could not be sent before: Chithii was down, the key was refused, or the autopilot was paused.</summary>
    [Every("*/10 * * * *"), AutomaticRetry(Attempts = 0), DisableConcurrentExecution(0)]
    public async Task Retry()
    {
        await db.Database.ExecuteSqlAsync($"delete from chithii_events where at < now() - interval '30 days'");
        var due = await db.Database.SqlQuery<Due>($"""
            select h.lead_id as "LeadId", h.project_id as "ProjectId", h.summary as "Summary", h.tries as "Tries" from chithii_handovers h
            left join autopilot a on a.project_id = h.project_id
            where h.done_at is null and h.next_at <= now() and a.paused_at is null order by h.next_at limit 100
            """).ToListAsync();
        foreach (var row in due)
            try { await Send(row.ProjectId, row.LeadId, CancellationToken.None); }
            catch (Exception e) { log.LogError(e, "Handover of lead {Lead} failed", row.LeadId); }
    }

    async Task Send(string projectId, string leadId, CancellationToken stop)
    {
        if (await Team(projectId) is not { } team) return;
        CostScope.Current = team;
        if (config["Chithii:ApiKey"] is not { Length: > 0 } apiKey || await book.Find(projectId, leadId) is not { ChithiiId: null } lead) return;
        if ((await state.Read(projectId)).PausedAt is not null) return;
        // Taking the row moves it into the future, so two jobs never post the same lead.
        var row = (await db.Database.SqlQuery<Due>($"""
            update chithii_handovers set tries = tries + 1, next_at = now() + make_interval(mins => least(360, 5 * power(2, least(tries, 10)))::int)
            where lead_id = {leadId} and done_at is null and next_at <= now()
            returning lead_id as "LeadId", project_id as "ProjectId", summary as "Summary", tries as "Tries"
            """).ToListAsync()).FirstOrDefault();
        if (row is null) return;

        HttpStatusCode status;
        string? id = null;
        try
        {
            using var response = await web.Send(ChithiiKey.Base(config["Chithii:Url"]) + "/api/public/v1/leads", new Dictionary<string, string> { ["Authorization"] = "Bearer " + apiKey },
                method: HttpMethod.Post, content: new StringContent(Json.Write(Body(lead, row.Summary)), Encoding.UTF8, "application/json"), stop: stop);
            status = response.StatusCode;
            if (response.IsSuccessStatusCode)
                try { id = JsonNode.Parse(await PublicWeb.Text(response, 65536))?["data"]?["id"].Text(); }
                catch (Exception e) when (e is System.Text.Json.JsonException or InvalidOperationException or IOException or OperationCanceledException) { log.LogWarning("Chithii took lead {Lead} and its answer could not be read", leadId); }
        }
        catch (HttpRequestException e) when (e.HttpRequestError is HttpRequestError.NameResolutionError or HttpRequestError.ConnectionError or HttpRequestError.SecureConnectionError)
        {
            await GiveUpAfter(row, lead);
            return;
        }
        catch (AppError) { await GiveUpAfter(row, lead); return; }
        catch (Exception e) when (e is HttpRequestException or OperationCanceledException)
        {
            log.LogWarning(e, "No answer from Chithii for lead {Lead}", leadId);
            await Unsure(lead);
            return;
        }

        if ((int)status is >= 200 and < 300)
        {
            await Done(leadId);
            if (id is not null) await db.Database.ExecuteSqlAsync($"update leads set chithii_id = {id}, updated_at = now() where id = {leadId}");
            await book.Event(leadId, "handover", "Sent to Chithii");
            await state.Log(projectId, Half.Customers, "handover", $"Moved {lead.Name} to Chithii.", $"/p/{projectId}/customers?lead={leadId}", leadId);
            await state.Answered(projectId, "chithii");
        }
        // A gateway that gave up waiting may still have delivered it.
        else if (status == HttpStatusCode.GatewayTimeout) await Unsure(lead);
        else
        {
            log.LogWarning("Chithii answered {Status} for lead {Lead}", (int)status, leadId);
            if ((int)status is >= 400 and < 500 and not 429)
                await state.Need(projectId, Half.Customers, "chithii", "Chithii did not accept an interested person. Open Integrations, then Chithii, and check the API key.", $"/p/{projectId}/integrations");
            await GiveUpAfter(row, lead);
        }
    }

    Task Done(string leadId) => db.Database.ExecuteSqlAsync($"update chithii_handovers set done_at = now() where lead_id = {leadId}");

    async Task GiveUpAfter(Due row, Lead lead)
    {
        if (row.Tries < MostTries) return;
        await Done(lead.Id);
        await state.Need(lead.ProjectId, Half.Customers, "chithii-lead", $"{lead.Name} could not be sent to Chithii. Please add them there yourself.", $"/p/{lead.ProjectId}/customers?lead={lead.Id}", lead.Id);
    }

    async Task Unsure(Lead lead)
    {
        await Done(lead.Id);
        await state.Need(lead.ProjectId, Half.Customers, "chithii-lead", $"Chithii did not say whether {lead.Name} arrived. Look there, and add them yourself if they are missing.", $"/p/{lead.ProjectId}/customers?lead={lead.Id}", lead.Id);
    }

    object Body(Lead lead, string summary)
    {
        var link = config["PublicUrl"] is { Length: > 0 } app ? $"\n\nIn SEO Center: {app.TrimEnd('/')}/p/{lead.ProjectId}/customers?lead={lead.Id}" : "";
        var notes = summary.Trim() + (lead.Website is null ? "" : $"\nWebsite: {lead.Website}") + link;
        return new { name = lead.Name, company = lead.Name, phone = lead.Phone, email = lead.Email, source = "SEO Center", value = lead.Value, currency = lead.Currency, notes = notes.Length > 4000 ? notes[..4000] : notes };
    }

    public async Task<string?> Link(string projectId, Lead? lead = null)
    {
        if (await Team(projectId) is not { } team) return null;
        CostScope.Current = team;
        var profile = (await state.Read(projectId)).Profile;
        var reference = lead is null ? null : new string(lead.Id.Where(char.IsLetterOrDigit).Take(8).ToArray());
        var value = profile.Goal.Value?.Trim();
        switch (profile.Goal.Kind)
        {
            case "chithii":
                return ChithiiKey.ChatKey(config["Chithii:ChatKey"]) is { } chat ? $"{ChithiiKey.Base(config["Chithii:Url"])}/c/{chat}" + (reference is null ? "" : $"?utm_campaign=seo-{reference}") : null;
            case "whatsapp" or "call" when value is not null:
                var digits = string.Concat(value.Where(char.IsDigit));
                // A local number (01711…) without a known country would reach a stranger or nobody.
                var number = LeadBook.Phone(value, profile.Areas.FirstOrDefault()?.Country) ?? (digits.StartsWith('0') || digits.Length < 8 ? null : "+" + digits);
                if (number is null) return null;
                if (profile.Goal.Kind == "call") return "tel:" + number;
                var hello = profile.Language == "bn" ? "আসসালামু আলাইকুম, আমি আরও জানতে চাই।" : "Hello, I would like to know more.";
                if (lead is not null) hello += $" ({lead.Name}, ref {reference})";
                return $"https://wa.me/{number.TrimStart('+')}?text={Uri.EscapeDataString(hello)}";
            case "link":
                return value;
            default:
                return null;
        }
    }
}
