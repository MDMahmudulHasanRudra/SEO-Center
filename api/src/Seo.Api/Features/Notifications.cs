using Microsoft.EntityFrameworkCore;
using Seo.Api.Auth;
using Seo.Api.Core;
using Seo.Api.Data;
using Seo.Api.Data.Entities;

namespace Seo.Api.Features;

public class Notifications(SeoDb db, CallerService caller)
{
    public record Cursor(string Id, string CreatedAt);
    public record ListInput(Cursor? Before);
    public record ReadInput(string? Id, Cursor? Through);

    /// <summary>The last month's notices for projects this person can open.</summary>
    IQueryable<Notification> Visible(Ctx ctx)
    {
        var projects = caller.AccessibleProjects(ctx).Select(p => p.Id);
        var month = Clock.Iso(DateTime.UtcNow.AddDays(-30));
        return db.Notifications.Where(n => n.CreatedAt.CompareTo(month) > 0 && projects.Contains(n.ProjectId));
    }

    [Rpc("notifications/getNotificationStatus", Scope.User)]
    public async Task<object> Status(Ctx ctx) => new { ctx.UserId, ctx.OrganizationId, unread = await Visible(ctx).AnyAsync(n => !n.NotificationReads.Any(r => r.UserId == ctx.UserId)) };

    [Rpc("notifications/getNotifications", Scope.User)]
    public async Task<object> List(Ctx ctx, ListInput input)
    {
        var rows = Visible(ctx);
        if (input.Before is { } b) rows = rows.Where(n => n.CreatedAt.CompareTo(b.CreatedAt) < 0 || n.CreatedAt == b.CreatedAt && n.Id.CompareTo(b.Id) < 0);
        var page = await rows.OrderByDescending(n => n.CreatedAt).ThenByDescending(n => n.Id).Take(6).Select(n => new { Event = n, ProjectName = n.Project.Name, Read = n.NotificationReads.Any(r => r.UserId == ctx.UserId) }).AsNoTracking().ToListAsync();
        var items = page.Take(5).Select(x => x.Event.Kind == "audit"
            ? (object)new { x.Event.Id, x.Event.ProjectId, x.ProjectName, x.Event.CreatedAt, x.Read, x.Event.Kind, x.Event.AuditId, x.Event.IssueType, x.Event.AffectedPages }
            : new { x.Event.Id, x.Event.ProjectId, x.ProjectName, x.Event.CreatedAt, x.Read, x.Event.Kind, x.Event.EndDate, percent = (int)Math.Round(Math.Abs(x.Event.Clicks!.Value - x.Event.PreviousClicks!.Value) * 100.0 / x.Event.PreviousClicks.Value) });
        return new { items, next = page.Count > 5 ? new { page[4].Event.CreatedAt, page[4].Event.Id } : null };
    }

    [Rpc("notifications/markNotificationsRead", Scope.User)]
    public async Task MarkRead(Ctx ctx, ReadInput input)
    {
        var rows = Visible(ctx).Where(n => !n.NotificationReads.Any(r => r.UserId == ctx.UserId));
        if (input.Id is { } id) rows = rows.Where(n => n.Id == id);
        else if (input.Through is { } t) rows = rows.Where(n => n.CreatedAt.CompareTo(t.CreatedAt) < 0 || n.CreatedAt == t.CreatedAt && n.Id.CompareTo(t.Id) <= 0);
        else throw AppError.Invalid("Choose what to mark as read.");
        var ids = await rows.Select(n => n.Id).ToArrayAsync();
        await db.Database.ExecuteSqlAsync($"insert into notification_reads (notification_id, user_id, read_at) select id, {ctx.UserId}, {Clock.NowIso()} from unnest({ids}) as t(id) on conflict do nothing");
    }
}
