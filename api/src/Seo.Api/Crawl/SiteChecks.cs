using Seo.Api.Data.Entities;

namespace Seo.Api.Crawl;

/// <summary>Problems that only show when pages are compared with each other.</summary>
public static class SiteChecks
{
    public static IEnumerable<Issue> Duplicates(IEnumerable<AuditPage> pages)
    {
        var own = pages.Where(p => p is { FetchClass: "ok", StatusCode: >= 200 and < 300, IsIndexable: true } && ((p.CanonicalUrl ?? p.HeaderCanonicalUrl) is not { Length: > 0 } c || c == p.Url)).ToList();
        return Same(own, p => p.Title, "duplicate-title").Concat(Same(own, p => p.MetaDescription, "duplicate-meta-description")).Concat(Same(own, p => p.WordCount > 0 ? p.ContentHash : null, "duplicate-content"));
    }

    static IEnumerable<Issue> Same(List<AuditPage> pages, Func<AuditPage, string?> key, string type) =>
        from g in pages.Where(p => !string.IsNullOrEmpty(key(p))).GroupBy(key)
        let count = g.Count()
        where count > 1
        let sample = g.Take(4).ToArray()
        from p in g
        select new Issue(type, p.Id, p.Url, new { groupSize = count, otherUrls = sample.Where(o => o.Id != p.Id).Take(3).Select(o => o.Url).ToArray() });

    public static IEnumerable<Issue> Redirects(IEnumerable<AuditPage> pages)
    {
        var next = pages.Where(p => p is { StatusCode: >= 300 and < 400, RedirectUrl.Length: > 0 }).DistinctBy(p => p.Url).ToDictionary(p => p.Url);
        var targets = next.Values.Select(p => p.RedirectUrl!).ToHashSet();
        var walked = new HashSet<string>();
        // Start where nothing redirects in, so a chain is reported once and not from its middle; closed circles come last.
        foreach (var start in next.Values.OrderBy(p => targets.Contains(p.Url)))
        {
            if (targets.Contains(start.Url) && walked.Contains(start.Url)) continue;
            var hops = new List<string> { start.Url };
            var url = start.RedirectUrl;
            var loop = false;
            while (url is not null)
            {
                loop = hops.Contains(url);
                hops.Add(url);
                if (loop) break;
                url = next.GetValueOrDefault(url)?.RedirectUrl;
            }
            walked.UnionWith(hops);
            if (loop) yield return new("redirect-loop", start.Id, start.Url, new { hops });
            else if (hops.Count > 2) yield return new("redirect-chain", start.Id, start.Url, new { hops, finalUrl = hops[^1] });
        }
    }

    /// <summary>The start page and one page of each address shape, ten at most.</summary>
    public static List<AuditPage> SpeedSample(IEnumerable<AuditPage> pages, string startUrl)
    {
        var good = pages.Where(p => p is { FetchClass: "ok", StatusCode: >= 200 and < 300 }).ToList();
        var start = good.FirstOrDefault(p => p.Url == startUrl) ?? good.FirstOrDefault(p => Urls.Loose(p.Url) == Urls.Loose(startUrl));
        return good.OrderByDescending(p => p == start).DistinctBy(p => Urls.Template(p.Url)).Take(10).ToList();
    }
}
