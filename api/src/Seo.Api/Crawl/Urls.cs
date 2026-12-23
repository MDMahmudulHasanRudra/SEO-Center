using System.Text.RegularExpressions;

namespace Seo.Api.Crawl;

/// <summary>Which addresses count as the same page, the same site, or a page at all.</summary>
public static partial class Urls
{
    static readonly HashSet<string> Tracking = ["_pos", "_sid", "_ss", "_kx", "srsltid", "fbclid", "gclid", "gbraid", "wbraid", "dclid", "msclkid", "mc_cid", "mc_eid"];
    [GeneratedRegex(@"\.(?:jpe?g|png|gif|webp|avif|svg|ico|bmp|tiff?|heic|woff2?|ttf|otf|eot|mp4|webm|m4v|mov|avi|mp3|wav|ogg|m4a|flac|css|js|mjs|json|xml|txt|map|zip|gz|tgz|tar|rar|7z|dmg|exe|pdf|docx?|xlsx?|pptx?)$", RegexOptions.IgnoreCase)] private static partial Regex NotAPage();
    [GeneratedRegex(@"^/(?:[a-z]{2}(?:-[a-z]{2})?/)?(?:customer_authentication/|customer_identity/|discount/|password(?:/|$))", RegexOptions.IgnoreCase)] private static partial Regex ShopifyInternal();

    /// <summary>One spelling per page: no fragment, no tracking parameters, parameters in order.</summary>
    public static string? Normalize(string url, string? page = null, bool keepTracking = false)
    {
        Uri? uri;
        if (page is null ? !Uri.TryCreate(url.Trim(), UriKind.Absolute, out uri) : !Uri.TryCreate(new Uri(page), url.Trim(), out uri)) return null;
        if (uri.Scheme is not ("http" or "https") || uri.Host == "") return null;
        var query = string.Join('&', uri.Query.TrimStart('?').Split('&', StringSplitOptions.RemoveEmptyEntries)
            .Select(p => (Pair: p, Name: p.Split('=')[0])).Where(p => keepTracking || !Tracking.Contains(p.Name) && !p.Name.StartsWith("utm_"))
            .OrderBy(p => p.Name, StringComparer.Ordinal).Select(p => p.Pair));
        return $"{uri.Scheme}://{uri.IdnHost.ToLowerInvariant()}{(uri.IsDefaultPort ? "" : ":" + uri.Port)}{uri.AbsolutePath}{(query == "" ? "" : "?" + query)}";
    }

    /// <summary>Same site, treating www and an upgrade from http to https as no difference.</summary>
    public static bool SameSite(string url, string origin)
    {
        if (!Uri.TryCreate(url, UriKind.Absolute, out var a) || !Uri.TryCreate(origin, UriKind.Absolute, out var b)) return false;
        if (Core.Targets.WithoutWww(a.IdnHost.ToLowerInvariant()) != Core.Targets.WithoutWww(b.IdnHost.ToLowerInvariant())) return false;
        return a.Scheme == b.Scheme ? a.Port == b.Port : b.Scheme == "http" && a.Scheme == "https" && b.Port == 80 && a.Port == 443;
    }

    public static bool LooksLikePage(string url, bool shopify) =>
        Uri.TryCreate(url, UriKind.Absolute, out var uri) && !NotAPage().IsMatch(uri.AbsolutePath) && !uri.AbsolutePath.StartsWith("/cdn-cgi/") && !(shopify && ShopifyInternal().IsMatch(uri.AbsolutePath));

    /// <summary>Ignores scheme, www and a closing slash. For matching a start URL to the page that was crawled.</summary>
    public static string Loose(string url) => Uri.TryCreate(url, UriKind.Absolute, out var u) ? Core.Targets.WithoutWww(u.IdnHost.ToLowerInvariant()) + u.AbsolutePath.TrimEnd('/') + u.Query : url;

    /// <summary>The shape of a path, such as /products/:slug. One page per shape gets a speed test.</summary>
    public static string Template(string url) => "/" + string.Join('/', new Uri(url).AbsolutePath.Split('/', StringSplitOptions.RemoveEmptyEntries).Select(s =>
        s.All(char.IsAsciiDigit) ? ":id" : Guid.TryParse(s, out _) ? ":uuid" : DateOnly.TryParseExact(s, "yyyy-MM-dd", out _) ? ":date" : s.Count(c => c == '-') > 1 ? ":slug" : s));

    public static string? PathPrefix(string url) => Uri.TryCreate(url, UriKind.Absolute, out var u) && u.AbsolutePath.TrimEnd('/') is { Length: > 0 } p ? p : null;
    public static bool Within(string url, string prefix) => Uri.TryCreate(url, UriKind.Absolute, out var u) && (u.AbsolutePath == prefix || u.AbsolutePath.StartsWith(prefix + "/"));

    /// <summary>Path patterns as robots.txt writes them: * for anything, a closing $ for the exact end.</summary>
    public static bool PatternMatches(string pattern, string path)
    {
        var anchored = pattern.EndsWith('$');
        var parts = (anchored ? pattern[..^1] : pattern).Split('*');
        if (!path.StartsWith(parts[0], StringComparison.Ordinal)) return false;
        var at = parts[0].Length;
        for (var i = 1; i < parts.Length; i++)
        {
            if (anchored && i == parts.Length - 1) return path.Length - parts[i].Length >= at && path.EndsWith(parts[i], StringComparison.Ordinal);
            var found = path.IndexOf(parts[i], at, StringComparison.Ordinal);
            if (found < 0) return false;
            at = found + parts[i].Length;
        }
        return !anchored || at == path.Length;
    }

    public static string? ExcludedBy(IEnumerable<string> patterns, string url) => Uri.TryCreate(url, UriKind.Absolute, out var u) ? patterns.FirstOrDefault(p => PatternMatches(p, u.PathAndQuery)) : null;
}

/// <summary>robots.txt rules for one crawler (ours unless named). The longest matching rule wins, and a tie allows.</summary>
public class Robots
{
    public record Rule(bool Allow, string Path, string Line, int LineNumber);
    readonly List<Rule> rules = [];
    public List<string> Sitemaps { get; } = [];
    /// <summary>The user-agent name whose rules were taken: the crawler's own, "*", or null when no group applies.</summary>
    public string? Group { get; }

    public Robots(string? text, string? agent = null)
    {
        var groups = new List<(HashSet<string> Agents, List<Rule> Rules)>();
        var naming = false;
        var number = 0;
        foreach (var raw in (text ?? "").TrimStart('\uFEFF').Split('\n'))
        {
            number++;
            var line = raw.Split('#')[0];
            if (line.IndexOf(':') is var colon && colon < 1) continue;
            var (field, value) = (line[..colon].Trim().ToLowerInvariant(), line[(colon + 1)..].Trim());
            if (field == "sitemap") { Sitemaps.Add(value); continue; }
            if (field == "user-agent")
            {
                if (!naming) groups.Add(([], []));
                // Google ignores a version or a trailing star after the name ("googlebot/2.1", "googlebot*").
                var name = value.ToLowerInvariant().Split('/')[0];
                groups[^1].Agents.Add(name.Length > 1 ? name.TrimEnd('*').Trim() : name);
                naming = true;
            }
            else if (field is "allow" or "disallow" && groups.Count > 0)
            {
                naming = false;
                if (value != "") groups[^1].Rules.Add(new(field == "allow", value, line.Trim(), number));
            }
        }
        var me = (agent ?? PublicWeb.Agent.Split('/')[0]).ToLowerInvariant();
        var mine = groups.Where(g => g.Agents.Contains(me)).ToList();
        if (mine.Count == 0) { me = "*"; mine = groups.Where(g => g.Agents.Contains("*")).ToList(); }
        Group = mine.Count > 0 ? me : null;
        foreach (var group in mine) rules.AddRange(group.Rules);
    }

    /// <summary>The rule that decides an address, or null when none mentions it (which means allowed).</summary>
    public Rule? Deciding(string url) => !Uri.TryCreate(url, UriKind.Absolute, out var uri) ? null :
        rules.Where(r => Urls.PatternMatches(r.Path, uri.PathAndQuery)).OrderByDescending(r => r.Path.Length).ThenByDescending(r => r.Allow).FirstOrDefault();

    public bool Allows(string url) => Uri.TryCreate(url, UriKind.Absolute, out _) && (Deciding(url)?.Allow ?? true);
}
