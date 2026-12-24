using System.Security.Cryptography;
using System.Text;
using System.Xml;
using System.Xml.Linq;
using Hangfire;
using Microsoft.EntityFrameworkCore;
using Seo.Api.Core;
using Seo.Api.Crawl;
using Seo.Api.Data;
using Seo.Api.Data.Entities;
using Seo.Api.Providers;

namespace Seo.Api.Jobs;

public record AuditConfig(int MaxPages, string LighthouseStrategy, bool RenderJavaScript = false, string? SitePlatform = null, string? CrawlerCredentialId = null, string[]? ExcludePaths = null, string? PathPrefix = null);

/// <summary>
/// Crawls a site, runs the checks and the speed tests. Works in slices of a few minutes and keeps its place
/// in the database, so a restart continues the audit instead of losing it.
/// </summary>
public class SiteAuditJob(SeoDb db, Cache cache, FileStore files, PublicWeb web, Renderer renderer, Secrets secrets, SpeedTest speed, Notifier notifier, IBackgroundJobClient jobs, ILogger<SiteAuditJob> log)
{
    static readonly TimeSpan Slice = TimeSpan.FromMinutes(3), LongestPause = TimeSpan.FromHours(2);

    public class State
    {
        public string? Robots { get; set; }
        public int DelayMs { get; set; } = 1000;
        public Dictionary<string, int> Refusals { get; set; } = [];
        public int GaveUp { get; set; }
        public double PausedSeconds { get; set; }
        public string? Stopped { get; set; }
        public bool Complete { get; set; }
        public int EmptySlices { get; set; }
    }
    public record Progress(string Url, int StatusCode, string Title, long CrawledAt);
    static string StateKey(string id) => $"audit-run:{id}";
    public static string ProgressKey(string id) => $"audit-progress:{id}";
    record Next(string Url, int? Depth, bool InSitemap);

    public string Enqueue(string auditId) => jobs.Enqueue<SiteAuditJob>(j => j.Run(auditId));

    [AutomaticRetry(Attempts = 0)]
    public async Task Run(string auditId)
    {
        var audit = await db.Audits.Include(a => a.Project).SingleOrDefaultAsync(a => a.Id == auditId);
        if (audit is not { Status: "running" }) return;
        CostScope.Current = new Ctx(audit.StartedByUserId, "", audit.Project.OrganizationId, "owner", audit.Project);
        try
        {
            var state = await cache.Get<State>(StateKey(auditId)) ?? new();
            if (audit.CurrentPhase == "discovery") await Discover(audit, state);
            if (audit.CurrentPhase == "crawling" && await Crawl(audit, state) is { } resume)
            {
                await Save(auditId, state);
                jobs.Schedule<SiteAuditJob>(j => j.Run(auditId), resume);
                return;
            }
            await Save(auditId, state);
            if (audit.CurrentPhase == "lighthouse") await SpeedTests(audit);
            await Finish(audit, state);
        }
        catch (Exception e)
        {
            // Deleted while we worked on it: nothing to report, nothing to try again.
            if (!await db.Audits.AnyAsync(a => a.Id == auditId))
            {
                log.LogInformation("Audit {Audit} was deleted while it ran", auditId);
                await files.DeletePrefix($"site-audit/{audit.ProjectId}/{auditId}/");
                await CleanUp(auditId);
                return;
            }
            log.LogError(e, "Audit {Audit} failed", auditId);
            var code = e is AppError known ? known.Code.ToLowerInvariant() : e is DbUpdateException or Npgsql.NpgsqlException ? "db_error" : "unknown";
            await db.Audits.Where(a => a.Id == auditId && a.Status == "running").ExecuteUpdateAsync(s => s.SetProperty(a => a.Status, "failed").SetProperty(a => a.ErrorCode, code)
                .SetProperty(a => a.ErrorDetail, e.Message.Length > 500 ? e.Message[..500] : e.Message).SetProperty(a => a.FailedPhase, a => a.CurrentPhase).SetProperty(a => a.CompletedAt, Clock.NowIso()));
            await CleanUp(auditId);
        }
    }

    /// <summary>Ends the run before it asks a site or a paid service anything more for a deleted audit.</summary>
    async Task StopIfDeleted(string auditId)
    {
        if (!await db.Audits.AnyAsync(a => a.Id == auditId)) throw new OperationCanceledException("The audit was deleted.");
    }

    Task Save(string id, State state) => cache.Set(StateKey(id), state, TimeSpan.FromDays(3));
    static AuditConfig Config(Audit audit) => Json.Read<AuditConfig>(audit.Config)!;
    static string Origin(Audit audit) => new Uri(audit.StartUrl).GetLeftPart(UriPartial.Authority);
    Task<SignedAccess?> Access(Audit audit) => SignedAccess.Find(db, secrets, audit.ProjectId, audit.Project.OrganizationId, new Uri(audit.StartUrl).IdnHost);

    static Func<string, bool> Allowed(AuditConfig config, Robots robots) => url =>
        (config.PathPrefix is null || Urls.Within(url, config.PathPrefix)) && Urls.ExcludedBy(config.ExcludePaths ?? [], url) is null && robots.Allows(url);

    async Task Discover(Audit audit, State state)
    {
        var config = Config(audit);
        var access = await Access(audit);
        // Follow the start address to where the site really lives, as long as that stays inside the chosen folder.
        var shopify = access is not null;
        for (var hop = 0; hop < 5; hop++)
        {
            try
            {
                using var probe = await web.Send(audit.StartUrl, access?.For(audit.StartUrl), TimeSpan.FromSeconds(10), HttpMethod.Head);
                shopify |= probe.Headers.TryGetValues("powered-by", out var by) && by.Any(b => b.Contains("shopify", StringComparison.OrdinalIgnoreCase));
                if ((int)probe.StatusCode is < 300 or >= 400 || probe.Headers.Location is not { } to || !Uri.TryCreate(new Uri(audit.StartUrl), to, out var next)) break;
                if (config.PathPrefix is { } prefix && !Urls.Within(next.AbsoluteUri, prefix)) break;
                audit.StartUrl = await web.StartUrl(next.AbsoluteUri);
                access = await Access(audit);
            }
            catch (Exception e) when (e is HttpRequestException or OperationCanceledException) { break; }
        }
        config = config with { SitePlatform = shopify ? "shopify" : null, CrawlerCredentialId = access?.Id };
        audit.Config = Json.Write(config);

        var origin = Origin(audit);
        state.Robots = await Fetch($"{origin}/robots.txt", access, 500 * 1024) is { Status: >= 200 and < 300 } found ? found.Text : null;
        var robots = new Robots(state.Robots);
        var allowed = Allowed(config, robots);
        var start = Urls.Normalize(audit.StartUrl)!;
        await db.Database.ExecuteSqlAsync($"delete from audit_frontier where audit_id = {audit.Id}");
        if (allowed(start)) await db.Database.ExecuteSqlAsync($"insert into audit_frontier (audit_id, url, depth, source) values ({audit.Id}, {start}, 0, 'start')");
        var listed = (await SitemapPages(origin, robots, access, config)).Where(u => u.Length <= 2000 && Urls.LooksLikePage(u, shopify) && allowed(u)).ToArray();
        await db.Database.ExecuteSqlAsync($"""
            insert into audit_frontier (audit_id, url, source, in_sitemap) select {audit.Id}, u, 'sitemap', true from unnest({listed}) with ordinality as t(u, n) order by n
            on conflict (audit_id, url) do update set in_sitemap = true
            """);
        var total = await db.Database.SqlQuery<int>($"select count(*)::int as \"Value\" from audit_frontier where audit_id = {audit.Id}").SingleAsync();
        (audit.PagesTotal, audit.CurrentPhase) = (Math.Min(total, config.MaxPages), "crawling");
        await Save(audit.Id, state);
        await db.SaveChangesAsync();
    }

    async Task<(int Status, string Text, string Url)?> Fetch(string url, SignedAccess? access, int max)
    {
        for (var attempt = 0; ; attempt++)
        {
            try
            {
                if (await web.Follow(url, TimeSpan.FromSeconds(15), u => access?.For(u)) is not { } got) return null;
                using var response = got.Response;
                if ((int)response.StatusCode == 429 && attempt == 0) { await Task.Delay(TimeSpan.FromSeconds(Math.Clamp(response.Headers.RetryAfter?.Delta?.TotalSeconds ?? 30, 1, 60))); continue; }
                var bytes = await PublicWeb.Bytes(response, max, cut: false) ?? [];
                if (bytes is [0x1f, 0x8b, ..]) bytes = Unzip(bytes, max);
                return ((int)response.StatusCode, Encoding.UTF8.GetString(bytes), got.Url);
            }
            catch (Exception e) when (e is HttpRequestException or OperationCanceledException or IOException or AppError)
            {
                if (attempt > 0 || e is AppError) { log.LogInformation("Could not read {Url}: {Message}", url, e.Message); return null; }
            }
        }
    }

    static byte[] Unzip(byte[] packed, int max)
    {
        using var stream = new System.IO.Compression.GZipStream(new MemoryStream(packed), System.IO.Compression.CompressionMode.Decompress);
        var buffer = new byte[max];
        var length = stream.ReadAtLeast(buffer, max, throwOnEndOfStream: false);
        return buffer[..length];
    }

    async Task<HashSet<string>> SitemapPages(string origin, Robots robots, SignedAccess? access, AuditConfig config)
    {
        var limit = Math.Clamp(config.MaxPages * 20, 500, 50_000);
        var (pages, seen, queue) = (new HashSet<string>(), new HashSet<string>(), new Queue<(string Url, int Depth)>());
        foreach (var url in (config.PathPrefix is null ? [] : new[] { $"{origin}{config.PathPrefix}/sitemap.xml" }).Concat(robots.Sitemaps).Append($"{origin}/sitemap.xml"))
            if (Urls.Normalize(url, origin) is { } u && Urls.SameSite(u, origin)) queue.Enqueue((u, 3));
        while (queue.Count > 0 && pages.Count < limit && seen.Count < 300)
        {
            var batch = new List<(string Url, int Depth)>();
            while (batch.Count < 5 && queue.TryDequeue(out var item)) if (seen.Add(item.Url)) batch.Add(item);
            foreach (var (answer, depth) in await Task.WhenAll(batch.Select(async b => (await Fetch(b.Url, access, 10 * 1024 * 1024), b.Depth))))
            {
                if (answer is not { Status: >= 200 and < 300 } document || !Urls.SameSite(document.Url, origin)) continue;
                foreach (var (kind, location) in Locations(document.Text))
                {
                    if (Urls.Normalize(location, document.Url) is not { } url || !Urls.SameSite(url, origin)) continue;
                    if (kind == "sitemap") { if (depth > 1) queue.Enqueue((url, depth - 1)); }
                    else if (pages.Count < limit && (config.PathPrefix is null || Urls.Within(url, config.PathPrefix))) pages.Add(url);
                }
            }
        }
        return pages;
    }

    /// <summary>The addresses in a sitemap or sitemap index. Anything that isn't one gives nothing.</summary>
    public static List<(string Kind, string Url)> Locations(string xml)
    {
        try
        {
            using var reader = XmlReader.Create(new StringReader(xml.TrimStart('\uFEFF', ' ', '\r', '\n', '\t')), new XmlReaderSettings { DtdProcessing = DtdProcessing.Ignore, XmlResolver = null });
            return XDocument.Load(reader).Root!.Elements().Where(e => e.Name.LocalName is "url" or "sitemap")
                .Select(e => (e.Name.LocalName, e.Elements().FirstOrDefault(c => c.Name.LocalName == "loc")?.Value.Trim() ?? "")).Where(x => x.Item2 != "").ToList();
        }
        catch (XmlException) { return []; }
    }

    /// <summary>Crawls for one slice. Returns when to go on, or null when the crawl is over.</summary>
    async Task<TimeSpan?> Crawl(Audit audit, State state)
    {
        var (config, access, origin, until) = (Config(audit), await Access(audit), Origin(audit), DateTime.UtcNow + Slice);
        var allowed = Allowed(config, new Robots(state.Robots));
        var shopify = config.SitePlatform == "shopify";
        TimeSpan? pause = null;
        while (DateTime.UtcNow < until && state.Stopped is null && pause is null)
        {
            var left = config.MaxPages - audit.PagesCrawled;
            if (left <= 0) break;
            // Linked pages go first, but never so many that pages from the sitemap miss out.
            var batch = await db.Database.SqlQuery<Next>($"""
                select url as "Url", depth as "Depth", in_sitemap as "InSitemap" from audit_frontier where audit_id = {audit.Id} and not done and (in_sitemap or depth = 0
                  or (select count(*) from audit_frontier where audit_id = {audit.Id} and not done and in_sitemap) <= {left}) order by source = 'sitemap', id limit {Math.Min(left, 10)}
                """).ToListAsync();
            if (batch.Count == 0) break;
            var pages = new List<CrawledPage>();
            foreach (var pair in batch.Chunk(2))
            {
                if (pause is not null || state.Stopped is not null) break;
                await StopIfDeleted(audit.Id);
                var before = DateTime.UtcNow;
                foreach (var (page, wait) in await Task.WhenAll(pair.Select(n => Visit(n, config, access))))
                {
                    if (page.FetchClass != "rate_limited") { state.Refusals.Remove(page.Url); state.GaveUp = 0; pages.Add(page); continue; }
                    // Asked to slow down: wait and try the page once more. Three pages refused for good ends the crawl.
                    var first = state.Refusals.TryAdd(page.Url, 1);
                    if (first) state.DelayMs = Math.Min(10_000, state.DelayMs * 2);
                    else { state.Refusals.Remove(page.Url); state.GaveUp++; pages.Add(page); }
                    var rest = wait ?? TimeSpan.FromSeconds(30 << state.GaveUp);
                    pause = pause is null || rest > pause ? rest : pause;
                    if (state.GaveUp >= 3 || state.PausedSeconds + rest.TotalSeconds > LongestPause.TotalSeconds) state.Stopped = "crawl-rate-limited";
                }
                var spent = DateTime.UtcNow - before;
                if (TimeSpan.FromMilliseconds(state.DelayMs) - spent is var gap && gap > TimeSpan.Zero) await Task.Delay(gap);
            }
            if (pages.Count > 0) await Store(audit, config, pages, allowed, origin, shopify);
        }
        var pending = await db.Database.SqlQuery<int>($"select count(*)::int as \"Value\" from audit_frontier where audit_id = {audit.Id} and not done").SingleAsync();
        if (state.Stopped is null && pending > 0 && audit.PagesCrawled < config.MaxPages)
        {
            state.PausedSeconds += pause?.TotalSeconds ?? 0;
            return pause ?? TimeSpan.Zero;
        }
        if (state.Stopped is null && pending > 0) state.Stopped = "crawl-page-limit";
        state.Complete = pending == 0;
        audit.CurrentPhase = config.LighthouseStrategy == "none" ? "finalizing" : "lighthouse";
        await Save(audit.Id, state);
        await db.SaveChangesAsync();
        return null;
    }

    async Task<(CrawledPage Page, TimeSpan? Wait)> Visit(Next next, AuditConfig config, SignedAccess? access)
    {
        var watch = System.Diagnostics.Stopwatch.StartNew();
        CrawledPage Page(int status, string kind) => new(next.Url, status, kind, (int)watch.ElapsedMilliseconds) { Depth = next.Depth, InSitemap = next.InSitemap };
        try
        {
            var headers = new Dictionary<string, string>(access?.For(next.Url) ?? []) { ["Accept"] = "text/html,application/xhtml+xml" };
            using var response = await web.Send(next.Url, headers);
            var status = (int)response.StatusCode;
            var page = Page(status, "ok") with { XRobotsTag = Header(response, "x-robots-tag"), HeaderCanonical = LinkCanonical(Header(response, "link"), next.Url) };
            if (status is >= 300 and < 400) return (page with { RedirectUrl = response.Headers.Location is { } to ? Urls.Normalize(to.OriginalString, next.Url) : null }, null);
            var isHtml = response.Content.Headers.ContentType?.MediaType is "text/html" or "application/xhtml+xml";
            var html = isHtml ? await PublicWeb.Text(response, 2 * 1024 * 1024) : "";
            page = page with { FetchClass = PageReader.Classify(status, response.Headers.Contains("cf-mitigated"), html.Length > 4000 ? html[..4000] : html), ResponseMs = (int)watch.ElapsedMilliseconds };
            if (config.RenderJavaScript && (page.FetchClass == "blocked" && status != 401 || isHtml && page.FetchClass == "ok" && status < 400) && await renderer.Render(next.Url) is { } shown)
            {
                (html, isHtml) = (shown.Html, true);
                if (page.FetchClass == "blocked") page = page with { Status = shown.Status, FetchClass = PageReader.Classify(shown.Status, false, html.Length > 4000 ? html[..4000] : html) };
            }
            if (page.FetchClass == "rate_limited")
            {
                var after = response.Headers.RetryAfter;
                return (page, after?.Delta ?? (after?.Date is { } at && at > DateTimeOffset.UtcNow ? at - DateTimeOffset.UtcNow : null));
            }
            return (isHtml && page.FetchClass == "ok" && page.Status < 400 ? PageReader.Read(html, page) : page, null);
        }
        catch (Exception e) when (e is HttpRequestException or OperationCanceledException or IOException or AppError)
        {
            log.LogInformation("Could not crawl {Url}: {Message}", next.Url, e.Message);
            return (Page(0, "error"), null);
        }
    }

    static string? Header(HttpResponseMessage response, string name) => response.Headers.TryGetValues(name, out var values) ? string.Join(",", values) : null;
    static string? LinkCanonical(string? header, string page)
    {
        foreach (var part in (header ?? "").Split(','))
            if (part.IndexOf('<') is var open && open >= 0 && part.IndexOf('>') is var close && close > open && part[close..].Replace("\"", "").Replace(" ", "").Contains("rel=canonical", StringComparison.OrdinalIgnoreCase))
                return Urls.Normalize(part[(open + 1)..close], page, keepTracking: true);
        return null;
    }

    static string PageId(string auditId, string url) => Convert.ToHexStringLower(SHA256.HashData(Encoding.UTF8.GetBytes($"{auditId}:{url}")))[..32];

    async Task Store(Audit audit, AuditConfig config, List<CrawledPage> pages, Func<string, bool> allowed, string origin, bool shopify)
    {
        await using var transaction = await db.Database.BeginTransactionAsync();
        var found = new Dictionary<string, int?>();
        foreach (var p in pages)
        {
            var id = PageId(audit.Id, p.Url);
            db.AuditPages.Add(new()
            {
                Id = id, AuditId = audit.Id, Url = p.Url, StatusCode = p.Status, FetchClass = p.FetchClass, RedirectUrl = p.RedirectUrl, Title = Clean(p.Title), MetaDescription = Clean(p.Description), CanonicalUrl = Clean(p.Canonical),
                HeaderCanonicalUrl = p.HeaderCanonical, RobotsMeta = Clean(p.RobotsMeta), XRobotsTag = p.XRobotsTag, OgTitle = Clean(p.OgTitle), OgDescription = Clean(p.OgDescription), OgImage = Clean(p.OgImage), H1Count = p.H1Count,
                H2Count = p.Headings.Count(h => h == 2), H3Count = p.Headings.Count(h => h == 3), H4Count = p.Headings.Count(h => h == 4), H5Count = p.Headings.Count(h => h == 5), H6Count = p.Headings.Count(h => h == 6),
                WordCount = p.Words, ContentHash = p.ContentHash, ImagesTotal = p.Images, ImagesMissingAlt = p.ImagesMissingAlt, InternalLinkCount = p.Links.Count(l => l.Internal), ExternalLinkCount = p.Links.Count(l => !l.Internal),
                HasStructuredData = p.StructuredData, IsIndexable = p.Indexable, ResponseTimeMs = p.ResponseMs, CrawlDepth = p.Depth, InSitemap = p.InSitemap,
            });
            AddIssues(audit.Id, PageReader.Check(p, id));
            foreach (var link in p.Links.Where(l => l.Internal && l.Url.Length <= 2000 && Urls.LooksLikePage(l.Url, shopify) && allowed(l.Url))) found.TryAdd(link.Url, p.Depth + 1);
            if (p.RedirectUrl is { Length: <= 2000 } to && Urls.SameSite(to, origin) && Urls.LooksLikePage(to, shopify) && allowed(to)) found.TryAdd(to, p.Depth);
            if (p.Links.Where(l => l.Internal).Take(500).Select(l => l.Url).ToArray() is { Length: > 0 } targets)
                await db.Database.ExecuteSqlAsync($"insert into audit_links values ({audit.Id}, {id}, {p.Url}, {targets}) on conflict do nothing");
        }
        var (urls, depths) = (found.Keys.ToArray(), found.Values.ToArray());
        await db.Database.ExecuteSqlAsync($"""
            insert into audit_frontier (audit_id, url, depth, source) select {audit.Id}, u, d, 'link' from unnest({urls}, {depths}) with ordinality as t(u, d, n) order by n
            on conflict (audit_id, url) do update set source = 'link', depth = excluded.depth where not audit_frontier.done and audit_frontier.depth is null and excluded.depth is not null
            """);
        var visited = pages.Select(p => p.Url).ToArray();
        await db.Database.ExecuteSqlAsync($"update audit_frontier set done = true where audit_id = {audit.Id} and url = any({visited})");
        var seen = await db.Database.SqlQuery<int>($"select count(*)::int as \"Value\" from audit_frontier where audit_id = {audit.Id}").SingleAsync();
        audit.PagesCrawled += pages.Count;
        audit.PagesTotal = Math.Min(seen, config.MaxPages);
        await db.SaveChangesAsync();
        await transaction.CommitAsync();
        foreach (var entry in db.ChangeTracker.Entries().Where(e => e.Entity is AuditPage or AuditIssue).ToList()) entry.State = EntityState.Detached;
        var recent = await cache.Get<List<Progress>>(ProgressKey(audit.Id)) ?? [];
        var now = DateTimeOffset.UtcNow.ToUnixTimeMilliseconds();
        recent.InsertRange(0, pages.Select(p => new Progress(p.Url, p.Status, p.Title.Length > 300 ? p.Title[..300] : p.Title, now)));
        await cache.Set(ProgressKey(audit.Id), recent.Take(300).ToList(), TimeSpan.FromMinutes(30));
    }

    // PostgreSQL text can't hold a zero character, and broken pages do contain them.
    static string? Clean(string? text) => text?.Replace("\0", "");

    void AddIssues(string auditId, IEnumerable<Issue> issues) => db.AuditIssues.AddRange(issues.Select(i => new AuditIssue
    {
        Id = Guid.NewGuid().ToString(), AuditId = auditId, PageId = i.PageId, PageUrl = i.PageUrl, IssueType = i.Type, Severity = PageReader.Severity(i.Type), DetailsJson = i.Details is null ? null : Clean(Json.Write(i.Details)),
    }));

    async Task SpeedTests(Audit audit)
    {
        var pages = await db.AuditPages.AsNoTracking().Where(p => p.AuditId == audit.Id).OrderBy(p => p.CrawlDepth ?? 99).ThenBy(p => p.Url).ToListAsync();
        var sample = SiteChecks.SpeedSample(pages, audit.StartUrl);
        var finished = await db.AuditLighthouseResults.Where(r => r.AuditId == audit.Id).Select(r => r.PageId + ":" + r.Strategy).ToListAsync();
        audit.LighthouseTotal = sample.Count * 2;
        await db.SaveChangesAsync();
        foreach (var batch in sample.SelectMany(p => new[] { "mobile", "desktop" }.Select(s => (Page: p, Strategy: s))).Where(x => !finished.Contains($"{x.Page.Id}:{x.Strategy}")).Chunk(speed.Source() == "google" ? 3 : 6))
        {
            await StopIfDeleted(audit.Id);
            foreach (var (page, strategy, report, error) in await Task.WhenAll(batch.Select(async x =>
            {
                try { return (x.Page, x.Strategy, Report: (JsonReport?)await speed.Run(x.Page.Url, x.Strategy), Error: (string?)null); }
                catch (AppError e) { log.LogWarning("Lighthouse failed for {Url}: {Message}", x.Page.Url, e.Message); return (x.Page, x.Strategy, null, e.Message); }
            })))
            {
                var row = new AuditLighthouseResult { Id = Guid.NewGuid().ToString(), AuditId = audit.Id, PageId = page.Id, Strategy = strategy, ErrorMessage = error };
                if (report is not null)
                {
                    row.R2Key = $"site-audit/{audit.ProjectId}/{audit.Id}/{page.Id}-{strategy}.json";
                    var bytes = Encoding.UTF8.GetBytes(Json.Write(report));
                    await files.Put(row.R2Key, bytes, "application/json");
                    (row.PayloadSizeBytes, row.PerformanceScore, row.AccessibilityScore, row.BestPracticesScore, row.SeoScore) = (bytes.Length, report.Scores["performance"], report.Scores["accessibility"], report.Scores["best-practices"], report.Scores["seo"]);
                    float? Metric(string name) => (float?)report.Metrics.GetValueOrDefault(name)?.NumericValue;
                    (row.LcpMs, row.Cls, row.InpMs, row.TtfbMs) = (Metric("largestContentfulPaint"), Metric("cumulativeLayoutShift"), Metric("interactionToNextPaint"), Metric("serverResponseTime"));
                }
                db.Add(row);
                if (error is null) audit.LighthouseCompleted++; else audit.LighthouseFailed++;
            }
            await db.SaveChangesAsync();
        }
        audit.CurrentPhase = "finalizing";
        await db.SaveChangesAsync();
    }

    record BrokenLink(string PageId, string Url, string Target, int Status);
    record Orphan(string Id, string Url);

    async Task Finish(Audit audit, State state)
    {
        var config = Config(audit);
        await using var transaction = await db.Database.BeginTransactionAsync();
        var shells = (await db.AuditIssues.Where(i => i.AuditId == audit.Id && i.IssueType == "javascript-rendering-suspected").Select(i => i.PageId).ToListAsync()).ToHashSet();
        var pages = (await db.AuditPages.AsNoTracking().Where(p => p.AuditId == audit.Id).ToListAsync()).Where(p => !shells.Contains(p.Id)).ToList();
        AddIssues(audit.Id, SiteChecks.Duplicates(pages));
        AddIssues(audit.Id, SiteChecks.Redirects(pages));
        var broken = await db.Database.SqlQuery<BrokenLink>($"""
            select l.page_id as "PageId", l.url as "Url", p.url as "Target", p.status_code as "Status" from audit_links l cross join unnest(l.targets) t(target)
            join audit_pages p on p.audit_id = l.audit_id and p.url = t.target where l.audit_id = {audit.Id} and p.status_code >= 400 and p.fetch_class = 'ok' order by 1, 3 limit 5000
            """).ToListAsync();
        AddIssues(audit.Id, broken.Select(b => new Issue("broken-internal-link", b.PageId, b.Url, new { targetUrl = b.Target, targetStatus = b.Status })));
        // "Nothing links here" is only true when the whole site was read.
        if (state.Complete && shells.Count == 0 && config.ExcludePaths is not { Length: > 0 } && config.PathPrefix is null)
        {
            var start = Urls.Normalize(audit.StartUrl);
            var orphans = await db.Database.SqlQuery<Orphan>($"""
                select p.id as "Id", p.url as "Url" from audit_pages p where p.audit_id = {audit.Id} and p.url <> {start} and p.fetch_class = 'ok' and p.status_code between 200 and 299
                  and not exists (select 1 from audit_pages r where r.audit_id = p.audit_id and r.redirect_url = p.url)
                  and p.url not in (select t.target from audit_links l cross join unnest(l.targets) t(target) where l.audit_id = {audit.Id} and t.target <> l.url)
                """).ToListAsync();
            AddIssues(audit.Id, orphans.Select(o => new Issue("orphan-page", o.Id, o.Url)));
        }
        if (state.Stopped is { } stop)
        {
            var pending = await db.Database.SqlQuery<int>($"select count(*)::int as \"Value\" from audit_frontier where audit_id = {audit.Id} and not done").SingleAsync();
            AddIssues(audit.Id, [new(stop, null, audit.StartUrl, stop == "crawl-page-limit" ? new { pagesCrawled = audit.PagesCrawled, urlsNotCrawled = pending } : null)]);
        }
        var kinds = await db.AuditPages.Where(p => p.AuditId == audit.Id).Select(p => p.FetchClass).Distinct().ToListAsync();
        audit.Status = !kinds.Contains("ok") && (kinds.Contains("rate_limited") || kinds.Contains("blocked")) ? "refused" : "completed";
        (audit.CurrentPhase, audit.CompletedAt, audit.PagesTotal) = (audit.Status, Clock.NowIso(), audit.PagesCrawled);
        await db.SaveChangesAsync();
        await transaction.CommitAsync();
        await CleanUp(audit.Id);
        try { await notifier.AuditChanged(audit); }
        catch (Exception e) { log.LogError(e, "The audit is saved, but its change notice failed"); }
    }

    async Task CleanUp(string auditId)
    {
        await db.Database.ExecuteSqlAsync($"delete from audit_frontier where audit_id = {auditId}");
        await db.Database.ExecuteSqlAsync($"delete from audit_links where audit_id = {auditId}");
        await cache.Remove(StateKey(auditId));
        await cache.Remove(ProgressKey(auditId));
    }
}
