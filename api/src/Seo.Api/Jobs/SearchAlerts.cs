using Microsoft.EntityFrameworkCore;
using Seo.Api.Core;
using Seo.Api.Data;
using Seo.Api.Data.Entities;
using Seo.Api.Providers;

namespace Seo.Api.Jobs;

/// <summary>Compares each site's search clicks week over week and leaves a notice behind the bell.</summary>
public class SearchAlerts(SeoDb db, SearchConsole console, Alerts.AlertSender alerts, ILogger<SearchAlerts> log)
{
    const int CatchUpDays = 3;
    public record Checkpoint(string EndDate, string Decline, string? LastWin);
    public record Event(string Kind, int Clicks, int PreviousClicks, string EndDate);

    /// <summary>
    /// A drop is announced on its second day in a row, once until it recovers for two days.
    /// A win must also beat the two weeks before, and comes at most every 28 days.
    /// </summary>
    public static (Checkpoint Next, Event? Notice)? Compare(IReadOnlyDictionary<string, double> clicksByDay, string end, Checkpoint? before)
    {
        double? Week(int offset)
        {
            var total = 0d;
            for (var i = offset; i < offset + 7; i++) { if (!clicksByDay.TryGetValue(SearchConsole.Shift(end, -i), out var clicks)) return null; total += clicks; }
            return total;
        }
        if (Week(0) is not { } now || Week(7) is not { } last) return null;
        var delta = now - last;
        var big = last >= 50 && Math.Abs(delta) >= Math.Max(25, last / 4);
        var follows = before?.EndDate == SearchConsole.Shift(end, -1);
        var active = before?.Decline is "active" or "recovering";
        var (decline, win, kind) = ("watching", before?.LastWin, (string?)null);
        if (big && delta < 0)
        {
            if (active) decline = "active";
            else if (follows && before!.Decline == "pending") (decline, kind) = ("active", "decline");
            else decline = "pending";
        }
        else
        {
            if (active && !(follows && before!.Decline == "recovering")) decline = "recovering";
            if (big && (win is null || win.CompareTo(SearchConsole.Shift(end, -28)) <= 0) && Week(14) is { } third && Week(21) is { } fourth && now > Math.Max(third, fourth)) (kind, win) = ("win", end);
        }
        return (new(end, decline, win), kind is null ? null : new(kind, (int)now, (int)last, end));
    }

    /// <summary>Daily, just after midnight Pacific, when Search Console closes another day.</summary>
    public async Task Run()
    {
        var end = SearchConsole.Shift(ReportDates.Today("America/Los_Angeles"), -SearchConsole.LagDays);
        var connections = await db.GscConnections.Include(c => c.SearchNotificationState).Where(c => c.Project.ArchivedAt == null && (c.SearchNotificationState == null || c.SearchNotificationState.EndDate.CompareTo(end) < 0)).ToListAsync();
        // Properties for social profiles have no website clicks.
        foreach (var connection in connections.Where(c => !c.SiteUrl.StartsWith("sc-creator-profile:")))
        {
            try { await Check(connection, end); }
            catch (SearchConsoleError e) when (e.LostAccess) { }
            catch (SearchConsoleError e) when (e.Code == "RATE_LIMITED") { log.LogWarning("Search Console limit reached; the rest is checked tomorrow"); return; }
            catch (AppError e) { log.LogWarning(e, "Search check failed for connection {Id}", connection.Id); }
        }
    }

    async Task Check(GscConnection connection, string end)
    {
        var saved = connection.SearchNotificationState;
        var earliest = SearchConsole.Shift(end, -CatchUpDays);
        var first = saved?.EndDate.CompareTo(earliest) >= 0 ? SearchConsole.Shift(saved.EndDate, 1) : earliest;
        var rows = await console.Query(await console.Open(connection.ProjectId), new(SearchConsole.Shift(first, -27), end, ["date"], RowLimit: 28 + CatchUpDays, DataState: "final"));
        var clicks = rows.Where(r => r.Key is not null).ToDictionary(r => r.Key!, r => r.Clicks);
        var state = saved is null ? null : new Checkpoint(saved.EndDate, saved.Decline, saved.LastWin);
        var changed = false;
        var notices = new List<Event>();
        // A first check only looks at the newest day that has data; later ones walk forward through missed days.
        var days = Enumerable.Range(0, (DateTime.Parse(end) - DateTime.Parse(first)).Days + 1).Select(i => SearchConsole.Shift(first, i));
        foreach (var day in saved is null ? days.Reverse() : days)
        {
            if (Compare(clicks, day, state) is not { } result) continue;
            (state, changed) = (result.Next, true);
            if (result.Notice is { } n)
            {
                notices.Add(n);
                db.Notifications.Add(new() { Id = Guid.NewGuid().ToString(), Kind = n.Kind, ProjectId = connection.ProjectId, ConnectionId = connection.Id, EndDate = n.EndDate, Clicks = n.Clicks, PreviousClicks = n.PreviousClicks, CreatedAt = Clock.NowIso() });
            }
            if (saved is null) break;
        }
        if (!changed) return;
        if (saved is null) db.Add(saved = new() { ConnectionId = connection.Id });
        (saved.EndDate, saved.Decline, saved.LastWin) = (state!.EndDate, state.Decline, state.LastWin);
        await db.SaveChangesAsync();
        foreach (var n in notices)
            await alerts.Raise(connection.ProjectId, new("search", n.Kind == "decline" ? "Google clicks dropped" : "Google clicks are up", $"{n.Clicks} clicks in the week to {n.EndDate}, {n.PreviousClicks} the week before.", alerts.Link($"/p/{connection.ProjectId}/search-performance")));
    }
}
