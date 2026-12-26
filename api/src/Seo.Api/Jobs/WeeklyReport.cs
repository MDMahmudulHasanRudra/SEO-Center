using System.Globalization;
using System.Net;
using Hangfire;
using Microsoft.EntityFrameworkCore;
using Seo.Api.Auth;
using Seo.Api.Core;
using Seo.Api.Data;
using Seo.Api.Data.Entities;
using Seo.Api.Features;
using Seo.Api.Providers;

namespace Seo.Api.Jobs;

/// <summary>Monday's email: last week's search numbers against the week before, for people who asked for it.</summary>
public class WeeklyReport(SeoDb db, SearchConsole console, RankTracking ranks, SiteAudit audits, Mailer mail, CallerService callers, AppAddress address, Alerts.AlertSender alerts, Autopilot.AutopilotNumbers autopilot, ILogger<WeeklyReport> log)
{
    const int ComparedRows = 1000;
    static readonly CultureInfo En = CultureInfo.InvariantCulture;

    [AutomaticRetry(Attempts = 0), DisableConcurrentExecution(60)]
    public async Task Send()
    {
        var today = DateTime.UtcNow.Date;
        var monday = today.AddDays(-(((int)today.DayOfWeek + 6) % 7));
        await SendToChats(monday);
        if (!mail.Configured) return;
        var (week, active) = (SearchConsole.Day(monday), Clock.Now().AddDays(-30));
        var people = await db.Users.AsNoTracking().Where(u => u.ProductUpdatesOptIn == true && u.Sessions.Any(s => s.UpdatedAt >= active) && !db.WeeklyReportSends.Any(s => s.UserId == u.Id && s.WeekStart == week)).ToListAsync();
        foreach (var user in people)
        {
            // Claimed first, so a restart never mails the same person twice.
            if (await db.Database.ExecuteSqlAsync($"insert into weekly_report_sends (user_id, week_start, status, updated_at) values ({user.Id}, {week}, 'sending', {Clock.NowIso()}) on conflict do nothing") == 0) continue;
            string? projectId = null;
            var status = "skipped";
            try
            {
                if (await address.For(user.Id) is { } app && await PickProject(user) is { } ctx)
                {
                    projectId = ctx.ProjectId;
                    if (await Build(ctx, monday, app) is { } message) { await mail.Send(user.Email, message.Subject, message.Html); status = "sent"; }
                }
            }
            catch (SearchConsoleError e) when (e.LostAccess) { }
            catch (Exception e) { status = "failed"; log.LogError(e, "Weekly report for user {User} failed", user.Id); }
            await db.WeeklyReportSends.Where(s => s.UserId == user.Id && s.WeekStart == week).ExecuteUpdateAsync(s => s.SetProperty(x => x.Status, status).SetProperty(x => x.ProjectId, projectId).SetProperty(x => x.UpdatedAt, Clock.NowIso()));
        }
    }

    /// <summary>The same week as a few lines of text, for the chat channels switched on for a project.</summary>
    async Task SendToChats(DateTime monday)
    {
        var routes = await db.Database.SqlQuery<ChatRoute>($"select project_id as \"ProjectId\", channel as \"Channel\", user_id as \"UserId\" from alert_routes where channel <> 'email' and kinds like '%weekly%'").ToListAsync();
        foreach (var project in routes.GroupBy(r => r.ProjectId))
        {
            // Each project posts to the chats its own team connected.
            if (await db.Projects.Where(p => p.Id == project.Key && p.ArchivedAt == null).Select(p => p.OrganizationId).FirstOrDefaultAsync() is not { } organization) continue;
            CostScope.Current = CostScope.For(organization);
            var connected = alerts.Channels.Where(c => c.Connected).Select(c => c.Channel).ToHashSet();
            // Already queued this week: a rerun must not post twice.
            var done = await db.Database.SqlQuery<string>($"select channel as \"Value\" from alert_log where project_id = {project.Key} and kind = 'weekly' and created_at >= {monday}").ToListAsync();
            var waiting = project.Where(r => connected.Contains(r.Channel) && !done.Contains(r.Channel)).ToList();
            if (waiting.Count == 0) continue;
            try
            {
                var email = await db.Users.Where(u => u.Id == waiting[0].UserId).Select(u => u.Email).FirstOrDefaultAsync();
                if (email is null || await callers.RoleIn(waiting[0].UserId, organization) is not { } role) continue;
                var ctx = new Ctx(waiting[0].UserId, email, organization, role);
                if (await callers.AccessibleProject(ctx, project.Key) is not { } open || await Build(ctx with { OpenProject = open }, monday, await address.For(ctx.UserId) ?? "") is not { } report) continue;
                foreach (var route in waiting)
                    await alerts.Queue(project.Key, route.Channel, route.UserId, new("weekly", report.Subject, report.Short, alerts.Link($"/p/{project.Key}/search-performance?range=last_7_days")));
            }
            catch (SearchConsoleError e) when (e.LostAccess) { }
            catch (Exception e) { log.LogWarning(e, "Weekly message for project {Project} failed", project.Key); }
        }
    }

    record ChatRoute(string ProjectId, string Channel, string UserId);

    /// <summary>The project last opened, or the newest connected one this person may see.</summary>
    async Task<Ctx?> PickProject(User user)
    {
        var last = await db.Projects.Where(p => p.Id == user.LastProjectId).Select(p => p.OrganizationId).FirstOrDefaultAsync();
        var joined = await db.Members.Where(m => m.UserId == user.Id).OrderByDescending(m => m.CreatedAt).Select(m => m.OrganizationId).ToListAsync();
        foreach (var organization in joined.Prepend(user.LastActiveOrganizationId).Prepend(last).OfType<string>().Distinct())
        {
            if (await callers.RoleIn(user.Id, organization) is not { } role) continue;
            var ctx = new Ctx(user.Id, user.Email, organization, role);
            var connected = await db.GscConnections.Where(c => c.OrganizationId == organization).OrderByDescending(c => c.UpdatedAt).Select(c => c.ProjectId).ToListAsync();
            foreach (var id in connected.OrderBy(id => id == user.LastProjectId ? 0 : 1))
                if (await callers.AccessibleProject(ctx, id) is { } project) return ctx with { OpenProject = project };
        }
        return null;
    }

    static string Html(string text) => WebUtility.HtmlEncode(text);
    static string Count(int n, string noun) => $"{n.ToString("N0", En)} {noun}{(n == 1 ? "" : "s")}";

    static (string Text, int Way) Percent(double now, double before)
    {
        if (before == 0) return (now > 0 ? "New" : "No change", 0);
        var change = (int)Math.Round((now - before) / before * 100, MidpointRounding.AwayFromZero);
        return change == 0 ? ("No change", 0) : ($"{(change > 0 ? "+" : "−")}{Math.Abs(change).ToString("N0", En)}%", Math.Sign(change));
    }
    static (string Text, int Way) Points(double change, string unit)
    {
        change = Math.Round(change, 1);
        return change == 0 ? ("No change", 0) : ($"{(change > 0 ? "+" : "−")}{Math.Abs(change).ToString("F1", En)}{unit}", Math.Sign(change));
    }

    async Task<(string Subject, string Html, string Short)?> Build(Ctx ctx, DateTime monday, string app)
    {
        var site = await console.Open(ctx.ProjectId);
        var week = SearchConsole.Range("last_7_days", monday);
        var before = SearchConsole.Before(week.Start, week.End);
        Task<List<SearchRow>> Read((string Start, string End) days, string by) => console.Query(site, new(days.Start, days.End, [by], RowLimit: ComparedRows));
        var reads = await Task.WhenAll(Read(week, "date"), Read(before, "date"), Read(week, "query"), Read(before, "query"), Read(week, "page"), Read(before, "page"));
        var (now, old) = (SearchPerformance.Sum(reads[0]), SearchPerformance.Sum(reads[1]));
        if (now.Impressions == 0) return null;

        static string Row(string name, string value, (string Text, int Way) change) =>
            $"<tr><td style=\"padding:8px 0;color:#555\">{Html(name)}</td><td style=\"padding:8px 0;text-align:right;font-weight:600\">{Html(value)}</td><td style=\"padding:8px 0 8px 16px;text-align:right;color:{(change.Way > 0 ? "#137333" : change.Way < 0 ? "#b3261e" : "#555")}\">{Html(change.Text)}</td></tr>";
        static string Movers(string title, List<SearchRow> now, List<SearchRow> old, Func<string, string> label)
        {
            var (gained, lost) = SearchPerformance.Changes(now, old, ComparedRows);
            var rows = gained.Take(3).Concat(lost.Take(3)).Select(c => (c.Key, Change: (int)(c.Clicks - c.PrevClicks))).Where(c => Math.Abs(c.Change) >= 3)
                .Select(c => Row(label(c.Key), "", ($"{(c.Change > 0 ? "+" : "−")}{Count(Math.Abs(c.Change), "click")}", Math.Sign(c.Change)))).ToList();
            return $"<h2 style=\"font-size:16px;margin:28px 0 4px\">{title}</h2>" + (rows.Count == 0 ? "<p style=\"color:#555\">No big changes this week.</p>" : $"<table width=\"100%\" cellspacing=\"0\">{string.Concat(rows)}</table>");
        }

        var extra = "";
        var (up, down, tracked) = (0, 0, 0);
        foreach (var tracker in await ranks.List(ctx))
        {
            var latest = await ranks.Latest(ctx, new(tracker.Id));
            if (latest.Run?.LastCheckedAt is not { } at || DateTime.UtcNow - Schedule.Parse(at) > TimeSpan.FromDays(8)) continue;
            foreach (var r in latest.Rows.SelectMany(r => new[] { r.Desktop, r.Mobile }).Where(r => r.CheckedAt is not null))
            {
                tracked++;
                if (r.Position is not { } position) continue;
                if (position < (r.PreviousPosition ?? int.MaxValue)) up++; else if (position > r.PreviousPosition) down++;
            }
        }
        if (tracked > 0) extra += $"<h2 style=\"font-size:16px;margin:28px 0 4px\">Rank tracking</h2><p style=\"margin:0\">{up} up, {down} down, of {Count(tracked, "tracked ranking")}</p>";
        var audit = await db.Audits.AsNoTracking().Where(a => a.ProjectId == ctx.ProjectId && a.Status == "completed").OrderByDescending(a => a.StartedAt).FirstOrDefaultAsync();
        if (audit?.CompletedAt is { } done && DateTime.UtcNow - Schedule.Parse(done) < TimeSpan.FromDays(30))
        {
            var issues = await audits.IssueGroups(audit.Id);
            extra += $"<h2 style=\"font-size:16px;margin:28px 0 4px\">Site audit</h2><p style=\"margin:0\">{issues.Where(i => i.Severity == "critical").Sum(i => i.Count)} critical, {Count(issues.Where(i => i.Severity == "warning").Sum(i => i.Count), "warning")} ({Count(audit.PagesCrawled, "page")} crawled on {Schedule.Parse(done).ToString("MMM d", En)})</p>";
        }
        var work = await autopilot.WeekLines(ctx.ProjectId, monday);
        if (work.Length > 0) extra += $"<h2 style=\"font-size:16px;margin:28px 0 4px\">Autopilot</h2>{string.Concat(work.Select(l => $"<p style=\"margin:0\">{Html(l)}</p>"))}";
        var dates = $"{DateTime.Parse(week.Start, En).ToString("MMM d", En)} – {DateTime.Parse(week.End, En).ToString("MMM d, yyyy", En)}";
        var text = $"Clicks {now.Clicks.ToString("N0", En)} ({Percent(now.Clicks, old.Clicks).Text}), impressions {now.Impressions.ToString("N0", En)} ({Percent(now.Impressions, old.Impressions).Text}), average position {now.Position.ToString("F1", En)}." + (tracked > 0 ? $" Rank tracking: {up} up, {down} down." : "") + string.Concat(work.Select(l => "\n" + l));
        static string PagePath(string url) => Uri.TryCreate(url, UriKind.Absolute, out var u) ? u.PathAndQuery : url;
        return ($"{ctx.Project.Name}: your search week, {dates}", $"""
            <div style="font-family:system-ui,'Segoe UI',sans-serif;max-width:560px;margin:0 auto;padding:24px;color:#1a1a1a;font-size:15px;line-height:1.5">
            <h1 style="font-size:20px;margin:0">{Html(SearchSites.Name(site.Connection))}</h1><p style="margin:4px 0 20px;color:#555">{dates}, against the week before</p>
            <table width="100%" cellspacing="0">
            {Row("Clicks", now.Clicks.ToString("N0", En), Percent(now.Clicks, old.Clicks))}
            {Row("Impressions", now.Impressions.ToString("N0", En), Percent(now.Impressions, old.Impressions))}
            {Row("Click rate", (now.Ctr * 100).ToString("F1", En) + "%", old.Impressions == 0 ? ("New", 0) : Points((now.Ctr - old.Ctr) * 100, " pts"))}
            {Row("Average position", now.Position.ToString("F1", En), old.Position == 0 ? ("New", 0) : Points(old.Position - now.Position, ""))}
            </table>
            {Movers("Searches", reads[2], reads[3], k => k)}{Movers("Pages", reads[4], reads[5], PagePath)}{extra}
            <p style="margin:28px 0 0"><a href="{app}/p/{ctx.ProjectId}/search-performance?range=last_7_days">Open the full report</a></p>
            <p style="margin:28px 0 0;font-size:13px;color:#555">You get this because product emails are on. <a href="{app}/settings">Change that in settings</a>.</p></div>
            """, text);
    }
}
