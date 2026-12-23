using System.Diagnostics;
using System.Net;
using System.Net.Security;
using System.Net.Sockets;
using System.Security.Cryptography.X509Certificates;
using System.Text.RegularExpressions;
using Hangfire;
using Microsoft.EntityFrameworkCore;
using Seo.Api.Alerts;
using Seo.Api.Core;
using Seo.Api.Crawl;
using Seo.Api.Data;

namespace Seo.Api.Features;

/// <summary>Watches each switched-on website: up or down, how fast, certificate, domain and hidden-from-Google accidents.</summary>
public partial class SiteMonitor(SeoDb db, PublicWeb web, AlertWeb lookups, AlertSender alerts, IBackgroundJobClient jobs, IConfiguration config, ILogger<SiteMonitor> log)
{
    public const int KeepDays = 14;
    static readonly TimeSpan Time = TimeSpan.FromSeconds(15);

    public record Site(string ProjectId, string Domain, string State, int Failures, DateTime? Since, DateTime? CheckedAt, int? StatusCode, int? Ms, string? Message, bool Noindex, bool RobotsBlocked,
        DateTime? DailyAt, DateTime? SslExpires, int? SslWarned, DateTime? DomainExpires, bool DomainManual, int? DomainWarned);
    /// <param name="Robots">Null when robots.txt could not be read, so nothing changes.</param>
    public record Seen(bool Ok, int? Status, int? Ms, string? Message, bool? Noindex = null, bool? Robots = null);

    /// <summary>Two failures in a row make a site down, one success brings it back. A notice only when that changes.</summary>
    public static (string State, int Failures, string? Notice) Step(string state, int failures, bool ok) =>
        ok ? ("up", 0, state == "down" ? "up" : null)
        : failures + 1 >= 2 ? ("down", failures + 1, state == "down" ? null : "down")
        : (state, failures + 1, null);

    /// <summary>The warning due now: the tightest limit passed that was not yet warned about.</summary>
    public static (int? Warned, bool Warn) Due(int days, int[] limits, int? warned)
    {
        int? reached = limits.Where(l => days <= l).Cast<int?>().Min();
        return (reached, reached is not null && (warned is null || reached < warned));
    }

    /// <summary>The name a registry knows: example.com for www.example.com, example.com.bd for shop.example.com.bd.</summary>
    public static string Registrable(string host)
    {
        var parts = host.TrimEnd('.').Split('.');
        // shortcut: the usual second levels under country endings, not the public suffix list.
        var take = parts.Length > 2 && parts[^1].Length == 2 && parts[^2] is "com" or "co" or "net" or "org" or "gov" or "edu" or "ac" ? 3 : 2;
        return string.Join('.', parts.TakeLast(take));
    }

    [GeneratedRegex("""<meta\b[^>]*\bname\s*=\s*["']?(robots|googlebot)\b[^>]*>""", RegexOptions.IgnoreCase)] private static partial Regex RobotsMeta();
    [GeneratedRegex("<!--.*?-->", RegexOptions.Singleline)] private static partial Regex Comment();
    public static bool NoIndex(string html, string? header) => Hidden(header) || RobotsMeta().Matches(Comment().Replace(html, "")).Any(m => Hidden(m.Value));
    static bool Hidden(string? text) => text is not null && (text.Contains("noindex", StringComparison.OrdinalIgnoreCase) || Regex.IsMatch(text, @"\bnone\b", RegexOptions.IgnoreCase));

    static string Address(string domain) => domain.Contains("://") ? domain : "https://" + domain + "/";

    IQueryable<Site> Sites(string? projectId) => db.Database.SqlQuery<Site>($"""
        select m.project_id as "ProjectId", p.domain as "Domain", m.state as "State", m.failures as "Failures", m.since as "Since", m.checked_at as "CheckedAt", m.status_code as "StatusCode", m.ms as "Ms",
          m.message as "Message", m.noindex as "Noindex", m.robots_blocked as "RobotsBlocked", m.daily_at as "DailyAt", m.ssl_expires as "SslExpires", m.ssl_warned as "SslWarned",
          m.domain_expires as "DomainExpires", m.domain_manual as "DomainManual", m.domain_warned as "DomainWarned"
        from monitor_sites m join projects p on p.id = m.project_id where p.archived_at is null and p.domain is not null and p.domain <> '' and ({projectId}::text is null or m.project_id = {projectId})
        """);

    [Every("*/5 * * * *"), AutomaticRetry(Attempts = 0), DisableConcurrentExecution(10)]
    public async Task Run()
    {
        // Skips a site checked a moment ago, so two failures really are minutes apart.
        var due = (await Sites(null).ToListAsync()).Where(s => s.CheckedAt is not { } at || DateTime.UtcNow - at > TimeSpan.FromMinutes(4)).ToList();
        await Check(due);
        await db.Database.ExecuteSqlAsync($"delete from monitor_checks where at < now() - make_interval(days => {KeepDays})");
        await db.Database.ExecuteSqlAsync($"delete from monitor_events where at < now() - interval '90 days'");
    }

    /// <summary>The first check, right after switching on.</summary>
    [AutomaticRetry(Attempts = 0)]
    public async Task CheckNow(string projectId) => await Check((await Sites(projectId).ToListAsync()).Where(s => s.CheckedAt is null).ToList());

    async Task Check(List<Site> sites)
    {
        if (sites.Count == 0) return;
        using var slots = new SemaphoreSlim(8);
        var seen = await Task.WhenAll(sites.Select(async site =>
        {
            await slots.WaitAsync();
            try { return (Site: site, Seen: await Probe(Address(site.Domain))); }
            finally { slots.Release(); }
        }));
        // When everything fails, it may be this computer's internet: then nothing is known about the sites.
        if (seen.Any(s => !s.Seen.Ok) && !await Online()) { log.LogWarning("Site monitor: this server seems to be offline, so failures were not counted"); seen = seen.Where(s => s.Seen.Ok).ToArray(); }
        foreach (var (site, result) in seen)
        {
            try { await Save(site, result); }
            catch (Exception e) { log.LogError(e, "Site monitor failed for project {Project}", site.ProjectId); }
        }
    }

    async Task<bool> Online()
    {
        try { using var response = await web.Send(config["Monitor:ControlUrl"] ?? "https://example.com/", timeout: Time); return true; }
        catch (Exception e) when (e is HttpRequestException or OperationCanceledException or AppError) { return false; }
    }

    public async Task<Seen> Probe(string url)
    {
        var watch = Stopwatch.StartNew();
        try
        {
            if (await web.Follow(url, Time) is not { } followed) return new(false, null, null, "The home page redirects in a loop.");
            using var response = followed.Response;
            var ms = (int)watch.ElapsedMilliseconds;
            var status = (int)response.StatusCode;
            // A firewall turning robots away says nothing about visitors.
            if (status is 401 or 403 or 429) return new(true, status, ms, $"The site refused our automatic check ({status}), but it is answering.");
            if (status >= 400) return new(false, status, ms, $"The home page answers with error {status}.");
            var header = response.Headers.TryGetValues("X-Robots-Tag", out var values) ? string.Join(",", values) : null;
            var noindex = NoIndex(await PublicWeb.Text(response, 300_000), header);
            return new(true, status, ms, null, noindex, await Blocked(followed.Url));
        }
        catch (AppError) { return new(false, null, null, "The address is not on the public internet."); }
        catch (OperationCanceledException) { return new(false, null, null, "No answer within 15 seconds."); }
        catch (Exception e) when (e is HttpRequestException or IOException)
        {
            return new(false, null, null, e.InnerException is System.Security.Authentication.AuthenticationException ? "The security certificate is not valid." : "The site can't be reached.");
        }
    }

    async Task<bool?> Blocked(string page)
    {
        try
        {
            if (await web.Follow(new Uri(new Uri(page), "/robots.txt").AbsoluteUri, Time) is not { } followed) return null;
            using var response = followed.Response;
            if ((int)response.StatusCode >= 500) return null;
            return response.IsSuccessStatusCode && !new Robots(await PublicWeb.Text(response, 500_000)).Allows(new Uri(new Uri(page), "/").AbsoluteUri);
        }
        catch (Exception e) when (e is HttpRequestException or IOException or OperationCanceledException or AppError) { return null; }
    }

    async Task Save(Site site, Seen seen)
    {
        var (state, failures, notice) = Step(site.State, site.Failures, seen.Ok);
        var now = DateTime.UtcNow;
        var since = state != site.State ? now : site.Since;
        var noindex = seen.Noindex ?? site.Noindex;
        var robots = seen.Robots ?? site.RobotsBlocked;
        await db.Database.ExecuteSqlAsync($"insert into monitor_checks (project_id, ok, ms) values ({site.ProjectId}, {seen.Ok}, {seen.Ms})");
        await db.Database.ExecuteSqlAsync($"update monitor_sites set state = {state}, failures = {failures}, since = {since}, checked_at = {now}, status_code = {seen.Status}, ms = {seen.Ms}, message = {seen.Message}, noindex = {noindex}, robots_blocked = {robots} where project_id = {site.ProjectId}");
        var host = new Uri(Address(site.Domain)).Host;
        if (notice == "down") await Notice(site.ProjectId, $"{host} is down", $"Two checks in a row failed. {seen.Message}");
        if (notice == "up") await Notice(site.ProjectId, $"{host} is back up", site.Since is { } down ? $"It was down for about {Math.Max(1, (int)(now - down).TotalMinutes)} minutes." : "It answers again.");
        if (noindex != site.Noindex) await Notice(site.ProjectId, noindex ? $"{host} asks Google to hide its home page" : $"{host} can be shown in Google again", noindex ? "The home page now says \"noindex\". If you did not mean that, remove it soon or the page drops out of search results." : "The \"noindex\" on the home page is gone.");
        if (robots != site.RobotsBlocked) await Notice(site.ProjectId, robots ? $"{host} blocks search engines" : $"{host} no longer blocks search engines", robots ? "robots.txt now says \"Disallow: /\", which tells search engines not to read any page." : "robots.txt allows search engines again.");
        if (site.DailyAt is null || now - site.DailyAt > TimeSpan.FromHours(23)) await Daily(site, host);
    }

    async Task Daily(Site site, string host)
    {
        var url = new Uri(Address(site.Domain));
        var (ssl, problem) = url.Scheme == "https" ? await Certificate(url.Host, url.Port) : (null, null);
        var domain = site.DomainManual || url.HostNameType != UriHostNameType.Dns || !url.Host.Contains('.') ? site.DomainExpires : await Expiry(Registrable(url.Host)) ?? site.DomainExpires;
        int? sslWarned = site.SslWarned, domainWarned = site.DomainWarned;
        if (ssl is { } s)
        {
            (sslWarned, var warn) = Due((int)Math.Floor((s - DateTime.UtcNow).TotalDays), [21, 7, 1], site.SslWarned);
            if (warn) await Notice(site.ProjectId, $"{host}: the security certificate ends soon", $"It ends on {s:d MMMM yyyy}. Ask your hosting company to renew it{(problem is null ? "" : ". " + problem)}.");
        }
        if (domain is { } d)
        {
            (domainWarned, var warn) = Due((int)Math.Floor((d - DateTime.UtcNow).TotalDays), [30, 14, 3], site.DomainWarned);
            if (warn) await Notice(site.ProjectId, $"{host}: the domain name ends soon", $"It ends on {d:d MMMM yyyy}. Renew it where you bought it, or the website and email stop working.");
        }
        await db.Database.ExecuteSqlAsync($"update monitor_sites set daily_at = now(), ssl_expires = {ssl}, ssl_warned = {sslWarned}, domain_expires = {domain}, domain_warned = {domainWarned} where project_id = {site.ProjectId}");
    }

    /// <summary>Reads the certificate and sends nothing, so an invalid one is accepted here in order to look at it.</summary>
    async Task<(DateTime?, string?)> Certificate(string host, int port)
    {
        try
        {
            using var limit = new CancellationTokenSource(Time);
            var addresses = (await Dns.GetHostAddressesAsync(host, limit.Token)).Where(a => web.AllowsPrivate || PublicWeb.IsPublic(a)).ToArray();
            if (addresses.Length == 0) return (null, null);
            using var client = new TcpClient(addresses[0].AddressFamily);
            await client.ConnectAsync(addresses[0], port, limit.Token);
            DateTime? ends = null;
            var problem = SslPolicyErrors.None;
            await using var stream = new SslStream(client.GetStream(), false, (_, certificate, _, errors) =>
            {
                if (certificate is X509Certificate2 c) ends = c.NotAfter.ToUniversalTime();
                problem = errors;
                return true;
            });
            await stream.AuthenticateAsClientAsync(new SslClientAuthenticationOptions { TargetHost = host }, limit.Token);
            return (ends, problem == SslPolicyErrors.None ? null : "Browsers also report a problem with it");
        }
        catch (Exception e) when (e is SocketException or IOException or OperationCanceledException or System.Security.Authentication.AuthenticationException) { return (null, null); }
    }

    /// <summary>From the public registry records (RDAP). Null for endings that publish none, such as .bd.</summary>
    public async Task<DateTime?> Expiry(string domain)
    {
        try
        {
            using var limit = new CancellationTokenSource(Time);
            var response = await lookups.Get($"https://rdap.org/domain/{Uri.EscapeDataString(domain)}", limit.Token);
            // rdap.org points to the registry that holds the record.
            if ((int)response.StatusCode is >= 300 and < 400 && response.Headers.Location is { Scheme: "https" } next) response = await lookups.Get(next.AbsoluteUri, limit.Token);
            using var _ = response;
            if (!response.IsSuccessStatusCode) return null;
            var events = (await AlertWeb.Json(response, limit.Token))?["events"] as System.Text.Json.Nodes.JsonArray;
            var date = events?.FirstOrDefault(e => e?["eventAction"]?.ToString() == "expiration")?["eventDate"]?.ToString();
            return DateTimeOffset.TryParse(date, System.Globalization.CultureInfo.InvariantCulture, out var at) ? at.UtcDateTime : null;
        }
        catch (Exception e) when (e is HttpRequestException or OperationCanceledException) { return null; }
    }

    async Task Notice(string projectId, string title, string text)
    {
        await db.Database.ExecuteSqlAsync($"insert into monitor_events (project_id, text) values ({projectId}, {title + ". " + text})");
        await alerts.Raise(projectId, new("monitor", title, text, alerts.Link($"/p/{projectId}/monitor")));
    }

    public record Point(DateTime At, bool Ok, int? Ms);
    public record Past(DateTime At, string Text);
    public record GetInput(int Hours = 24);
    public record ExpiryInput(DateOnly? Date);

    [Rpc("monitor/get")]
    public async Task<object> Get(Ctx ctx, GetInput input)
    {
        var site = (await Sites(ctx.ProjectId).ToListAsync()).FirstOrDefault();
        if (site is null) return new { ctx.Project.Domain, On = false };
        var hours = Math.Clamp(input.Hours, 1, KeepDays * 24);
        // Longer ranges are averaged so the chart stays light.
        var bucket = Math.Max(5, hours * 60 / 288) * 60;
        var points = await db.Database.SqlQuery<Point>($"""
            select to_timestamp(floor(extract(epoch from at) / {bucket}) * {bucket}) as "At", bool_and(ok) as "Ok", round(avg(ms) filter (where ok))::int as "Ms"
            from monitor_checks where project_id = {ctx.ProjectId} and at > now() - make_interval(hours => {hours}) group by 1 order by 1
            """).ToListAsync();
        var share = await db.Database.SqlQuery<double?>($"select (avg(ok::int) * 100)::float8 as \"Value\" from monitor_checks where project_id = {ctx.ProjectId} and at > now() - make_interval(hours => {hours})").ToListAsync();
        var events = await db.Database.SqlQuery<Past>($"select at as \"At\", text as \"Text\" from monitor_events where project_id = {ctx.ProjectId} order by id desc limit 20").ToListAsync();
        return new
        {
            ctx.Project.Domain, On = true, site.State, site.Since, site.CheckedAt, site.StatusCode, site.Ms, site.Message, site.Noindex, site.RobotsBlocked,
            site.SslExpires, site.DomainExpires, site.DomainManual, Uptime = share.FirstOrDefault(), Points = points, Events = events,
        };
    }

    [Rpc("monitor/start")]
    public async Task Start(Ctx ctx)
    {
        if (string.IsNullOrEmpty(ctx.Project.Domain)) throw AppError.Invalid("Add this project's website first.");
        await db.Database.ExecuteSqlAsync($"insert into monitor_sites (project_id) values ({ctx.ProjectId}) on conflict do nothing");
        jobs.Enqueue<SiteMonitor>(m => m.CheckNow(ctx.ProjectId));
    }

    /// <summary>Switching off also removes the history.</summary>
    [Rpc("monitor/stop")]
    public Task Stop(Ctx ctx) => db.Database.ExecuteSqlAsync($"delete from monitor_sites where project_id = {ctx.ProjectId}");

    /// <summary>For endings with no public record. No date goes back to looking it up.</summary>
    [Rpc("monitor/setDomainExpiry")]
    public Task SetDomainExpiry(Ctx ctx, ExpiryInput input)
    {
        var date = input.Date?.ToDateTime(TimeOnly.MinValue, DateTimeKind.Utc);
        return db.Database.ExecuteSqlAsync($"update monitor_sites set domain_expires = {date}, domain_manual = {date != null}, domain_warned = null, daily_at = null where project_id = {ctx.ProjectId}");
    }
}
