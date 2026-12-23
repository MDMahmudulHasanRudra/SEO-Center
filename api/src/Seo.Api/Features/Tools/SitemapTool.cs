using System.ComponentModel.DataAnnotations;
using System.Globalization;
using System.IO.Compression;
using System.Text;
using System.Text.RegularExpressions;
using System.Xml;
using System.Xml.Linq;
using Microsoft.EntityFrameworkCore;
using Seo.Api.Core;
using Seo.Api.Crawl;
using Seo.Api.Data;

namespace Seo.Api.Features.Tools;

/// <summary>Finds and checks a sitemap, or makes one.</summary>
public partial class SitemapTool(ToolsSiteFetch fetch, SeoDb db)
{
    const int MaxFiles = 20, MaxUrlsPerFile = 50_000, MaxDownload = 10 * 1024 * 1024, MaxUnpacked = 50 * 1024 * 1024, SampleSize = 20, CrawlPages = 100;
    static readonly string[] UsualPlaces = ["/sitemap.xml", "/sitemap_index.xml", "/sitemap-index.xml", "/wp-sitemap.xml", "/sitemap.xml.gz"];
    [GeneratedRegex(@"^\d{4}(-\d\d(-\d\d(T\d\d:\d\d(:\d\d(\.\d+)?)?(Z|[+-]\d\d:\d\d))?)?)?$")] private static partial Regex W3cDate();

    public record Problem(string Level, string Text);
    public record Parsed(string? Kind, List<string> Urls, List<Problem> Problems);
    public record SitemapFile(string Url, string Kind, int Count, List<Problem> Problems);
    public record Sampled(string Url, int Status, string? Problem);
    public record Result(bool Found, List<SitemapFile> Files, int TotalUrls, List<Problem> Problems, List<Sampled> Sample, bool Partial) { public bool Ok => true; }
    public record Made(string Xml, int Count, string Source, string Note) { public bool Ok => true; }

    /// <summary>Reads one sitemap file, packed or not. Never follows anything outside the file, and never unpacks more than the limit.</summary>
    public static Parsed Read(byte[] data, int maxUnpacked = MaxUnpacked)
    {
        var (urls, problems) = (new List<string>(), new List<Problem>());
        Parsed Stop(string why) { problems.Add(new("error", why)); return new(null, urls, problems); }
        if (data is [0x1f, 0x8b, ..])
        {
            try
            {
                using var zip = new GZipStream(new MemoryStream(data), CompressionMode.Decompress);
                var plain = new MemoryStream();
                var part = new byte[81920];
                while (zip.Read(part) is var read && read > 0)
                {
                    if (plain.Length + read > maxUnpacked) return Stop($"Unpacked, the file is bigger than {maxUnpacked / 1024 / 1024} MB, the most a sitemap may be.");
                    plain.Write(part, 0, read);
                }
                data = plain.ToArray();
            }
            catch (InvalidDataException) { return Stop("The file looks zipped but is damaged."); }
        }
        var start = data is [0xef, 0xbb, 0xbf, ..] ? 3 : 0;
        while (start < data.Length && data[start] is (byte)' ' or (byte)'\n' or (byte)'\r' or (byte)'\t') start++;
        if (start > (data is [0xef, 0xbb, 0xbf, ..] ? 3 : 0)) problems.Add(new("error", "There are empty lines or spaces before the first line. XML readers can reject this."));
        string? kind = null;
        var (relative, badDates) = (0, 0);
        try
        {
            using var reader = XmlReader.Create(new MemoryStream(data, start, data.Length - start), new XmlReaderSettings { DtdProcessing = DtdProcessing.Prohibit, XmlResolver = null });
            reader.MoveToContent();
            if (reader.NodeType != XmlNodeType.Element || reader.LocalName is not ("urlset" or "sitemapindex"))
                return Stop(reader.LocalName.Equals("html", StringComparison.OrdinalIgnoreCase) ? "This is a web page, not a sitemap." : $"A sitemap must start with <urlset> or <sitemapindex>. This starts with <{reader.LocalName}>.");
            kind = reader.LocalName;
            XNamespace space = reader.NamespaceURI;
            if (space.NamespaceName != "http://www.sitemaps.org/schemas/sitemap/0.9") problems.Add(new("warning", "The first tag should have xmlns=\"http://www.sitemaps.org/schemas/sitemap/0.9\"."));
            var entry = space + (kind == "urlset" ? "url" : "sitemap");
            reader.Read();
            while (!reader.EOF)
            {
                if (reader.NodeType != XmlNodeType.Element || reader.Depth != 1) { reader.Read(); continue; }
                var element = (XElement)XNode.ReadFrom(reader);
                if (element.Name != entry) continue;
                var loc = element.Element(space + "loc")?.Value.Trim() ?? "";
                if (element.Element(space + "lastmod")?.Value.Trim() is { } date && (!W3cDate().IsMatch(date) || DateTimeOffset.TryParse(date, CultureInfo.InvariantCulture, DateTimeStyles.AssumeUniversal, out var when) && when > DateTimeOffset.UtcNow.AddDays(2))) badDates++;
                if (!Uri.TryCreate(loc, UriKind.Absolute, out var uri) || uri.Scheme is not ("http" or "https")) { relative++; continue; }
                urls.Add(loc);
                if (urls.Count > MaxUrlsPerFile) { problems.Add(new("error", "One file may list at most 50,000 addresses. Split it and use a sitemap index.")); urls.RemoveAt(urls.Count - 1); break; }
            }
        }
        catch (XmlException e) { return Stop(e.Message.Contains("DTD") ? "The file contains a DOCTYPE, which a sitemap must not have." : $"The XML is broken at line {e.LineNumber}, position {e.LinePosition}. A common cause is a bare & (write &amp;)."); }
        if (relative > 0) problems.Add(new("error", $"{relative} entries have no full address (it must start with https://)."));
        if (badDates > 0) problems.Add(new("warning", $"{badDates} lastmod dates are in the future or not written like 2026-01-31."));
        if (urls.Count == 0) problems.Add(new("error", "The file lists no addresses."));
        else if (urls.Count - urls.Distinct().Count() is var again && again > 0) problems.Add(new("warning", $"{again} addresses are listed more than once."));
        return new(kind, urls, problems);
    }

    static bool SameHost(string url, string other) => Uri.TryCreate(url, UriKind.Absolute, out var a) && Targets.WithoutWww(a.IdnHost.ToLowerInvariant()) == Targets.WithoutWww(new Uri(other).IdnHost.ToLowerInvariant());

    [Rpc("tools-site/checkSitemap")]
    public async Task<object> Check(Ctx ctx, ToolsSiteUrl input, CancellationToken stop)
    {
        try
        {
            var url = await fetch.Start(ctx, input.Url);
            var origin = ToolsSiteFetch.Origin(url);
            using var time = CancellationTokenSource.CreateLinkedTokenSource(stop);
            time.CancelAfter(TimeSpan.FromSeconds(45));
            var robotsFile = await fetch.Get(origin + "/robots.txt", 500 * 1024, stop: time.Token);
            var robots = new Robots(robotsFile.Good ? robotsFile.Text : null);
            var problems = new List<Problem>();
            var files = new List<SitemapFile>();
            var pages = new HashSet<string>();
            var direct = new Uri(url).AbsolutePath is var path && (path.EndsWith(".xml", StringComparison.OrdinalIgnoreCase) || path.EndsWith(".gz", StringComparison.OrdinalIgnoreCase));
            var named = direct ? [url] : robots.Sitemaps.Where(s => Uri.TryCreate(s, UriKind.Absolute, out var u) && u.Scheme is "http" or "https").Distinct().Take(MaxFiles).ToList();
            var guessing = named.Count == 0;
            var queue = new Queue<string>(guessing ? UsualPlaces.Select(p => origin + p) : named);
            var seen = new HashSet<string>();
            var partial = false;
            var tried = 0;
            while (queue.Count > 0 && !time.IsCancellationRequested)
            {
                var next = queue.Dequeue();
                if (!seen.Add(next)) continue;
                if (tried++ >= MaxFiles) { partial = true; break; }
                var got = await fetch.Get(next, MaxDownload, stop: time.Token);
                var guess = guessing && UsualPlaces.Any(p => next == origin + p);
                if (!got.Good)
                {
                    if (!guess) files.Add(new(next, "unread", 0, [new("error", got.Error ?? $"It answered with error {got.Status}.")]));
                    continue;
                }
                if (got.Cut) { files.Add(new(next, "unread", 0, [new("error", "The file is bigger than 10 MB, more than we read. Split it into smaller files.")])); partial = true; continue; }
                var parsed = Read(got.Body);
                // A guessed address that shows the home page is simply not a sitemap.
                if (guess && parsed.Kind is null && got.Html) continue;
                var fileProblems = parsed.Problems;
                if (parsed.Kind == "urlset" && parsed.Urls.Count(u => !SameHost(u, got.Url)) is var foreign && foreign > 0)
                    fileProblems.Add(new("error", $"{foreign} addresses are on a different website than the sitemap. Google skips those."));
                files.Add(new(next, parsed.Kind ?? "unread", parsed.Urls.Count, fileProblems));
                if (parsed.Kind == "sitemapindex") foreach (var child in parsed.Urls) queue.Enqueue(child);
                else foreach (var page in parsed.Urls) pages.Add(page);
                // One working file from the usual places is enough; its children are queued behind the other guesses.
                if (guess && parsed.Kind is not null)
                {
                    queue = new(queue.Where(q => !UsualPlaces.Any(p => q == origin + p)));
                    guessing = false;
                }
            }
            partial |= time.IsCancellationRequested;
            var found = files.Any(f => f.Kind != "unread");
            if (!found) problems.Add(new("error", files.Count == 0 ? "We found no sitemap: robots.txt names none, and the usual addresses have none. Make one below." : "We found a sitemap address but could not read a sitemap there."));
            else if (!direct && robots.Sitemaps.Count == 0) problems.Add(new("tip", $"Tell search engines where it is: add this line to robots.txt: Sitemap: {files.First(f => f.Kind != "unread").Url}"));
            var all = pages.ToList();
            var picks = Enumerable.Range(0, Math.Min(SampleSize, all.Count)).Select(i => all[(int)((long)i * all.Count / Math.Min(SampleSize, all.Count))]).Where(u => SameHost(u, url)).ToList();
            var sample = new List<Sampled>();
            foreach (var batch in picks.Chunk(5))
            {
                if (time.IsCancellationRequested) { partial = true; break; }
                sample.AddRange(await Task.WhenAll(batch.Select(u => Look(u, robots, time.Token))));
            }
            if (sample.Count(s => s.Problem is not null) is var bad && bad > 0) problems.Add(new("warning", $"{bad} of the {sample.Count} addresses we tried have a problem. A sitemap should list only pages that open and that you want in Google."));
            return new Result(found, files, all.Count, problems, sample, partial);
        }
        catch (ToolsSiteProblem e) { return new ToolsSiteFail(e.Message); }
    }

    async Task<Sampled> Look(string url, Robots robots, CancellationToken stop)
    {
        var got = await fetch.Get(url, 1024 * 1024, follow: false, stop: stop);
        if (got.Error is { } why) return new(url, 0, why);
        if (got.Status is >= 300 and < 400) return new(url, got.Status, "Redirects elsewhere. List the final address instead.");
        if (got.Blocked || got.Status == 429) return new(url, got.Status, "The site blocked our check, so we don't know.");
        if (!got.Good) return new(url, got.Status, $"Does not open (error {got.Status}).");
        if (!robots.Allows(url)) return new(url, got.Status, "robots.txt tells bots not to read it.");
        var page = got.Html ? PageReader.Read(got.Text, new(url, got.Status, "ok", 0) { XRobotsTag = got.RobotsHeader }) : null;
        if (page is { Indexable: false } || got.RobotsHeader?.Contains("noindex", StringComparison.OrdinalIgnoreCase) == true) return new(url, got.Status, "Says \"do not index\" (noindex).");
        if (page?.Canonical is { } canonical && canonical != Urls.Normalize(url, keepTracking: true)) return new(url, got.Status, $"Names another page as the main one: {canonical}");
        return new(url, got.Status, null);
    }

    public static string Write(IEnumerable<(string Url, DateTimeOffset? Changed)> pages)
    {
        var text = new MemoryStream();
        using (var xml = XmlWriter.Create(text, new XmlWriterSettings { Indent = true, Encoding = new UTF8Encoding(false) }))
        {
            const string space = "http://www.sitemaps.org/schemas/sitemap/0.9";
            xml.WriteStartElement("urlset", space);
            foreach (var (url, changed) in pages.Take(MaxUrlsPerFile))
            {
                xml.WriteStartElement("url", space);
                xml.WriteElementString("loc", space, url);
                if (changed is { } when) xml.WriteElementString("lastmod", space, when.UtcDateTime.ToString("yyyy-MM-dd", CultureInfo.InvariantCulture));
                xml.WriteEndElement();
            }
            xml.WriteEndElement();
        }
        return Encoding.UTF8.GetString(text.ToArray());
    }

    [Rpc("tools-site/makeSitemap")]
    public async Task<object> Make(Ctx ctx, ToolsSiteUrl input, CancellationToken stop)
    {
        try
        {
            var url = await fetch.Start(ctx, input.Url);
            // The last website check already knows every page, if it looked at this site.
            var audits = await db.Audits.AsNoTracking().Where(a => a.ProjectId == ctx.ProjectId && a.Status == "completed").OrderByDescending(a => a.StartedAt).Take(5).ToListAsync(stop);
            if (audits.FirstOrDefault(a => SameHost(a.StartUrl, url)) is { } audit)
            {
                var rows = await db.AuditPages.AsNoTracking().Where(p => p.AuditId == audit.Id && p.StatusCode >= 200 && p.StatusCode < 300 && p.IsIndexable && p.FetchClass == "ok")
                    .OrderBy(p => p.Url).Select(p => new { p.Url, p.CanonicalUrl }).Take(MaxUrlsPerFile).ToListAsync(stop);
                var listed = rows.Where(p => (p.CanonicalUrl is null || p.CanonicalUrl == p.Url) && SameHost(p.Url, url) && Urls.LooksLikePage(p.Url, false)).Select(p => (p.Url, (DateTimeOffset?)null)).ToList();
                if (listed.Count > 0) return new Made(Write(listed), listed.Count, "check", $"Made from your website check of {audit.StartedAt[..10]}. Run a new check first if the site has changed since.");
            }
            return await Crawl(url, stop);
        }
        catch (ToolsSiteProblem e) { return new ToolsSiteFail(e.Message); }
    }

    /// <summary>A short walk from the home page, obeying robots.txt.</summary>
    async Task<object> Crawl(string url, CancellationToken stop)
    {
        using var time = CancellationTokenSource.CreateLinkedTokenSource(stop);
        time.CancelAfter(TimeSpan.FromSeconds(45));
        var first = await fetch.ReadPage(url);
        var origin = ToolsSiteFetch.Origin(first.Url);
        var robotsFile = await fetch.Get(origin + "/robots.txt", 500 * 1024, stop: time.Token);
        var robots = new Robots(robotsFile.Good ? robotsFile.Text : null);
        var start = Urls.Normalize(origin + "/")!;
        var seen = new HashSet<string> { start };
        var queue = new Queue<string>([start]);
        if (Urls.Normalize(first.Url) is { } typed && seen.Add(typed)) queue.Enqueue(typed);
        var pages = new List<(string, DateTimeOffset?)>();
        var fetched = 0;
        while (queue.Count > 0 && fetched < CrawlPages && !time.IsCancellationRequested)
        {
            var batch = new List<string>();
            while (batch.Count < 4 && fetched + batch.Count < CrawlPages && queue.TryDequeue(out var next)) if (robots.Allows(next)) batch.Add(next);
            fetched += batch.Count;
            foreach (var (address, got) in await Task.WhenAll(batch.Select(async b => (b, await fetch.Get(b, follow: false, stop: time.Token)))))
            {
                void Visit(string link) { if (seen.Count < 2000 && Urls.SameSite(link, origin) && Urls.LooksLikePage(link, false) && seen.Add(link)) queue.Enqueue(link); }
                if (got.Status is >= 300 and < 400 && got.Location is { } to && Urls.Normalize(to) is { } target) Visit(target);
                if (!got.Good || !got.Html || got.Blocked) continue;
                var page = PageReader.Read(got.Text, new(address, got.Status, "ok", 0) { XRobotsTag = got.RobotsHeader });
                if (page.Indexable && (page.Canonical is null || page.Canonical == address)) pages.Add((address, got.LastModified));
                if (page.Canonical is { } canonical) Visit(canonical);
                foreach (var link in page.Links) Visit(link.Url);
            }
        }
        if (pages.Count == 0) return new ToolsSiteFail("We found no pages to list. The site may block bots, or build its links only with JavaScript.");
        var more = queue.Count > 0 ? $" There are more pages than we visit here (up to {CrawlPages}): run a website check, then make the sitemap again." : "";
        return new Made(Write(pages.OrderBy(p => p.Item1, StringComparer.Ordinal)), pages.Count, "crawl", "Made from a short visit of your site, following its links." + more);
    }
}
