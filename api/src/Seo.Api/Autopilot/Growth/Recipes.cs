using System.Text.Json;
using System.Text.RegularExpressions;
using Seo.Api.Providers;

namespace Seo.Api.Autopilot.Growth;

/// <summary>A page's numbers from Search Console over one stretch of time.</summary>
public record Numbers(double Clicks, double Impressions, double Position)
{
    public double Ctr => Impressions > 0 ? Clicks / Impressions : 0;
}

/// <summary>The rules of the daily improvements, with no outside calls.</summary>
public static partial class Recipes
{
    public static readonly string[] Titles = ["title", "missing-meta", "duplicate-title", "duplicate-description"];
    public static readonly string[] All = [.. Titles, "internal-link", "schema"];
    public const int MostADay = 5, DaysBetween = 42, MostWaiting = 10;

    /// <summary>The same page however it is written.</summary>
    public static string Key(string url) => Uri.TryCreate(url, UriKind.Absolute, out var u) ? (u.Host.StartsWith("www.") ? u.Host[4..] : u.Host) + u.PathAndQuery.TrimEnd('/') : url;
    public static string Path(string url) => Uri.TryCreate(url, UriKind.Absolute, out var u) ? u.AbsolutePath is "/" ? "the home page" : Uri.UnescapeDataString(u.AbsolutePath) : url;

    public static Numbers Sum(IEnumerable<SearchRow> rows)
    {
        var list = rows.ToList();
        var seen = list.Sum(r => r.Impressions);
        return new(list.Sum(r => r.Clicks), seen, seen > 0 ? list.Sum(r => (r.Position ?? 0) * r.Impressions) / seen : 0);
    }

    static string Squash(string text) => new(text.ToLowerInvariant().Where(char.IsLetterOrDigit).ToArray());
    /// <summary>Searches for the business by name say nothing about how good a title is.</summary>
    public static bool Brand(string query, string domain, string business)
    {
        var squashed = Squash(query);
        return new[] { Squash(domain.StartsWith("www.") ? domain[4..].Split('.')[0] : domain.Split('.')[0]), Squash(business) }.Any(name => name.Length >= 3 && squashed.Contains(name));
    }

    public record Weak(string Url, string Query, Numbers Numbers, double Usual);

    /// <summary>Position 4 to 15, seen often, and clicked less than 60% as often as this site's other pages at that position.</summary>
    /// <param name="rows">By query and page, brand searches already left out.</param>
    public static List<Weak> LowClicks(IEnumerable<SearchRow> rows)
    {
        var pages = rows.Where(r => r.Keys is [_, _]).GroupBy(r => r.Keys![1]).Select(g => (Url: g.Key, Query: g.OrderByDescending(r => r.Impressions).First().Keys![0], Numbers: Sum(g))).ToList();
        var found = new List<Weak>();
        foreach (var page in pages.Where(p => p.Numbers.Impressions >= 200 && p.Numbers.Position is >= 3.5 and <= 15.5))
        {
            var peers = pages.Where(p => p.Url != page.Url && p.Numbers.Impressions >= 50 && Math.Abs(p.Numbers.Position - page.Numbers.Position) <= 1.5).Select(p => p.Numbers.Ctr).Order().ToList();
            if (peers.Count < 3) continue;
            var usual = peers.Count % 2 == 1 ? peers[peers.Count / 2] : (peers[peers.Count / 2 - 1] + peers[peers.Count / 2]) / 2;
            if (page.Numbers.Ctr < usual * 0.6) found.Add(new(page.Url, page.Query, page.Numbers, usual));
        }
        return found.OrderByDescending(w => w.Numbers.Impressions * (w.Usual - w.Numbers.Ctr)).ToList();
    }

    public record Falling(string Url, double Before, double Now, string Reason);

    /// <summary>Clicks down by 30% or more against the four weeks before, with the likely reason.</summary>
    public static List<Falling> Fallen(IEnumerable<SearchRow> now, IEnumerable<SearchRow> before)
    {
        var current = now.Where(r => r.Key is not null).ToDictionary(r => r.Key!);
        var found = new List<Falling>();
        foreach (var old in before.Where(r => r.Key is not null && r.Clicks >= 20))
        {
            var row = current.GetValueOrDefault(old.Key!);
            var clicks = row?.Clicks ?? 0;
            if (clicks > old.Clicks * 0.7) continue;
            var reason = (row?.Impressions ?? 0) < old.Impressions * 0.7 ? "Google showed it much less often: fewer people searched, or the page dropped out for some searches"
                : (row?.Position ?? 0) - (old.Position ?? 0) >= 2 ? $"it moved down in Google (from place {old.Position:0.#} to {row!.Position:0.#}); newer facts on the page may help"
                : "people still see it in Google but click it less; the title may no longer fit";
            found.Add(new(old.Key!, old.Clicks, clicks, reason));
        }
        return found.OrderByDescending(f => f.Before - f.Now).ToList();
    }

    [GeneratedRegex("""<!--.*?-->|<(?:"[^"]*"|'[^']*'|[^'">])*>""", RegexOptions.Singleline)] private static partial Regex Tag();
    static readonly string[] NoLinkIn = ["a", "h1", "h2", "h3", "h4", "h5", "h6", "button", "script", "style", "code", "pre", "figcaption", "label", "textarea", "select"];

    /// <summary>Wraps the first fitting words of a paragraph or list item in a link, and changes not one other character. Null when they are nowhere.</summary>
    public static (string Html, string Words)? AddLink(string html, string target, IEnumerable<string> phrases)
    {
        foreach (var phrase in phrases.Select(p => p.Trim()).Where(p => p.Length >= 4))
        {
            var wanted = new Regex($@"(?<![\p{{L}}\p{{M}}\p{{N}}]){Regex.Escape(phrase)}(?![\p{{L}}\p{{M}}\p{{N}}])", RegexOptions.IgnoreCase);
            var (from, forbidden, inText, shortcode) = (0, 0, 0, 0);
            foreach (var tag in Tag().Matches(html).Cast<Match?>().Append(null))
            {
                var text = html[from..(tag?.Index ?? html.Length)];
                if (forbidden == 0 && inText > 0)
                    foreach (Match match in wanted.Matches(text))
                    {
                        // Inside [a shortcode] a link would break it.
                        var before = text[..match.Index];
                        if (shortcode + before.Count(c => c == '[') - before.Count(c => c == ']') > 0) continue;
                        var at = from + match.Index;
                        return ($"{html[..at]}<a href=\"{System.Net.WebUtility.HtmlEncode(target)}\">{match.Value}</a>{html[(at + match.Length)..]}", match.Value);
                    }
                shortcode = Math.Max(0, shortcode + text.Count(c => c == '[') - text.Count(c => c == ']'));
                if (tag is null) break;
                from = tag.Index + tag.Length;
                if (tag.Value.StartsWith("<!") || tag.Value.EndsWith("/>")) continue;
                var closing = tag.Value.StartsWith("</");
                var name = new string(tag.Value.Skip(closing ? 2 : 1).TakeWhile(char.IsLetterOrDigit).ToArray()).ToLowerInvariant();
                if (NoLinkIn.Contains(name)) forbidden = Math.Max(0, forbidden + (closing ? -1 : 1));
                else if (name is "p" or "li") inText = Math.Max(0, inText + (closing ? -1 : 1));
            }
        }
        return null;
    }

    static readonly JsonSerializerOptions Ld = new() { DefaultIgnoreCondition = System.Text.Json.Serialization.JsonIgnoreCondition.WhenWritingNull };
    static string Digits(string text) => new(text.Where(char.IsDigit).ToArray());

    /// <summary>Who runs the website, built only from what a visitor can read on the page. Never ratings or reviews.</summary>
    public static (string Json, string Type)? Organization(LivePage home, string business, string? phone, string? address)
    {
        var page = Squash(home.Title + " " + home.All);
        if (Squash(business).Length < 3 || !page.Contains(Squash(business))) return null;
        var shownAddress = Squash(address ?? "").Length >= 8 && page.Contains(Squash(address!)) ? address!.Trim() : null;
        var shownPhone = Digits(phone ?? "").Length >= 7 && Digits(home.All).Contains(Digits(phone!)) ? phone!.Trim() : null;
        var type = shownAddress is null ? "Organization" : "LocalBusiness";
        // The default writer escapes < and >, so no value can end the script element it is put in.
        return (JsonSerializer.Serialize(new Dictionary<string, object?> { ["@context"] = "https://schema.org", ["@type"] = type, ["name"] = business.Trim(), ["url"] = home.Url, ["telephone"] = shownPhone, ["address"] = shownAddress }, Ld), type);
    }

    public static string? Article(LivePage page) => page.H1.Length is < 5 or > 110 ? null
        : JsonSerializer.Serialize(new Dictionary<string, object?> { ["@context"] = "https://schema.org", ["@type"] = "Article", ["headline"] = page.H1, ["mainEntityOfPage"] = page.Url }, Ld);

    /// <summary>Text cut at a word, never longer than <paramref name="max"/>.</summary>
    public static string Cut(string text, int max)
    {
        if (text.Length <= max) return text.Trim();
        var end = text.LastIndexOf(' ', max);
        return text[..(end > 0 ? end : max)].TrimEnd(' ', ',', ';', ':', '-', '|');
    }

    /// <summary>A title made only of the page's own heading and the business name.</summary>
    public static string? PlainTitle(LivePage page, string business)
    {
        var heading = page.H1 != "" ? page.H1 : page.Title;
        if (heading.Length < 3) return null;
        var full = business != "" && !heading.Contains(business, StringComparison.OrdinalIgnoreCase) ? $"{heading} | {business}" : heading;
        var title = full.Length <= 60 ? full : Cut(heading, 60);
        return title.Length >= 10 ? title : null;
    }

    /// <summary>The first words of the page itself.</summary>
    public static string? PlainDescription(LivePage page)
    {
        var text = page.H1 != "" && page.Text.StartsWith(page.H1) ? page.Text[page.H1.Length..].TrimStart(' ', '.', ':', '-', '|') : page.Text;
        if (text.Length < 50) return null;
        if (text.Length <= 155) return text;
        var sentence = text.LastIndexOfAny(['.', '!', '?', '।'], 154);
        return sentence >= 70 ? text[..(sentence + 1)] : Cut(text, 154) + "…";
    }

    /// <summary>Did the change help, judged against the rest of the site over the same days. Null when there is too little to tell.</summary>
    public static (string Verdict, string Text)? Judge(bool title, Numbers before, Numbers after, Numbers siteBefore, Numbers siteAfter)
    {
        if (before.Impressions < 100 || after.Impressions < 100) return null;
        if (title && Math.Abs(after.Position - before.Position) > 1) return ("none", "No clear effect: the page's place in Google moved, so the clicks can't be compared.");
        var (was, now, rest) = title ? (before.Ctr, after.Ctr, siteBefore.Ctr > 0 && siteAfter.Ctr > 0 ? siteAfter.Ctr / siteBefore.Ctr : 1)
            : (before.Clicks, after.Clicks, siteBefore.Clicks > 0 && siteAfter.Clicks > 0 ? siteAfter.Clicks / siteBefore.Clicks : 1);
        var change = was > 0 ? now / was / rest : now > 0 ? 2 : 1;
        var shown = title ? $"{before.Ctr * 100:0.#}% → {after.Ctr * 100:0.#}% of people who saw it clicked" : $"{before.Clicks:0} → {after.Clicks:0} visits from Google in four weeks";
        // With a handful of clicks, one more or less is chance.
        if (change <= (title ? 0.85 : 0.8) && before.Clicks >= 10) return ("hurt", $"Did worse than the rest of your website ({shown}).");
        if (change >= (title ? 1.15 : 1.2) && after.Clicks >= 10) return ("helped", $"Helped: better than the rest of your website ({shown}).");
        return ("none", $"No clear effect ({shown}).");
    }
}
