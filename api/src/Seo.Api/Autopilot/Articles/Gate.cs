using System.Text.RegularExpressions;

namespace Seo.Api.Autopilot.Articles;

/// <param name="Facts">What the owner said is true.</param>
/// <param name="Sold">What the owner sells and offers, also in their words.</param>
/// <param name="Pages">Text of pages fetched from the owner's website.</param>
public record GateInput(string Topic, string Title, string Description, string Body, string Language, string[] Facts, string[] Sold, string[] Pages, string? Domain);
/// <param name="Blocking">True when not even the owner may publish it as it is.</param>
public record Failed(string Text, bool Blocking = false);

/// <summary>The quality gate. Any failure holds the article; the owner reads why.</summary>
public static partial class ArticleGate
{
    // Latin words on word edges; Bangla has no usable \b, so its words are matched anywhere.
    [GeneratedRegex(@"\b(guarantee[ds]?|guaranteed|number one|award[- ]winning|awards?|testimonials?|our (customers|clients|patients) (say|love)|we have helped|in my experience|i (tested|tried)|five[- ]star|5[- ]star|rated)\b|#\s?1\b|গ্যারান্টি|গ্যারান্টী|শতভাগ নিশ্চয়তা|পুরস্কারপ্রাপ্ত|১ নম্বর", RegexOptions.IgnoreCase)]
    private static partial Regex Claims();
    [GeneratedRegex(@"\b(cures?|diagnos\w+|prescri\w+|dosage|invest(ment)? advice|you should invest|legal advice|lawsuit|tax advice)\b", RegexOptions.IgnoreCase)]
    private static partial Regex Advice();
    [GeneratedRegex(@"as an ai|language model|lorem ipsum|\[(?![^\]\n]*\]\()|\{|\}|\bTODO\b|\bTBD\b|\bXX+\b|insert (your|the)", RegexOptions.IgnoreCase)]
    private static partial Regex Placeholder();
    [GeneratedRegex(@"\p{Nd}+(?:[.,]\p{Nd}+)*")] private static partial Regex Number();
    [GeneratedRegex(@"(https?://|www\.)[^\s)\]]+|[\w.+-]+@[\w-]+\.[\w.]+", RegexOptions.IgnoreCase)] private static partial Regex Address();

    static string Digits(string text) => string.Concat(text.Select(c => char.IsDigit(c) ? (char)('0' + (int)char.GetNumericValue(c)) : c));
    static IEnumerable<string> Numbers(string text) => Number().Matches(Digits(text)).Select(m => m.Value.Replace(",", ""));

    public static List<Failed> Check(GateInput a)
    {
        var failed = new List<Failed>();
        var shown = ArticleText.Plain(a.Body);
        var all = $"{a.Title}\n{a.Description}\n{shown}";
        var known = string.Join("\n", [.. a.Facts, .. a.Sold, .. a.Pages]);
        var words = ArticleText.Words(shown);

        if (a.Facts.Count(f => !string.IsNullOrWhiteSpace(f)) < 2) failed.Add(new("It needs at least two true facts about your business.", true));
        if (Claims().Matches(all).Select(m => m.Value).FirstOrDefault() is { } claim) failed.Add(new($"It makes a claim we never publish: “{claim}” (promises, awards, reviews or ratings).", true));
        if (Placeholder().IsMatch(all)) failed.Add(new("It still has placeholder or computer-written filler text.", true));
        if (Advice().Match(all) is { Success: true } advice) failed.Add(new($"It reads like health, money or legal advice (“{advice.Value}”). Check it yourself first."));
        var numbers = Numbers(known).ToHashSet();
        if (Numbers(all).Where(n => !numbers.Contains(n)).Distinct().Take(5).ToList() is { Count: > 0 } unknown)
            failed.Add(new($"These numbers are not in your facts or on your website: {string.Join(", ", unknown)}."));
        if (Address().Matches(all).Select(m => m.Value.TrimEnd('.', ',')).FirstOrDefault(u => !known.Contains(u, StringComparison.OrdinalIgnoreCase)) is { } address)
            failed.Add(new($"It mentions an address we do not know: {address}."));
        if (ArticleText.Links(a.Body).Any(u => !ArticleText.Own(u, a.Domain))) failed.Add(new("It links to another website. Articles link only to your own pages.", true));
        var links = ArticleText.Links(a.Body).Count();
        if (a.Pages.Length > 0 && links is 0 or > 5) failed.Add(new("It should link to between one and five of your own pages."));
        if (words.Count < 150) failed.Add(new("It is too short to be useful."));
        var topic = ArticleText.Meaning(a.Topic);
        if (topic.Count > 0 && !topic.Overlaps(ArticleText.Meaning(string.Join(' ', words.Take(100))))) failed.Add(new("The first 100 words do not answer the question."));
        var phrase = ArticleText.Words(a.Topic);
        if (phrase.Count > 0 && words.Count > 0)
        {
            var times = Enumerable.Range(0, Math.Max(0, words.Count - phrase.Count + 1)).Count(i => words.Skip(i).Take(phrase.Count).SequenceEqual(phrase));
            if (times > 3 && (double)times * phrase.Count / words.Count > 0.025) failed.Add(new("The same phrase is repeated too often."));
        }
        var mine = Shingles(shown);
        if (mine.Count > 0 && a.Pages.Any(p => (double)mine.Intersect(Shingles(p)).Count() / mine.Count >= 0.2))
            failed.Add(new("It repeats too much of a page you already have."));
        var letters = shown.Where(char.IsLetter).ToList();
        var bangla = letters.Count(c => c is >= '\u0980' and <= '\u09FF');
        if (letters.Count > 0 && (a.Language == "bn" ? bangla < letters.Count / 2 : bangla > letters.Count / 2))
            failed.Add(new("It is not written in your website's language.", true));
        return failed;
    }

    static HashSet<string> Shingles(string text)
    {
        var words = ArticleText.Words(text);
        return [.. Enumerable.Range(0, Math.Max(0, words.Count - 4)).Select(i => string.Join(' ', words.Skip(i).Take(5)))];
    }
}
