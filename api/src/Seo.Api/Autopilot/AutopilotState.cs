using System.ComponentModel.DataAnnotations.Schema;
using Microsoft.EntityFrameworkCore;
using Seo.Api.Alerts;
using Seo.Api.Core;
using Seo.Api.Data;
using Seo.Api.Providers;

namespace Seo.Api.Autopilot;

/// <summary>Whether the autopilot may work for a website, what it knows about the owner, and the list of what it did.</summary>
[Service]
public class AutopilotState(SeoDb db, AlertSender alerts)
{
    public record Row(string ProjectId, string ProfileJson, bool CustomersOn, bool SeoOn, bool AskCustomers, bool AskSeo, bool AskArticles, DateTime? ApprovedAt, DateTime? PausedAt, string? PausedBy, string? PauseReason)
    {
        [NotMapped] public Profile Profile => Json.Read<Profile>(ProfileJson) ?? new();
        public bool On(Half half) => PausedAt is null && (half == Half.Customers ? CustomersOn : half == Half.Seo && SeoOn);
    }

    public async Task<Row> Read(string projectId) => (await db.Database.SqlQuery<Row>($"""
        select project_id as "ProjectId", profile::text as "ProfileJson", customers_on as "CustomersOn", seo_on as "SeoOn", ask_customers as "AskCustomers", ask_seo as "AskSeo", ask_articles as "AskArticles",
          approved_at as "ApprovedAt", paused_at as "PausedAt", paused_by as "PausedBy", pause_reason as "PauseReason" from autopilot where project_id = {projectId}
        """).ToListAsync()).FirstOrDefault() ?? new(projectId, "{}", false, false, true, true, true, null, null, null, null);

    /// <summary>Ask again right before anything that leaves this server: the owner may have pressed pause a second ago.</summary>
    public async Task<bool> Runs(string projectId, Half half) => (await Read(projectId)).On(half) && await db.Projects.AnyAsync(p => p.Id == projectId && p.ArchivedAt == null);

    /// <summary>The websites a scheduled job works through. Set <c>CostScope.Current</c> to each one's scope in the method that does the work.</summary>
    public async Task<List<Data.Entities.Project>> Projects(Half half)
    {
        var ids = half == Half.Customers
            ? await db.Database.SqlQuery<string>($"select project_id as \"Value\" from autopilot where paused_at is null and customers_on").ToListAsync()
            : await db.Database.SqlQuery<string>($"select project_id as \"Value\" from autopilot where paused_at is null and seo_on").ToListAsync();
        return await db.Projects.AsNoTracking().Where(p => ids.Contains(p.Id) && p.ArchivedAt == null).OrderBy(p => p.Id).ToListAsync();
    }

    public static Ctx Scope(Data.Entities.Project project) => CostScope.For(project.OrganizationId, project);

    /// <summary>Keeps the profile and starts the row. The switches are changed by <c>AutopilotPage</c> only.</summary>
    public Task SaveProfile(string projectId, Profile profile) => db.Database.ExecuteSqlAsync($"""
        insert into autopilot (project_id, profile) values ({projectId}, {Json.Write(profile)}::jsonb)
        on conflict (project_id) do update set profile = excluded.profile, updated_at = now()
        """);

    /// <summary>One finished thing, as a sentence the owner understands: "Found 40 dentists in Dhaka".</summary>
    /// <param name="link">A path in the app, such as /p/{id}/customers?lead=…</param>
    public Task Log(string projectId, Half half, string kind, string text, string? link = null, string? reference = null) =>
        db.Database.ExecuteSqlAsync($"insert into autopilot_log (project_id, half, kind, text, link, ref) values ({projectId}, {Name(half)}, {kind}, {text}, {link}, {reference})");

    /// <summary>Something only the owner can do. Asking the same thing again changes nothing while it is still open.</summary>
    public Task Need(string projectId, Half half, string kind, string text, string? link = null, string? reference = null) => db.Database.ExecuteSqlAsync($"""
        insert into autopilot_log (project_id, half, kind, text, link, ref, needs) values ({projectId}, {Name(half)}, {kind}, {text}, {link}, {reference}, true)
        on conflict (project_id, kind, coalesce(ref, '')) where needs and answered_at is null do update set text = excluded.text, link = excluded.link
        """);

    public Task Answered(string projectId, string kind, string? reference = null) => db.Database.ExecuteSqlAsync($"""
        update autopilot_log set answered_at = now() where project_id = {projectId} and kind = {kind} and coalesce(ref, '') = coalesce({reference}::text, '') and needs and answered_at is null
        """);

    /// <summary>Stops both halves until a person switches them on again. For trouble the program must not work through, such as many returned mails.</summary>
    public async Task Pause(string projectId, string reason, string by = "autopilot")
    {
        if (await db.Database.ExecuteSqlAsync($"update autopilot set paused_at = now(), paused_by = {by}, pause_reason = {reason}, updated_at = now() where project_id = {projectId} and paused_at is null") == 0) return;
        await Log(projectId, Half.System, "paused", by == "autopilot" ? $"The autopilot stopped itself. {reason}" : "The autopilot was paused.");
        if (by != "autopilot") return;
        await Need(projectId, Half.System, "paused", $"The autopilot stopped itself: {reason}", $"/p/{projectId}/autopilot");
        await alerts.Raise(projectId, new("autopilot", "The autopilot stopped itself", reason, alerts.Link($"/p/{projectId}/autopilot")));
    }

    static string Name(Half half) => half.ToString().ToLowerInvariant();
}
