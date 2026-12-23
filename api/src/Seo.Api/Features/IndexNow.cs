using System.ComponentModel.DataAnnotations;
using System.Net.Http.Json;
using Microsoft.EntityFrameworkCore;
using Seo.Api.Core;
using Seo.Api.Crawl;
using Seo.Api.Data;

namespace Seo.Api.Features;

/// <summary>Tells Bing, Yandex and others that pages changed.</summary>
public class IndexNow(SeoDb db, PublicWeb web, IHttpClientFactory http, ILogger<IndexNow> log)
{
    static readonly string[] Engines = ["https://www.bing.com/indexnow", "https://yandex.com/indexnow", "https://indexnow.yep.com/indexnow"];
    static readonly TimeSpan Wait = TimeSpan.FromSeconds(10);
    public record SubmitInput([Required, MinLength(1), MaxLength(10_000)] string[] Urls);
    public record HostResult(string Host, int UrlCount, string Status, string Message);
    public record Submitted(string Key, bool KeyCreated, List<HostResult> Hosts, List<string> Skipped);

    [Rpc("indexnow/getIndexNowSetup")]
    public object Setup(Ctx ctx) => new { domain = ctx.Project.Domain, key = ctx.Project.IndexnowKey };

    [Rpc("indexnow/setUpIndexNow")]
    public async Task<object> SetUp(Ctx ctx) { var (domain, key, created) = await EnsureKey(ctx); return new { domain, key, created }; }

    async Task<(string Domain, string Key, bool Created)> EnsureKey(Ctx ctx)
    {
        if (string.IsNullOrEmpty(ctx.Project.Domain)) throw AppError.Invalid("Add the project's website before using IndexNow.");
        if (ctx.Project.IndexnowKey is { } known) return (ctx.Project.Domain, known, false);
        await db.Projects.Where(p => p.Id == ctx.ProjectId && p.IndexnowKey == null).ExecuteUpdateAsync(s => s.SetProperty(p => p.IndexnowKey, Guid.NewGuid().ToString("N")));
        return (ctx.Project.Domain, await db.Projects.Where(p => p.Id == ctx.ProjectId).Select(p => p.IndexnowKey).FirstAsync() ?? throw AppError.NotFound(), true);
    }

    [Rpc("indexnow/checkIndexNowKeyFiles")]
    public async Task<object> CheckFiles(Ctx ctx)
    {
        if (ctx.Project is not { Domain: { Length: > 0 } domain, IndexnowKey: { } key }) return new { hosts = Array.Empty<object>() };
        return new { hosts = await Task.WhenAll(new[] { domain, "www." + domain }.Select(async host => new { host, status = await KeyFile(host, key) })) };
    }

    /// <summary>found, missing, wrong_content, redirects, moved, unreachable or unknown.</summary>
    async Task<string> KeyFile(string host, string key)
    {
        var url = $"https://{host}/{key}.txt";
        try
        {
            using var response = await web.Send(url, timeout: Wait);
            var status = (int)response.StatusCode;
            if (status is 404 or 410) return "missing";
            if (status is >= 300 and < 400) return response.Headers.Location is { } to && new Uri(new Uri(url), to) is var target && target.Host != host && target.AbsolutePath == $"/{key}.txt" ? "moved" : "redirects";
            if (status is < 200 or >= 300) return "unknown";
            return (await PublicWeb.Text(response, 10_000)).Trim() == key ? "found" : "wrong_content";
        }
        catch (OperationCanceledException) { return "unknown"; }
        catch (Exception e) when (e is HttpRequestException or AppError or IOException) { return "unreachable"; }
    }

    [Rpc("indexnow/submitIndexNowUrls")]
    public async Task<Submitted> Submit(Ctx ctx, SubmitInput input)
    {
        if (input.Urls.Any(u => u is null || u.Length > 2048)) throw AppError.Invalid("A URL can be at most 2048 characters.");
        var (domain, key, created) = await EnsureKey(ctx);
        var (byHost, skipped) = (new Dictionary<string, HashSet<string>>(), new List<string>());
        foreach (var raw in input.Urls)
        {
            if (!Uri.TryCreate(raw.Trim(), UriKind.Absolute, out var uri) || uri.Scheme is not ("http" or "https") || uri.Host != domain && !uri.Host.EndsWith("." + domain)) { skipped.Add(raw); continue; }
            if (!byHost.TryGetValue(uri.Host, out var urls)) byHost[uri.Host] = urls = [];
            urls.Add(uri.GetLeftPart(UriPartial.Query));
        }
        var hosts = new List<HostResult>();
        foreach (var (host, urls) in byHost)
        {
            var result = await SubmitHost(host, key, urls.ToArray());
            hosts.Add(result);
            await db.Database.ExecuteSqlAsync($"""
                insert into indexnow_log (project_id, host, url_count, urls, ok, message)
                values ({ctx.ProjectId}, {host}, {urls.Count}, {string.Join('\n', urls.Take(50))}, {result.Status == "submitted"}, {result.Message})
                """);
        }
        return new(key, created, hosts, skipped);
    }

    public record Sent(DateTime At, string Host, int UrlCount, string Urls, bool Ok, string Message);

    /// <summary>The newest sends, each with up to the first 50 addresses.</summary>
    [Rpc("indexnow/getIndexNowHistory")]
    public async Task<object> History(Ctx ctx) => new
    {
        sends = await db.Database.SqlQuery<Sent>($"""
            select created_at as "At", host as "Host", url_count as "UrlCount", urls as "Urls", ok as "Ok", message as "Message"
            from indexnow_log where project_id = {ctx.ProjectId} order by id desc limit 30
            """).ToListAsync(),
    };

    async Task<HostResult> SubmitHost(string host, string key, string[] urls)
    {
        HostResult Failed(string message) => new(host, urls.Length, "failed", message);
        switch (await KeyFile(host, key))
        {
            case "missing": return Failed($"No key file at the root of https://{host}. Upload it there, then try again.");
            case "wrong_content": return Failed($"The key file on https://{host} should contain only the key.");
            case "redirects" or "moved": return Failed($"The key file on https://{host} redirects. Upload it to https://{host} itself.");
        }
        int? status = null;
        foreach (var engine in Engines)
        {
            // The engines share what they receive, so the first one that answers is enough.
            try
            {
                using var stop = new CancellationTokenSource(Wait);
                using var response = await http.CreateClient("indexnow").PostAsJsonAsync(engine, new { host, key, urlList = urls }, stop.Token);
                status = (int)response.StatusCode;
                if (status is not 429 and < 500) break;
            }
            catch (Exception e) when (e is HttpRequestException or OperationCanceledException) { log.LogWarning(e, "{Engine} did not answer", engine); }
        }
        var (ok, message) = Explain(status, host, urls.Length);
        return new(host, urls.Length, ok ? "submitted" : "failed", message);
    }

    /// <summary>What each answer of IndexNow means. <paramref name="status"/> is null when nothing answered.</summary>
    public static (bool Ok, string Message) Explain(int? status, string host, int urlCount)
    {
        var count = $"{urlCount} URL{(urlCount == 1 ? "" : "s")}";
        return status switch
        {
            null => (false, "IndexNow didn't respond. Try again later."),
            200 => (true, $"Submitted {count}."),
            202 => (true, $"Submitted {count}. Search engines still have to check the key file on https://{host}; keep it there."),
            400 => (false, "The search engine could not read the request. Check that every address is a full one, starting with https://."),
            403 => (false, $"The key wasn't accepted. Check that the key file on https://{host} contains only the key."),
            422 => (false, $"The search engine says these addresses do not belong to https://{host}, or the key file does not match. Send only pages of that website."),
            429 => (false, "Search engines are refusing submissions right now. Try again later, and only submit pages that changed."),
            >= 500 => (false, $"The search engine has a problem of its own (HTTP {status}). Try again later."),
            _ => (false, $"IndexNow returned HTTP {status}."),
        };
    }
}
