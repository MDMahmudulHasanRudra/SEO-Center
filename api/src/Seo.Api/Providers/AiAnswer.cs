using System.Text;
using System.Text.Json.Nodes;
using System.Text.RegularExpressions;
using Seo.Api.Core;

namespace Seo.Api.Providers;

public record Citation(string Url, string Domain, string? Title, int Position);
public record Span(int Start, int End);

/// <summary>One AI product's answer: what it said and which pages it cited.</summary>
public partial record AiAnswer(string? Markdown, string Text, List<Citation> Citations, string? CollectedAt)
{
    [GeneratedRegex(@"(?<!!)\[(?:[^\[\]]|\[[^\]]*\])*\]\((https?://[^)\s]+)\)")] private static partial Regex Link();
    [GeneratedRegex(@"\[((?:[^\[\]]|\[[^\]]*\])*)\]\((https?://[^)\s]+)\)")] private static partial Regex LabelledLink();
    [GeneratedRegex(@"\[!\[([^\]]*)\]\([^)\s]*\)\]\([^)\s]*\)\s*")] private static partial Regex ProductCard();
    [GeneratedRegex(@"!\[[^\]]*\]\([^)\s]*\)")] private static partial Regex Image();
    [GeneratedRegex(@"\*\*|__|`")] private static partial Regex Emphasis();
    [GeneratedRegex(@"^#{1,6}\s+", RegexOptions.Multiline)] private static partial Regex Heading();
    [GeneratedRegex(@"^(\s*)[*+-]\s+", RegexOptions.Multiline)] private static partial Regex Bullet();
    [GeneratedRegex(@"^https?://([a-z0-9-]+\.)*google\.com/", RegexOptions.IgnoreCase)] private static partial Regex Google();
    [GeneratedRegex(@"(?:https?://|www\.)[^\s<>]+|[\p{L}\p{N}._%+-]+@[\p{L}\p{N}.-]+\.[\p{L}]{2,}", RegexOptions.IgnoreCase | RegexOptions.CultureInvariant)] private static partial Regex Address();

    /// <summary>Reads what DataForSEO collected from a consumer site. No result means the page gave no answer.</summary>
    public static AiAnswer FromSite(JsonNode? result, string engine)
    {
        if (result is null) return new(null, "", [], null);
        string? markdown;
        List<JsonNode> sources;
        if (engine is "google_ai_overview" or "google_ai_mode")
        {
            var overview = DataForSeo.Items(result).FirstOrDefault(i => i["type"].Text() == "ai_overview");
            markdown = overview?["markdown"].Text() is { Length: > 0 } text ? WithProducts(text, overview["items"].List()) : null;
            sources = [.. overview?["references"].List() ?? [], .. (overview?["items"].List() ?? []).SelectMany(i => i["references"].List())];
            if (markdown is not null) sources.AddRange(Link().Matches(markdown).Select(m => m.Groups[1].Value).Where(u => !Google().IsMatch(u)).Select(u => (JsonNode)new JsonObject { ["url"] = u }));
        }
        else (markdown, sources) = (result["markdown"].Text(), [.. result["sources"].List()]);
        return Build(markdown, sources, DateTime.TryParse(result["datetime"].Text(), null, System.Globalization.DateTimeStyles.AdjustToUniversal | System.Globalization.DateTimeStyles.AssumeUniversal, out var at) ? Clock.Iso(at) : null);
    }

    /// <summary>Reads a model API's answer.</summary>
    public static AiAnswer FromModel(JsonNode? result)
    {
        var sections = Sections(result).ToList();
        return Build(string.Join("\n\n", sections.Select(s => s["text"].Text()).Where(t => !string.IsNullOrEmpty(t))), [.. sections.SelectMany(s => s["annotations"].List())], null);
    }
    public static IEnumerable<JsonNode> Sections(JsonNode? result) => DataForSeo.Items(result).Where(i => i["type"].Text() == "message").SelectMany(i => i["sections"].List());

    static AiAnswer Build(string? markdown, List<JsonNode> sources, string? collectedAt)
    {
        // Postgres text columns refuse NUL characters.
        markdown = markdown?.Replace("\0", "");
        var text = markdown is null ? "" : Plain(markdown);
        var empty = string.IsNullOrWhiteSpace(text);
        return new(empty ? null : markdown, empty ? "" : text, Cited(sources), collectedAt);
    }

    static string WithProducts(string markdown, IEnumerable<JsonNode> parts)
    {
        foreach (var part in parts.Where(p => p["type"].Text() == "ai_overview_shopping"))
        {
            if (part["markdown"].Text() is not { Length: > 0 } cards || ProductCard().Replace(cards, "") is not { Length: > 0 } bare) continue;
            var (products, card) = (part["items"].List().ToList(), 0);
            var named = ProductCard().Replace(cards, m =>
            {
                var product = products.ElementAtOrDefault(card++);
                return $"**{product?["title"].Text() ?? m.Groups[1].Value}**{(product?["seller"].Text() is { Length: > 0 } seller ? $" · {seller}" : "")}\n\n";
            });
            var at = markdown.IndexOf(bare, StringComparison.Ordinal);
            if (at >= 0) markdown = markdown[..at] + named + markdown[(at + bare.Length)..];
        }
        return markdown;
    }

    /// <summary>The answer as prose. Small citation links such as [1] or [site.com] are dropped, real link texts stay.</summary>
    public static string Plain(string markdown)
    {
        var text = LabelledLink().Replace(Image().Replace(markdown, ""), m => IsCitationMark(m.Groups[1].Value, m.Groups[2].Value) ? "" : m.Groups[1].Value);
        return Bullet().Replace(Heading().Replace(Emphasis().Replace(text, ""), ""), "$1");
    }

    static bool IsCitationMark(string label, string url)
    {
        if (label.StartsWith('[')) label = label[1..];
        if (label.EndsWith(']')) label = label[..^1];
        label = label.Trim().ToLowerInvariant();
        return label != "" && label.All(char.IsAsciiDigit) || Uri.TryCreate(url, UriKind.Absolute, out var uri) && Targets.WithoutWww(label) == Targets.WithoutWww(uri.Host.ToLowerInvariant());
    }

    static List<Citation> Cited(IEnumerable<JsonNode> sources)
    {
        var found = new List<Citation>();
        foreach (var source in sources)
        {
            if (Clean((source as JsonObject)?["url"].Text()) is not { } uri) continue;
            var (url, title) = (uri.AbsoluteUri, source["title"].Text()?.Replace("\0", ""));
            var known = found.FindIndex(c => c.Url == url);
            if (known < 0) found.Add(new(url, uri.IdnHost, title, found.Count + 1));
            else if (found[known].Title is null) found[known] = found[known] with { Title = title };
        }
        return found;
    }

    static Uri? Clean(string? url)
    {
        if (url is null || !Uri.TryCreate(url, UriKind.Absolute, out var uri) || uri.Scheme is not ("http" or "https") || uri.UserInfo != "") return null;
        var kept = uri.Query.TrimStart('?').Split('&', StringSplitOptions.RemoveEmptyEntries).Where(p => p.Split('=')[0].ToLowerInvariant() is var name && !name.StartsWith("utm_") && name is not ("gclid" or "fbclid" or "msclkid"));
        return new UriBuilder(uri) { Fragment = "", Query = string.Join('&', kept), Port = uri.IsDefaultPort ? -1 : uri.Port }.Uri;
    }

    /// <summary>Where any of these names stand in the text. Accents don't matter; addresses and parts of words don't count.</summary>
    public static List<Span> Mentions(string text, IEnumerable<string> names)
    {
        var prose = Address().Replace(text, m => new string(' ', m.Length));
        var flat = new StringBuilder();
        List<int> starts = [], ends = [];
        var offset = 0;
        foreach (var rune in prose.EnumerateRunes())
        {
            var parts = rune.ToString().Normalize(NormalizationForm.FormD);
            flat.Append(parts);
            foreach (var _ in parts) { starts.Add(offset); ends.Add(offset + rune.Utf16SequenceLength); }
            offset += rune.Utf16SequenceLength;
        }
        var found = new HashSet<Span>();
        foreach (var name in names.Select(n => n.Trim()).Where(n => n.Length >= 2).Distinct())
        {
            var words = name.Normalize(NormalizationForm.FormD).Split((char[]?)null, StringSplitOptions.RemoveEmptyEntries).Select(Regex.Escape);
            foreach (Match m in Regex.Matches(flat.ToString(), $@"(?<![\p{{L}}\p{{M}}\p{{N}}_]){string.Join(@"\s+", words)}(?![\p{{L}}\p{{M}}\p{{N}}_])", RegexOptions.IgnoreCase | RegexOptions.CultureInvariant))
                found.Add(new(starts[m.Index], ends[m.Index + m.Length - 1]));
        }
        var ordered = found.OrderBy(s => s.Start).ThenByDescending(s => s.End).ToList();
        return ordered.Where((s, i) => !ordered.Take(i).Any(o => o.Start <= s.Start && o.End >= s.End)).ToList();
    }
}
