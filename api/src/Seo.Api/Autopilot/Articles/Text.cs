using System.Net;
using System.Text;
using System.Text.RegularExpressions;

namespace Seo.Api.Autopilot.Articles;

/// <summary>Words, ideas that are the same idea, and turning the editable text into HTML.</summary>
public static partial class ArticleText
{
    static readonly HashSet<string> Filler = ["a", "an", "the", "of", "in", "on", "for", "to", "and", "or", "is", "are", "do", "does", "you", "your", "my", "i", "we", "with", "at", "by",
        "how", "what", "why", "when", "where", "which", "who", "can", "should", "best", "top", "near", "me", "vs", "from", "much", "it", "be"];

    [GeneratedRegex(@"[\p{L}\p{M}\p{N}]+")] private static partial Regex Word();
    public static List<string> Words(string text) => [.. Word().Matches(text.ToLowerInvariant()).Select(m => m.Value)];

    /// <summary>The words that carry the meaning, without places and plural endings.</summary>
    public static HashSet<string> Meaning(string text, IEnumerable<string>? places = null)
    {
        var where = (places ?? []).SelectMany(Words).ToHashSet();
        return [.. Words(text).Where(w => !Filler.Contains(w) && !where.Contains(w)).Select(w => w.Length > 3 && w.EndsWith('s') && !w.EndsWith("ss") ? w[..^1] : w)];
    }

    public static string Key(string topic, IEnumerable<string>? places = null) => string.Join(' ', Meaning(topic, places).Order(StringComparer.Ordinal));

    /// <summary>One page per thing people want to know: never one per city or per spelling.</summary>
    public static bool Same(string a, string b)
    {
        var (x, y) = (a.Split(' ', StringSplitOptions.RemoveEmptyEntries), b.Split(' ', StringSplitOptions.RemoveEmptyEntries));
        var shared = x.Intersect(y).Count();
        return shared > 0 && shared >= 0.6 * x.Union(y).Count();
    }

    /// <summary>Areas the owner works in, as words to leave out when comparing ideas.</summary>
    public static IEnumerable<string> Places(Profile profile) => profile.Areas.SelectMany(a => new[] { a.Label, a.Country }).Append("bangladesh");

    [GeneratedRegex(@"\[([^\]\n]*)\]\((https?://[^\s)]+)\)")] private static partial Regex Link();

    /// <summary>"## Heading", "- item", [words](address) and paragraphs. Everything else is text. Only links to the owner's own site stay links.</summary>
    public static string Html(string body, string? domain)
    {
        var html = new StringBuilder();
        var list = false;
        foreach (var line in body.Split('\n').Select(l => l.Trim()))
        {
            var item = line.StartsWith("- ");
            if (list && !item) { html.Append("</ul>\n"); list = false; }
            if (line == "") continue;
            if (line.StartsWith("## ")) html.Append($"<h2>{Inline(line[3..], domain)}</h2>\n");
            else if (item) { if (!list) { html.Append("<ul>\n"); list = true; } html.Append($"<li>{Inline(line[2..], domain)}</li>\n"); }
            else html.Append($"<p>{Inline(line.TrimStart('#').Trim(), domain)}</p>\n");
        }
        if (list) html.Append("</ul>\n");
        return html.ToString();
    }

    public static bool Own(string url, string? domain) => domain is { Length: > 0 } && Uri.TryCreate(url, UriKind.Absolute, out var at)
        && LeadBook.Domain(url) is { } theirs && theirs == LeadBook.Domain(domain);

    static string Inline(string text, string? domain)
    {
        var (result, from) = (new StringBuilder(), 0);
        foreach (Match m in Link().Matches(text))
        {
            result.Append(WebUtility.HtmlEncode(text[from..m.Index]));
            var words = WebUtility.HtmlEncode(m.Groups[1].Value);
            result.Append(Own(m.Groups[2].Value, domain) ? $"<a href=\"{WebUtility.HtmlEncode(m.Groups[2].Value)}\">{words}</a>" : words);
            from = m.Index + m.Length;
        }
        return result.Append(WebUtility.HtmlEncode(text[from..])).ToString();
    }

    /// <summary>The text without link addresses, as a reader sees it.</summary>
    public static string Plain(string body) => Link().Replace(body, "$1");
    public static IEnumerable<string> Links(string body) => Link().Matches(body).Select(m => m.Groups[2].Value);
}
