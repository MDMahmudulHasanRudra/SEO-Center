using System.ComponentModel.DataAnnotations;
using System.Text;
using Seo.Api.Core;
using Seo.Api.Providers;

namespace Seo.Api.Features;

/// <summary>Keyword ideas that need no key: what search boxes suggest, and volumes a person brings from Keyword Planner.</summary>
public class KeywordIdeas(Suggest suggest, Wikipedia wikipedia, SearchConsole console, SavedKeywords saved, Cache cache)
{
    const string LanguagePattern = "^[a-z]{2,3}(-[A-Za-z]{2,4})?$";
    public record FindInput([Required, MaxLength(80)] string Seed, [Required, RegularExpression(LanguagePattern)] string LanguageCode, int LocationCode,
        [Required, AllowedValues("suggestions", "questions", "comparisons", "az")] string Group);
    public record Idea(string Keyword, string Group, int Strength, List<string> Sources, int? Impressions);
    public record Paused(string Source, DateTime? Until);
    public record TopicInput([Required, MaxLength(80)] string Seed, [Required, RegularExpression(LanguagePattern)] string LanguageCode);
    public record ImportInput([Required, MaxLength(4_000_000)] string File, int LocationCode, [Required, RegularExpression(LanguagePattern)] string LanguageCode);

    static string[] Words(string list) => [.. list.Split(' ').Select(KeywordData.Normalize)];
    static readonly string[] BnAsk = Words("কি কী কেন কিভাবে কীভাবে কখন কোথায় কত কোনটা"), BnAround = Words("জন্য দাম ভালো সেরা কাছে থেকে দিয়ে ছাড়া");
    static readonly string[] BnLetters = Words("অ আ ই উ এ ও ক খ গ ঘ চ ছ জ ঝ ট ড ত থ দ ধ ন প ফ ব ভ ম য র ল শ স হ");
    static readonly string[] Latin = [.. "abcdefghijklmnopqrstuvwxyz".Select(c => c.ToString())];
    static readonly string[] EnAsk = Words("how what why when where which who can is are"), EnAround = Words("for with without near to in");
    static readonly string[] Versus = ["vs", "versus", "or", "বনাম", "নাকি", "naki"];
    static readonly string[] AnywhereQuestion = [.. Words("how what why when where which who ki kivabe keno kothay koto"), .. BnAsk, KeywordData.Normalize("কোনটি")];
    static readonly string[] LeadingQuestion = ["can", "is", "are", "does", "do"];

    static bool Bangla(string text) => text.Any(c => c is >= '\u0980' and <= '\u09FF');

    /// <summary>The searches to type into the suggestion boxes for one group. A seed in Bangla letters gets Bangla words whatever language was picked.</summary>
    public static string[] Queries(string seed, string language, string group)
    {
        var s = KeywordData.Normalize(seed);
        var bangla = Bangla(s);
        var banglish = !bangla && language == "bn";
        var english = language.StartsWith("en", StringComparison.Ordinal);
        string[] After(IEnumerable<string> words) => [.. words.Select(w => $"{s} {w}")];
        return group switch
        {
            "suggestions" => [s, s + " ", .. After(bangla ? BnAround : banglish ? ["dam", "price in bangladesh", "er"] : english ? EnAround : [])],
            "questions" => bangla ? [.. After(BnAsk), $"{Words("কিভাবে")[0]} {s}"]
                : banglish ? [.. After(["ki", "keno", "kivabe", "koto"]), $"kivabe {s}"]
                : english ? [.. EnAsk.Select(w => $"{w} {s}")] : [],
            "comparisons" => After(bangla ? ["বনাম", "নাকি", "vs"] : banglish ? ["vs", "naki"] : english ? ["vs", "versus", "or", "and", "like"] : ["vs"]),
            _ => After(bangla ? BnLetters : Latin),
        };
    }

    /// <summary>Which heading a phrase belongs under, judged by whole words.</summary>
    public static string GroupOf(string phrase, string askedAs)
    {
        var words = phrase.Split(' ', StringSplitOptions.RemoveEmptyEntries).Select(w => w.Trim('?', '।', ',', '.')).ToArray();
        if (words.Any(Versus.Contains)) return "comparisons";
        if (words.Any(AnywhereQuestion.Contains) || words.Length > 0 && LeadingQuestion.Contains(words[0])) return "questions";
        return askedAs == "az" ? "az" : "suggestions";
    }

    /// <summary>0 to 100 from how high a phrase was offered and by how many search boxes. It says nothing about volume.</summary>
    public static int Strength(int bestPosition, int sources) => Math.Min(100, Math.Max(20, 60 - bestPosition * 4) + (sources - 1) * 20);

    [Rpc("keywordIdeas/find")]
    public async Task<object> Find(Ctx ctx, FindInput input, CancellationToken stop)
    {
        var seed = KeywordData.Normalize(input.Seed);
        if (seed == "") throw AppError.Invalid("Type a word or phrase first.");
        var country = KeywordData.Iso(input.LocationCode);
        var queries = Queries(seed, input.LanguageCode, input.Group);
        var found = new Dictionary<string, (int Best, HashSet<string> Sources)>();
        var (asked, answered) = (0, 0);

        async Task<List<(string Source, List<string> Phrases)>> Run(string source, IEnumerable<string> list)
        {
            var results = new List<(string, List<string>)>();
            foreach (var query in list)
            {
                Interlocked.Increment(ref asked);
                // A source that just failed to answer is not asked the rest.
                if (await suggest.Ask(source, query, input.LanguageCode, country, stop) is not { } phrases) break;
                Interlocked.Increment(ref answered);
                results.Add((source, phrases));
            }
            return results;
        }

        var sources = new List<string>();
        var (google, bing) = (await suggest.Paused("google") is null, await suggest.Paused("bing") is null);
        if (queries.Length > 0)
        {
            if (google) sources.Add("google");
            if (bing && (input.Group != "az" || !google)) sources.Add("bing");
            if (!google && !bing) sources.Add("duckduckgo");
            var runs = sources.Select(source => Run(source, queries)).ToList();
            if (google && input.Group == "suggestions") runs.Add(Run("youtube", [seed]));
            foreach (var (source, phrases) in (await Task.WhenAll(runs)).SelectMany(r => r))
                for (var i = 0; i < phrases.Count; i++)
                {
                    if (phrases[i] == seed) continue;
                    if (!found.TryGetValue(phrases[i], out var row)) row = (i, []);
                    row.Sources.Add(source);
                    found[phrases[i]] = (Math.Min(row.Best, i), row.Sources);
                }
        }

        var (connected, impressions) = await Impressions(ctx.ProjectId);
        var rows = found.Select(f => new Idea(f.Key, GroupOf(f.Key, input.Group), Strength(f.Value.Best, f.Value.Sources.Count), [.. f.Value.Sources.Order()],
                impressions.TryGetValue(f.Key, out var seen) ? seen : null))
            .OrderByDescending(r => r.Strength).ThenBy(r => r.Keyword, StringComparer.Ordinal).ToList();
        var paused = new List<Paused>();
        foreach (var host in new[] { "google", "bing", "duckduckgo" })
            if (await suggest.Paused(host) is { } pause) paused.Add(new(Suggest.Names[host], pause.Until));
        return new { Rows = rows, Paused = paused, Asked = asked, Answered = answered, SearchConsole = connected };
    }

    record Seen(Dictionary<string, int> Searches);

    /// <summary>The project's own Search Console impressions by search, over 28 days. Empty when not connected.</summary>
    async Task<(bool Connected, Dictionary<string, int> Searches)> Impressions(string projectId)
    {
        try
        {
            if (await console.Connection(projectId) is not { } connection) return (false, []);
            var key = Cache.Key("keyword-ideas:gsc", new { projectId, connection.SiteUrl });
            if (await cache.Get<Seen>(key) is { } hit) return (true, hit.Searches);
            var (start, end) = SearchConsole.Range("last_28_days");
            var rows = await console.Query(await console.Open(projectId), new(start, end, ["query"], RowLimit: SearchConsole.MaxRows));
            var searches = rows.Where(r => r.Key is not null).GroupBy(r => KeywordData.Normalize(r.Key!)).ToDictionary(g => g.Key, g => (int)g.Sum(r => r.Impressions));
            await cache.Set(key, new Seen(searches), TimeSpan.FromHours(6));
            return (true, searches);
        }
        // The ideas still stand without this column.
        catch (AppError) { return (false, []); }
    }

    [Rpc("keywordIdeas/wikipedia")]
    public async Task<object> Topic(Ctx ctx, TopicInput input, CancellationToken stop) =>
        new { Interest = await wikipedia.Interest(KeywordData.Normalize(input.Seed), input.LanguageCode, stop) };

    /// <summary>Saves the phrases of a Keyword Planner download, with the volumes it gives as exact numbers.</summary>
    [Rpc("keywordIdeas/importPlanner")]
    public async Task<object> Import(Ctx ctx, ImportInput input)
    {
        byte[] bytes;
        try { bytes = Convert.FromBase64String(input.File); }
        catch (FormatException) { return new { Ok = false, Message = "That file could not be read." }; }
        var (rows, ranges) = ParsePlanner(Decode(bytes));
        if (rows.Count == 0) return new { Ok = false, Message = "No keywords found. Choose the .csv file downloaded from Google Keyword Planner, in English, with a \"Keyword\" column." };
        var kept = rows.Take(2000).ToList();
        foreach (var batch in kept.Chunk(500))
            await saved.Save(ctx, new(batch.Select(r => r.Keyword).ToArray(), input.LocationCode, input.LanguageCode, null, null,
                batch.Select(r => new SavedKeywords.Metric(r.Keyword, r.SearchVolume, null, r.Competition, null, null, [.. r.Trend])).ToArray()));
        var withVolume = kept.Count(r => r.SearchVolume is not null);
        var message = $"Saved {kept.Count} keyword{(kept.Count == 1 ? "" : "s")}, {withVolume} with a monthly search number."
            + (ranges > 0 ? $" {ranges} had only a range such as 100 – 1K, so their volume is left blank." : "")
            + (rows.Count > kept.Count ? $" The file had {rows.Count}; only the first 2,000 were taken." : "");
        return new { Ok = true, Message = message };
    }

    /// <summary>Keyword Planner writes UTF-16; a file saved again from a spreadsheet is usually UTF-8.</summary>
    public static string Decode(byte[] bytes) => bytes switch
    {
        [0xFF, 0xFE, ..] => Encoding.Unicode.GetString(bytes, 2, bytes.Length - 2),
        [0xFE, 0xFF, ..] => Encoding.BigEndianUnicode.GetString(bytes, 2, bytes.Length - 2),
        [_, 0, ..] => Encoding.Unicode.GetString(bytes),
        _ => Encoding.UTF8.GetString(bytes).TrimStart('\uFEFF'),
    };

    static List<string> Cells(string line, char separator)
    {
        var cells = new List<string>();
        var cell = new StringBuilder();
        var quoted = false;
        for (var i = 0; i < line.Length; i++)
        {
            if (line[i] == '"')
            {
                if (quoted && i + 1 < line.Length && line[i + 1] == '"') { cell.Append('"'); i++; }
                else if (quoted || cell.Length == 0) quoted = !quoted;
                else cell.Append('"');
            }
            else if (line[i] == separator && !quoted) { cells.Add(cell.ToString().Trim()); cell.Clear(); }
            else cell.Append(line[i]);
        }
        cells.Add(cell.ToString().Trim());
        return cells;
    }

    /// <summary>A whole number in Western or Bangla digits. Ranges and anything else are not numbers.</summary>
    public static int? Number(string text)
    {
        var digits = new string([.. text.Where(c => c != ',' && !char.IsWhiteSpace(c)).Select(c => c is >= '০' and <= '৯' ? (char)('0' + c - '০') : c)]);
        return int.TryParse(digits, System.Globalization.NumberStyles.None, System.Globalization.CultureInfo.InvariantCulture, out var n) ? n : null;
    }

    public static (List<KeywordRow> Rows, int Ranges) ParsePlanner(string text)
    {
        var lines = text.Split('\n').Select(l => l.TrimEnd('\r')).Where(l => l.Trim() != "").ToList();
        for (var h = 0; h < lines.Count; h++)
        {
            var separator = lines[h].Contains('\t') ? '\t' : lines[h].Contains(';') && !lines[h].Contains(',') ? ';' : ',';
            var header = Cells(lines[h], separator);
            var keywordAt = header.FindIndex(c => c.Equals("Keyword", StringComparison.OrdinalIgnoreCase));
            if (keywordAt < 0) continue;
            var volumeAt = header.FindIndex(c => c.StartsWith("Avg. monthly searches", StringComparison.OrdinalIgnoreCase));
            var competitionAt = header.FindIndex(c => c.Equals("Competition (indexed value)", StringComparison.OrdinalIgnoreCase));
            var months = header.Select((c, i) => (i, Ok: c.StartsWith("Searches: ", StringComparison.OrdinalIgnoreCase)
                    && DateTime.TryParseExact(c[10..], "MMM yyyy", System.Globalization.CultureInfo.InvariantCulture, System.Globalization.DateTimeStyles.None, out var d), Name: c))
                .Where(m => m.Ok).Select(m => (m.i, At: DateTime.ParseExact(m.Name[10..], "MMM yyyy", System.Globalization.CultureInfo.InvariantCulture))).ToList();
            var (rows, ranges) = (new List<KeywordRow>(), 0);
            foreach (var cells in lines.Skip(h + 1).Select(l => Cells(l, separator)))
            {
                string At(int i) => i >= 0 && i < cells.Count ? cells[i] : "";
                var keyword = KeywordData.Normalize(At(keywordAt));
                if (keyword == "" || keyword.Length > 200) continue;
                var volume = Number(At(volumeAt));
                if (volume is null && At(volumeAt).IndexOfAny(['-', '–', '—']) > 0) ranges++;
                var trend = months.Select(m => (m.At, Count: Number(At(m.i)))).Where(m => m.Count is not null)
                    .Select(m => new MonthVolume(m.At.Year, m.At.Month, m.Count!.Value)).ToList();
                rows.Add(new(keyword, volume, trend, null, Number(At(competitionAt)) / 100.0, null, "unknown"));
            }
            return ([.. rows.DistinctBy(r => r.Keyword)], ranges);
        }
        return ([], 0);
    }
}
