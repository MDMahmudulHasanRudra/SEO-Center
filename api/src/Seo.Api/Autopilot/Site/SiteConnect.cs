using System.ComponentModel.DataAnnotations;
using System.Security.Cryptography;
using System.Text;
using System.Text.Json.Nodes;
using System.Text.RegularExpressions;
using Microsoft.EntityFrameworkCore;
using Seo.Api.Auth;
using Seo.Api.Core;
using Seo.Api.Crawl;
using Seo.Api.Data;
using Seo.Api.Providers;

namespace Seo.Api.Autopilot;

/// <summary>Connecting a website (functions "site/*"), and WordPress's way back after "Approve".</summary>
public partial class SiteConnect(SeoDb db, PublicWeb web, Secrets secrets, AutopilotState state, SiteWriter writer, AppAddress address, CallerService callers, IHttpClientFactory http, ILogger<SiteConnect> log)
{
    const string AppId = "6f9b6a2e-4c1d-4f55-9b0e-2a7c5d1e8b34";
    const string Test = "SEO Center connection test (safe to delete)";

    public record StartInput([MaxLength(300)] string? Url);
    public record PasswordInput([Required, MaxLength(300)] string Url, [Required, MaxLength(100)] string Username, [Required, MaxLength(100)] string Password);
    public record GitHubInput([Required, MaxLength(200)] string Repository, [Required, MaxLength(300)] string Token, [MaxLength(200)] string? Folder);
    public record Answer(bool Ok, string Message, string? ApproveUrl = null);
    public record Status(string? Kind, string? Url, string? Username, bool Ok, string? Message, DateTime? CheckedAt, string? Plugin, string? Repository, string? Folder, string? Domain);

    /// <summary>A WordPress site as found: where to sign in and what it has.</summary>
    record Site(string Url, string Root, string? Plugin, string? Approve);

    static string Link(string projectId) => $"/p/{projectId}/growth/website";

    [Rpc("site/get")]
    public async Task<Status> Get(Ctx ctx)
    {
        var conn = await writer.Connection(ctx.ProjectId);
        var problem = (await db.Database.SqlQuery<string>($"""
            select text as "Value" from autopilot_log where project_id = {ctx.ProjectId} and kind = 'site-connection' and needs and answered_at is null limit 1
            """).ToListAsync()).FirstOrDefault();
        return new(conn?.Kind, conn?.Url, conn?.Username, conn is not null && conn.Ok && problem is null, problem, conn?.CheckedAt, conn?.Info.Plugin, conn?.Info.Repo, conn?.Info.Folder, ctx.Project.Domain);
    }

    /// <summary>Looks at the website and gives the address of WordPress's own approve page. Nothing to type there but the usual sign-in.</summary>
    [Rpc("site/wordpressStart")]
    public async Task<Answer> Start(Ctx ctx, StartInput input, CancellationToken stop)
    {
        ctx.Require(Permissions.ManageIntegrations);
        Site site;
        try { site = await Detect(ctx.Project.Domain, input.Url, stop); }
        catch (SiteProblem e) { return new(false, e.Message); }
        if (site.Approve is null) return new(false, WordPressClient.Disabled);
        var query = "app_name=SEO%20Center&app_id=" + AppId;
        var home = await address.For(ctx.UserId);
        // WordPress only sends people back to a secure address; without one the password is shown to copy.
        var back = home is not null && (home.StartsWith("https://") || web.AllowsPrivate);
        if (back)
        {
            var token = Convert.ToHexStringLower(RandomNumberGenerator.GetBytes(32));
            await db.Database.ExecuteSqlAsync($"delete from site_connect_states where expires_at < now() or (project_id = {ctx.ProjectId} and user_id = {ctx.UserId})");
            await db.Database.ExecuteSqlAsync($"insert into site_connect_states (state_hash, project_id, user_id, url, expires_at) values ({Hash(token)}, {ctx.ProjectId}, {ctx.UserId}, {site.Url}, now() + interval '30 minutes')");
            var to = $"{home}/connect/wordpress?state={token}";
            query += $"&success_url={Uri.EscapeDataString(to)}&reject_url={Uri.EscapeDataString(to + "&rejected=1")}";
        }
        return new(true, back ? "Press \"Yes, I approve\" on the page that opens." : "Approve on the page that opens, then copy the password it shows and paste it here.",
            site.Approve + (site.Approve.Contains('?') ? "&" : "?") + query);
    }

    [Rpc("site/wordpressPassword")]
    public async Task<Answer> Password(Ctx ctx, PasswordInput input, CancellationToken stop)
    {
        ctx.Require(Permissions.ManageIntegrations);
        try { return await Connect(ctx.ProjectId, await Detect(ctx.Project.Domain, input.Url, stop), input.Username.Trim(), input.Password.Replace(" ", ""), stop); }
        catch (SiteProblem e) { return new(false, e.Message); }
    }

    [GeneratedRegex(@"\A(?:https://github\.com/)?([A-Za-z0-9_.-]+/[A-Za-z0-9_.-]+?)(?:\.git)?/?\z")] private static partial Regex Repository();

    [Rpc("site/github")]
    public async Task<Answer> GitHub(Ctx ctx, GitHubInput input)
    {
        ctx.Require(Permissions.ManageIntegrations);
        if (Repository().Match(input.Repository.Trim()) is not { Success: true } match || match.Groups[1].Value.Contains("..")) return new(false, "Write the repository as owner/name.");
        var folder = (input.Folder ?? "").Trim().Trim('/');
        if (folder.Contains("..") || folder.Contains('\\')) return new(false, "The folder name is not right.");
        if (ctx.Project.Domain is not { Length: > 0 } domain) return new(false, "Add this project's website first.");
        var repo = match.Groups[1].Value;
        try
        {
            var branch = await new GitHubSite(http.CreateClient("github"), repo, "main", input.Token.Trim()).Check();
            await Save(ctx.ProjectId, "github", domain.Contains("://") ? domain : "https://" + domain + "/", repo, input.Token.Trim(), new(Repo: repo, Branch: branch, Folder: folder));
        }
        catch (SiteProblem e) { return new(false, e.Message); }
        return new(true, "GitHub is connected. Changes will arrive as pull requests for you to merge.");
    }

    [Rpc("site/paste")]
    public async Task<Answer> UsePaste(Ctx ctx)
    {
        ctx.Require(Permissions.ManageIntegrations);
        if (ctx.Project.Domain is not { Length: > 0 } domain) return new(false, "Add this project's website first.");
        await Save(ctx.ProjectId, "paste", domain.Contains("://") ? domain : "https://" + domain + "/", null, null, new());
        return new(true, "Done. Each change comes as a text for you to paste, and we check that it is live.");
    }

    [Rpc("site/check")]
    public async Task<Answer> Check(Ctx ctx, CancellationToken stop)
    {
        ctx.Require(Permissions.ManageIntegrations);
        return await writer.Connection(ctx.ProjectId) is { } conn ? await Recheck(conn, stop) : new(false, "Nothing is connected yet.");
    }

    [Rpc("site/disconnect")]
    public async Task<Answer> Disconnect(Ctx ctx, CancellationToken stop)
    {
        ctx.Require(Permissions.ManageIntegrations);
        var message = "Disconnected.";
        if (await writer.Connection(ctx.ProjectId) is { Kind: "wordpress" } conn)
        {
            // Takes the application password out of WordPress too, so the copy here can't be the only thing that goes.
            var removed = secrets.Open(conn.Secret) is { } password && conn.Info.Uuid is { } uuid
                && (await new WordPressClient(web, conn.Info.Root!, conn.Username!, password).Send(HttpMethod.Delete, "wp/v2/users/me/application-passwords/" + Uri.EscapeDataString(uuid), stop: stop)).Ok;
            if (!removed) message = "Disconnected. Also remove \"SEO Center\" under your WordPress profile, Application Passwords.";
        }
        await db.Database.ExecuteSqlAsync($"delete from site_connections where project_id = {ctx.ProjectId}");
        await state.Answered(ctx.ProjectId, "site-connection");
        await state.Log(ctx.ProjectId, Half.Seo, "site", "The website was disconnected.", Link(ctx.ProjectId));
        return new(true, message);
    }

    /// <summary>Tries the saved sign-in again and says in words what is wrong.</summary>
    public async Task<Answer> Recheck(SiteConnection conn, CancellationToken stop)
    {
        var problem = (string?)null;
        try
        {
            if (conn.Kind == "wordpress")
            {
                var password = secrets.Open(conn.Secret) ?? throw new SiteProblem("The saved password can't be read. Connect the website again.");
                var me = await new WordPressClient(web, conn.Info.Root!, conn.Username!, password).Send(HttpMethod.Get, "wp/v2/users/me?context=edit", stop: stop);
                if (!me.Ok) problem = WordPressClient.Explain(me);
            }
            else if (conn.Kind == "github")
                await new GitHubSite(http.CreateClient("github"), conn.Info.Repo!, conn.Info.Branch!, secrets.Open(conn.Secret) ?? throw new SiteProblem("The saved key can't be read. Connect GitHub again.")).Check();
        }
        catch (SiteProblem e) { problem = e.Message; }
        await db.Database.ExecuteSqlAsync($"update site_connections set ok = {problem is null}, message = {problem}, checked_at = now() where project_id = {conn.ProjectId}");
        if (problem is null) await state.Answered(conn.ProjectId, "site-connection");
        else await state.Need(conn.ProjectId, Half.Seo, "site-connection", "Your website can't be changed right now. " + problem, Link(conn.ProjectId));
        return new(problem is null, problem ?? "The connection works.");
    }

    async Task Save(string projectId, string kind, string url, string? username, string? secret, SiteInfo info)
    {
        await db.Database.ExecuteSqlAsync($"""
            insert into site_connections (project_id, kind, url, username, secret, info, ok, checked_at)
            values ({projectId}, {kind}, {url}, {username}, {(secret is null ? null : secrets.Seal(secret))}, {Json.Write(info)}::jsonb, true, now())
            on conflict (project_id) do update set kind = excluded.kind, url = excluded.url, username = excluded.username, secret = excluded.secret, info = excluded.info, ok = true, message = null, checked_at = now()
            """);
        await state.Answered(projectId, "site-connection");
        await state.Log(projectId, Half.Seo, "site", kind == "paste" ? "Website changes will be given to you to paste." : $"Connected your website through {(kind == "wordpress" ? "WordPress" : "GitHub")}.", Link(projectId));
    }

    [GeneratedRegex("""<link[^>]+rel=['"]https://api\.w\.org/['"][^>]*>""", RegexOptions.IgnoreCase)] private static partial Regex ApiLink();
    [GeneratedRegex("""href=['"]([^'"]+)""", RegexOptions.IgnoreCase)] private static partial Regex Href();

    /// <summary>Finds WordPress's own address for programs, and names what stands in the way.</summary>
    async Task<Site> Detect(string? domain, string? typed, CancellationToken stop)
    {
        var wanted = string.IsNullOrWhiteSpace(typed) ? domain : typed;
        if (string.IsNullOrWhiteSpace(wanted)) throw new SiteProblem("Type your website's address.");
        string url;
        try { url = await web.StartUrl(wanted); }
        catch (AppError e) { throw new SiteProblem(e.Message == e.Code ? "This address can't be used." : e.Message); }
        var asked = new Uri(url);
        // The website of this project, not any site somebody types.
        var own = SiteText.Host((domain ?? "").Split("://")[^1].Split('/')[0].Split(':')[0]);
        if (own != "" && SiteText.Host(asked.Host) != own && !SiteText.Host(asked.Host).EndsWith("." + own)) throw new SiteProblem($"That is a different website from this project's ({own}).");
        const string Insecure = "Your website is not using https, so a password can't be sent to it safely. Turn https on at your host, or use copy and paste.";
        if (asked.Scheme != "https" && !web.AllowsPrivate)
        {
            if (typed?.StartsWith("http://", StringComparison.OrdinalIgnoreCase) != true) url = "https://" + asked.Authority + asked.PathAndQuery;
            else throw new SiteProblem(Insecure);
        }
        string html; Uri home; string? header;
        try
        {
            var got = await web.Follow(url, TimeSpan.FromSeconds(15)) ?? throw new SiteProblem("Your website redirects in a circle.");
            using var response = got.Response;
            home = new Uri(got.Url);
            header = response.Headers.TryGetValues("Link", out var links) ? string.Join(",", links) : null;
            if (!response.IsSuccessStatusCode) throw new SiteProblem((int)response.StatusCode is 403 or 406 or 429 or 503 ? WordPressClient.Blocked : "Your website answers with an error right now.");
            html = await PublicWeb.Text(response, 2_000_000);
        }
        catch (Exception e) when (e is HttpRequestException or OperationCanceledException or IOException) { throw new SiteProblem("We couldn't reach your website. Check the address, or use copy and paste."); }
        if (home.Scheme != "https" && !web.AllowsPrivate) throw new SiteProblem(Insecure);
        if (SiteText.Host(home.Host) != SiteText.Host(asked.Host)) throw new SiteProblem($"Your website sends visitors to {home.Host}. Type that address.");
        var named = header is not null && Regex.Match(header, """<([^>]+)>;\s*rel="https://api\.w\.org/" """.Trim()) is { Success: true } m ? m.Groups[1].Value
            : Href().Match(ApiLink().Match(html).Value) is { Success: true } h ? System.Net.WebUtility.HtmlDecode(h.Groups[1].Value) : null;
        var siteUrl = home.GetLeftPart(UriPartial.Path);
        var root = named ?? new Uri(new Uri(siteUrl.TrimEnd('/') + "/"), "wp-json/").AbsoluteUri;
        // The password goes to this host only, however the page names it.
        if (!Uri.TryCreate(root, UriKind.Absolute, out var api) || SiteText.Host(api.Host) != SiteText.Host(home.Host) || api.Port != home.Port || api.Scheme != home.Scheme)
            throw new SiteProblem("Your website names another address for signing in, so we did not use it.");
        var info = await new WordPressClient(web, root, "", "").Send(HttpMethod.Get, "", stop: stop);
        if (!info.Ok || info.Body!["namespaces"] is not JsonArray namespaces)
            throw new SiteProblem(named is null && !html.Contains("/wp-content/") ? "This doesn't look like a WordPress website. Use copy and paste, or GitHub." : WordPressClient.Blocked);
        var spaces = namespaces.Select(n => n?.ToString() ?? "").ToHashSet();
        var plugin = spaces.Contains("yoast/v1") ? WordPressClient.Yoast : spaces.Contains("rankmath/v1") ? WordPressClient.RankMath : spaces.Contains("aioseo/v1") ? WordPressClient.Aioseo : null;
        var approve = (info.Body["authentication"] as JsonObject)?["application-passwords"]?["endpoints"]?["authorization"]?.ToString();
        // The owner is sent to this address, so it must be the site's own.
        if (approve is not null && (!Uri.TryCreate(approve, UriKind.Absolute, out var a) || SiteText.Host(a.Host) != SiteText.Host(home.Host) || a.Scheme != home.Scheme)) approve = null;
        return new(siteUrl, root, plugin, approve);
    }

    /// <summary>Signs in, checks the rights with a draft that goes straight to the bin, then keeps the password sealed.</summary>
    async Task<Answer> Connect(string projectId, Site site, string username, string password, CancellationToken stop)
    {
        var client = new WordPressClient(web, site.Root, username, password);
        var me = await client.Send(HttpMethod.Get, "wp/v2/users/me?context=edit", stop: stop);
        if (!me.Ok) return new(false, WordPressClient.Explain(me));
        bool May(string right) => me.Body!["capabilities"]?[right]?.GetValue<bool>() == true;
        if (!(May("edit_published_posts") && May("edit_published_pages") && May("upload_files")))
            return new(false, "This WordPress user can't edit published pages. Connect with an Editor or Administrator.");
        var made = await client.Send(HttpMethod.Post, "wp/v2/posts", new { title = Test, status = "draft" }, stop);
        if (!made.Ok) return new(false, "Signed in, but writing did not work. " + WordPressClient.Explain(made));
        await client.Send(HttpMethod.Delete, "wp/v2/posts/" + made.Body!["id"], stop: stop);
        var used = await client.Send(HttpMethod.Get, "wp/v2/users/me/application-passwords/introspect", stop: stop);
        await Save(projectId, "wordpress", site.Url, username, password, new(site.Root, site.Plugin, used.Ok ? used.Body!["uuid"]?.ToString() : null, May("unfiltered_html")));
        return new(true, site.Plugin is null ? "Connected. Your WordPress has no SEO plugin, so titles and descriptions come as text to paste. The free Yoast SEO plugin lets us set them." : "Your website is connected.");
    }

    static string Hash(string token) => Convert.ToHexStringLower(SHA256.HashData(Encoding.UTF8.GetBytes(token)));

    record Ticket(string ProjectId, string Url);

    /// <summary>The password arrives in this address: nothing here logs it, and the browser is sent on to a clean one at once.</summary>
    public async Task<IResult> Return(HttpContext context)
    {
        context.Response.Headers.CacheControl = "no-store";
        context.Response.Headers["Referrer-Policy"] = "no-referrer";
        try
        {
            var query = context.Request.Query;
            if (await callers.CurrentSession(context) is not { } session) return Results.Redirect("/");
            // Only the person who started it, once, within half an hour.
            var ticket = (await db.Database.SqlQuery<Ticket>($"""
                delete from site_connect_states where state_hash = {Hash(query["state"].ToString())} and user_id = {session.UserId} and expires_at > now() returning project_id as "ProjectId", url as "Url"
                """).ToListAsync()).FirstOrDefault();
            if (ticket is null) return Results.Redirect("/");
            var ctx = await callers.Resolve(context, ticket.ProjectId, true);
            ctx.Require(Permissions.ManageIntegrations);
            CostScope.Current = ctx;
            var page = Link(ticket.ProjectId);
            if (query.ContainsKey("rejected")) return Results.Redirect(page + "?result=rejected");
            var (siteUrl, user, password) = (query["site_url"].ToString(), query["user_login"].ToString(), query["password"].ToString());
            Answer answer;
            if (!Uri.TryCreate(siteUrl, UriKind.Absolute, out var from) || SiteText.Host(from.Host) != SiteText.Host(new Uri(ticket.Url).Host) || user == "" || password == "")
                answer = new(false, "WordPress answered for a different website, so nothing was connected.");
            else
            {
                try { answer = await Connect(ticket.ProjectId, await Detect(ctx.Project.Domain, ticket.Url, context.RequestAborted), user, password, context.RequestAborted); }
                catch (SiteProblem e) { answer = new(false, e.Message); }
            }
            if (!answer.Ok) await state.Need(ticket.ProjectId, Half.Seo, "site-connection", answer.Message, page);
            return Results.Redirect(page + (answer.Ok ? "?result=connected" : "?result=failed"));
        }
        // Without the exception's own words: they could repeat the address.
        catch (Exception e) { log.LogWarning("Connecting WordPress failed: {Kind}", e.GetType().Name); return Results.Redirect("/"); }
    }
}

/// <summary>Once a day: does the sign-in still work, and is what the owner pasted live.</summary>
[Service]
public class SiteUpkeep(SeoDb db, AutopilotState state, SiteWriter writer, SiteConnect connect, ILogger<SiteUpkeep> log)
{
    [Every("23 3 * * *")]
    [Hangfire.AutomaticRetry(Attempts = 0)]
    [Hangfire.DisableConcurrentExecution(60)]
    public async Task Run()
    {
        foreach (var project in await state.Projects(Half.Seo))
        {
            CostScope.Current = AutopilotState.Scope(project);
            try
            {
                if (await writer.Connection(project.Id) is { Kind: not "paste" } conn) await connect.Recheck(conn, default);
                // Without an address there is nothing to look at; those wait for the owner's word.
                var waiting = await db.Database.SqlQuery<string>($"""
                    select id as "Value" from site_changes where project_id = {project.Id} and status = 'byhand' and (url is not null or result->>'pr' is not null) and created_at > now() - interval '60 days' order by created_at limit 20
                    """).ToListAsync();
                foreach (var id in waiting) await writer.Apply(project.Id, id);
            }
            catch (Exception e) { log.LogWarning(e, "Website upkeep failed for {Project}", project.Id); }
        }
    }
}
