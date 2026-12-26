using Hangfire;
using Microsoft.EntityFrameworkCore;
using Seo.Api.Auth;
using Seo.Api.Core;
using Seo.Api.Data;
using Seo.Api.Integrations;

namespace Seo.Api.Alerts;

/// <summary>Sends alerts to the channels switched on for a project, in the background, and keeps a log of it.</summary>
[Service]
public class AlertSender(SeoDb db, IServiceProvider services, IBackgroundJobClient jobs, CallerService callers, IConfiguration config, ILogger<AlertSender> log)
{
    public static readonly string[] Kinds = ["monitor", "audit", "search", "weekly", "autopilot"];

    public IChannel[] Channels => new[] { typeof(EmailSending), typeof(Telegram), typeof(Discord), typeof(Slack), typeof(Ntfy) }
        .Select(t => (IChannel)ActivatorUtilities.CreateInstance(services, t)).ToArray();

    public record Route(string Channel, string UserId, string Kinds);
    record Entry(string ProjectId, string Channel, string Kind, string Title, string Body, string? Url);

    public Task<List<Route>> Routes(string projectId) => db.Database.SqlQuery<Route>($"select channel as \"Channel\", user_id as \"UserId\", kinds as \"Kinds\" from alert_routes where project_id = {projectId}").ToListAsync();

    /// <summary>A link into this app, or null when the app has no address a phone could open.</summary>
    public string? Link(string path) => Uri.TryCreate(config["PublicUrl"], UriKind.Absolute, out var app) && !app.IsLoopback ? config["PublicUrl"]!.TrimEnd('/') + path : null;

    /// <summary>Queues the alert. Never throws: the job that found something must finish whatever happens here.</summary>
    public async Task Raise(string projectId, Alert alert)
    {
        try
        {
            var routes = (await Routes(projectId)).Where(r => r.Kinds.Split(',').Contains(alert.Kind)).ToList();
            if (routes.Count == 0) return;
            var project = await db.Projects.Where(p => p.Id == projectId).Select(p => new { p.Name, p.OrganizationId }).FirstOrDefaultAsync();
            if (project is null) return;
            Providers.CostScope.Current = Providers.CostScope.For(project.OrganizationId);
            var connected = Channels.Where(c => c.Connected).Select(c => c.Channel).ToHashSet();
            foreach (var route in routes.Where(r => connected.Contains(r.Channel)))
                await Queue(projectId, route.Channel, route.UserId, alert with { Title = $"{project.Name}: {alert.Title}" });
        }
        catch (Exception e) { log.LogError(e, "Alert for project {Project} could not be queued", projectId); }
    }

    public async Task Queue(string projectId, string channel, string userId, Alert alert)
    {
        var id = await Add(projectId, channel, alert, "waiting", null);
        jobs.Enqueue<AlertSender>(s => s.Deliver(id, userId));
    }

    public async Task<long> Add(string projectId, string channel, Alert alert, string status, string? error) =>
        (await db.Database.SqlQuery<long>($"insert into alert_log (project_id, channel, kind, title, body, url, status, error) values ({projectId}, {channel}, {alert.Kind}, {alert.Title}, {alert.Text}, {alert.Url}, {status}, {error}) returning id as \"Value\"").ToListAsync())[0];

    [AutomaticRetry(Attempts = 3, DelaysInSeconds = [30, 300, 1800], OnAttemptsExceeded = AttemptsExceededAction.Delete)]
    public async Task Deliver(long id, string userId)
    {
        var entry = (await db.Database.SqlQuery<Entry>($"select project_id as \"ProjectId\", channel as \"Channel\", kind as \"Kind\", title as \"Title\", body as \"Body\", url as \"Url\" from alert_log where id = {id} and status <> 'sent'").ToListAsync()).FirstOrDefault();
        if (entry is null) return;
        // The chats of the team whose project this is, never another's.
        var organization = await db.Projects.Where(p => p.Id == entry.ProjectId).Select(p => p.OrganizationId).FirstAsync();
        Providers.CostScope.Current = Providers.CostScope.For(organization);
        var channel = Channels.FirstOrDefault(c => c.Channel == entry.Channel);
        // Switched off or disconnected since it was raised.
        if (channel is not { Connected: true } || !(await Routes(entry.ProjectId)).Any(r => r.Channel == entry.Channel && r.UserId == userId)) { await Mark(id, "skipped", null); return; }
        string? email = null;
        if (entry.Channel == "email")
        {
            // Someone who has since lost access to the project gets nothing more.
            email = await db.Users.Where(u => u.Id == userId).Select(u => u.Email).FirstOrDefaultAsync();
            if (email is null || await callers.RoleIn(userId, organization) is not { } role || await callers.AccessibleProject(new Ctx(userId, email, organization, role), entry.ProjectId) is null) { await Mark(id, "skipped", null); return; }
        }
        var error = await Try(channel, new(entry.Kind, entry.Title, entry.Body, entry.Url), email);
        await Mark(id, error is null ? "sent" : "failed", error);
        // Thrown so Hangfire tries again later.
        if (error is not null) throw new ChannelError(error);
    }

    /// <summary>Null when it was sent, otherwise why not, in plain words.</summary>
    public async Task<string?> Try(IChannel channel, Alert alert, string? email)
    {
        using var limit = new CancellationTokenSource(TimeSpan.FromSeconds(30));
        try { await channel.Send(alert, email, limit.Token); return null; }
        catch (ChannelError e) { return e.Message; }
        catch (Exception e)
        {
            // Only the type: a message could repeat the address.
            log.LogWarning("Sending to {Channel} failed: {Error}", channel.Channel, e.GetType().Name);
            return $"Couldn't reach {channel.Label}.";
        }
    }

    Task Mark(long id, string status, string? error) => db.Database.ExecuteSqlAsync($"update alert_log set status = {status}, error = {error} where id = {id}");

    [Every("41 3 * * *")]
    public Task DeleteOld() => db.Database.ExecuteSqlAsync($"delete from alert_log where created_at < now() - interval '30 days'");
}
