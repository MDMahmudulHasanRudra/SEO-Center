using Microsoft.EntityFrameworkCore;
using Seo.Api.Core;
using Seo.Api.Data;
using Seo.Api.Data.Entities;

namespace Seo.Api.Jobs;

/// <summary>Writes the notices behind the bell: what got worse since the last audit.</summary>
public class Notifier(SeoDb db, Alerts.AlertSender alerts)
{
    static string Scope(Audit audit)
    {
        var c = Json.Read<AuditConfig>(audit.Config)!;
        return Json.Write(new { c.PathPrefix, c.MaxPages, c.RenderJavaScript, c.CrawlerCredentialId, Exclude = (c.ExcludePaths ?? []).Order() });
    }

    record Change(int Pages, int Kinds, string? Type);

    public async Task AuditChanged(Audit audit)
    {
        string[] stops = ["crawl-rate-limited", "crawl-time-limit", "crawl-credits-exhausted"];
        // Only a crawl of the same scope that also ran to its end is a fair comparison.
        var runs = await db.Audits.AsNoTracking().Where(a => a.ProjectId == audit.ProjectId && a.StartUrl == audit.StartUrl && a.Status == "completed" && a.CompletedAt!.CompareTo(audit.CompletedAt) <= 0 && !a.AuditIssues.Any(i => stops.Contains(i.IssueType)))
            .OrderByDescending(a => a.CompletedAt).Take(101).ToListAsync();
        if (runs.All(r => r.Id != audit.Id) || runs.FirstOrDefault(r => r.Id != audit.Id && Scope(r) == Scope(audit)) is not { } previous) return;
        var change = await db.Database.SqlQuery<Change>($"""
            with pair as (
              select p.id, p.is_indexable, p.status_code, b.id as old_id, b.is_indexable as old_indexable, b.title as old_title, b.content_hash as old_hash from audit_pages p
              join audit_pages b on b.audit_id = {previous.Id} and b.url = p.url and b.fetch_class = 'ok' and b.status_code between 200 and 299 where p.audit_id = {audit.Id} and p.fetch_class = 'ok'),
            hidden as (
              select count(*) filter (where not is_indexable) as gone, count(*) as total from pair where old_indexable and status_code between 200 and 299),
            fresh as (
              select i.issue_type, pair.id from audit_issues i join pair on pair.id = i.page_id where i.audit_id = {audit.Id} and (
                i.issue_type = 'broken-internal-link' and (pair.old_hash is not null or pair.old_title is not null) and exists (select 1 from audit_pages t where t.audit_id = {previous.Id}
                  and t.url = i.details_json::json ->> 'targetUrl' and t.fetch_class = 'ok' and t.status_code between 200 and 299)
                or (i.issue_type = 'server-error' or i.issue_type = 'missing-title' and pair.old_title is not null
                  or i.issue_type = 'noindex-page' and pair.old_indexable and (select gone >= 5 and gone * 10 >= total from hidden))
                  and not exists (select 1 from audit_issues o where o.page_id = pair.old_id and o.issue_type = i.issue_type)))
            select count(distinct id)::int as "Pages", count(distinct issue_type)::int as "Kinds", min(issue_type) as "Type" from fresh
            """).SingleAsync();
        if (change.Pages == 0) return;
        db.Notifications.Add(new()
        {
            Id = Guid.NewGuid().ToString(), Kind = "audit", ProjectId = audit.ProjectId, AuditId = audit.Id, PreviousAuditId = previous.Id, AffectedPages = change.Pages, IssueType = change.Kinds == 1 ? change.Type : null, CreatedAt = Clock.NowIso(),
        });
        await db.SaveChangesAsync();
        await alerts.Raise(audit.ProjectId, new("audit", "site check found new problems", $"{change.Pages} page{(change.Pages == 1 ? "" : "s")} got worse since the last check.", alerts.Link($"/p/{audit.ProjectId}/audit")));
    }

    public Task DeleteOld()
    {
        var month = Clock.Iso(DateTime.UtcNow.AddDays(-30));
        return db.Notifications.Where(n => n.CreatedAt.CompareTo(month) <= 0).ExecuteDeleteAsync();
    }
}
