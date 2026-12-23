using System.Text.RegularExpressions;
using AngleSharp.Html.Parser;
using Seo.Api.Core;
using Seo.Api.Crawl;

namespace Seo.Api.Features.Tools;

/// <summary>Checks the tags that tell Google which page is for which language.</summary>
public partial class Hreflang(ToolsSiteFetch fetch)
{
    const int MaxOthers = 20;
    static readonly HashSet<string> Languages = [.. "aa ab ae af ak am an ar as av ay az ba be bg bh bi bm bn bo br bs ca ce ch co cr cs cu cv cy da de dv dz ee el en eo es et eu fa ff fi fj fo fr fy ga gd gl gn gu gv ha he hi ho hr ht hu hy hz ia id ie ig ii ik io is it iu ja jv ka kg ki kj kk kl km kn ko kr ks ku kv kw ky la lb lg li ln lo lt lu lv mg mh mi mk ml mn mr ms mt my na nb nd ne ng nl nn no nr nv ny oc oj om or os pa pi pl ps pt qu rm rn ro ru rw sa sc sd se sg si sk sl sm sn so sq sr ss st su sv sw ta te tg th ti tk tl tn to tr ts tt tw ty ug uk ur uz ve vi vo wa wo xh yi yo za zh zu".Split(' ')];
    static readonly HashSet<string> Countries = [.. "AD AE AF AG AI AL AM AO AQ AR AS AT AU AW AX AZ BA BB BD BE BF BG BH BI BJ BL BM BN BO BQ BR BS BT BV BW BY BZ CA CC CD CF CG CH CI CK CL CM CN CO CR CU CV CW CX CY CZ DE DJ DK DM DO DZ EC EE EG EH ER ES ET FI FJ FK FM FO FR GA GB GD GE GF GG GH GI GL GM GN GP GQ GR GS GT GU GW GY HK HM HN HR HT HU ID IE IL IM IN IO IQ IR IS IT JE JM JO JP KE KG KH KI KM KN KP KR KW KY KZ LA LB LC LI LK LR LS LT LU LV LY MA MC MD ME MF MG MH MK ML MM MN MO MP MQ MR MS MT MU MV MW MX MY MZ NA NC NE NF NG NI NL NO NP NR NU NZ OM PA PE PF PG PH PK PL PM PN PR PS PT PW PY QA RE RO RS RU RW SA SB SC SD SE SG SH SI SJ SK SL SM SN SO SR SS ST SV SX SY SZ TC TD TF TG TH TJ TK TL TM TN TO TR TT TV TW TZ UA UG UM US UY UZ VA VC VE VG VI VN VU WF WS YE YT ZA ZM ZW".Split(' ')];
    [GeneratedRegex(@"<([^>]*)>((?:\s*;\s*[\w*-]+\s*=\s*(?:""[^""]*""|[^;,]*))*)")] private static partial Regex LinkPart();
    [GeneratedRegex(@"hreflang\s*=\s*""?([A-Za-z0-9-]+)", RegexOptions.IgnoreCase)] private static partial Regex LinkLang();

    public record Tag(string Lang, string Href);
    public record Other(string Lang, string Url, int Status, List<string> Problems);
    public record Problem(string Level, string Text);
    public record Result(string Url, List<Other> Tags, List<Problem> Problems, bool Partial) { public bool Ok => true; }

    /// <summary>The tags in the page and in its Link header, as written.</summary>
    public static List<Tag> Tags(string html, string? linkHeader)
    {
        var tags = new HtmlParser().ParseDocument(html).QuerySelectorAll("link[rel~=alternate i][hreflang]")
            .Select(l => new Tag(l.GetAttribute("hreflang")!.Trim(), l.GetAttribute("href")?.Trim() ?? "")).ToList();
        foreach (Match part in LinkPart().Matches(linkHeader ?? ""))
            if (LinkLang().Match(part.Groups[2].Value) is { Success: true } lang) tags.Add(new(lang.Groups[1].Value, part.Groups[1].Value.Trim()));
        return tags.Take(300).ToList();
    }

    /// <summary>Null when the code is one Google reads: a language, then optionally a script and a country.</summary>
    public static string? CodeProblem(string code)
    {
        if (code.Equals("x-default", StringComparison.OrdinalIgnoreCase)) return null;
        var parts = code.Split('-');
        if (!Languages.Contains(parts[0].ToLowerInvariant())) return Countries.Contains(code.ToUpperInvariant()) ? $"\"{code}\" is a country. Start with a language, such as en-{code.ToUpperInvariant()}." : $"\"{code}\" does not start with a two-letter language code.";
        var rest = parts.Skip(1).ToList();
        if (rest is [{ Length: 4 }, ..]) rest.RemoveAt(0);
        if (rest.Count == 0 || rest.Count == 1 && Countries.Contains(rest[0].ToUpperInvariant())) return null;
        return rest[0].Equals("UK", StringComparison.OrdinalIgnoreCase) ? $"\"{code}\" is wrong: the code for the United Kingdom is GB ({parts[0]}-GB)." : $"\"{code}\" does not end with a real two-letter country code.";
    }

    static bool Full(string href) => Uri.TryCreate(href, UriKind.Absolute, out var u) && u.Scheme is "http" or "https";

    /// <summary>What can be said from the page's own tags, without opening the others.</summary>
    public static List<Problem> Own(List<Tag> tags, string page)
    {
        var problems = tags.Select(t => CodeProblem(t.Lang)).OfType<string>().Distinct().Select(p => new Problem("error", p)).ToList();
        if (tags.Count == 0) return [new("tip", "This page has no language tags. That is fine for a site in one language.")];
        if (tags.Any(t => !Full(t.Href))) problems.Add(new("error", "Every address must be written in full, starting with https://."));
        foreach (var clash in tags.GroupBy(t => t.Lang.ToLowerInvariant()).Where(g => g.Select(t => t.Href).Distinct().Count() > 1))
            problems.Add(new("error", $"\"{clash.Key}\" points at more than one address. Keep one."));
        var self = Urls.Normalize(page, keepTracking: true);
        if (!tags.Any(t => Full(t.Href) && Urls.Normalize(t.Href, keepTracking: true) == self)) problems.Add(new("error", "The page does not list itself. Each version needs a tag pointing at its own address."));
        if (!tags.Any(t => t.Lang.Equals("x-default", StringComparison.OrdinalIgnoreCase))) problems.Add(new("tip", "There is no x-default. It is optional: it names the page for visitors whose language you don't cover."));
        return problems;
    }

    [Rpc("tools-site/checkHreflang")]
    public async Task<object> Check(Ctx ctx, ToolsSiteUrl input, CancellationToken stop)
    {
        try
        {
            var page = await fetch.ReadPage(await fetch.Start(ctx, input.Url));
            var tags = Tags(page.Text, page.LinkHeader);
            var problems = Own(tags, page.Url);
            var self = Urls.Normalize(page.Url, keepTracking: true)!;
            var others = tags.Where(t => Full(t.Href)).Select(t => (t.Lang, Url: Urls.Normalize(t.Href, keepTracking: true)!)).Where(t => t.Url is not null).Distinct().ToList();
            var urls = others.Select(o => o.Url).Where(u => u != self).Distinct().ToList();
            using var time = CancellationTokenSource.CreateLinkedTokenSource(stop);
            time.CancelAfter(TimeSpan.FromSeconds(40));
            var found = new Dictionary<string, (int Status, List<string> Problems)> { [self] = (page.Status, []) };
            foreach (var batch in urls.Take(MaxOthers).Chunk(4))
                foreach (var (url, answer) in await Task.WhenAll(batch.Select(async u => (u, await Look(u, self, time.Token))))) found[url] = answer;
            var list = others.Where(o => found.ContainsKey(o.Url)).Select(o => new Other(o.Lang, o.Url, found[o.Url].Status, found[o.Url].Problems)).ToList();
            if (list.Count(o => o.Problems.Count > 0) is var bad && bad > 0) problems.Add(new("error", "Some of the other versions have problems, listed below. Google ignores a pair that does not link both ways."));
            return new Result(page.Url, list, problems, urls.Count > MaxOthers);
        }
        catch (ToolsSiteProblem e) { return new ToolsSiteFail(e.Message); }
    }

    async Task<(int, List<string>)> Look(string url, string back, CancellationToken stop)
    {
        var got = await fetch.Get(url, follow: false, stop: stop);
        if (got.Error is { } why) return (0, [why]);
        if (got.Status is >= 300 and < 400) return (got.Status, ["Redirects elsewhere. Point the tag at the final address."]);
        if (got.Blocked) return (got.Status, ["The site blocked our check, so we don't know."]);
        if (!got.Good) return (got.Status, [$"Does not open (error {got.Status})."]);
        var problems = new List<string>();
        var read = PageReader.Read(got.Text, new(url, got.Status, "ok", 0) { XRobotsTag = got.RobotsHeader });
        if (!read.Indexable) problems.Add("Says \"do not index\" (noindex).");
        if (read.Canonical is { } canonical && canonical != url) problems.Add($"Names another page as the main one: {canonical}");
        if (!Tags(got.Text, got.LinkHeader).Any(t => Full(t.Href) && Urls.Normalize(t.Href, keepTracking: true) == back)) problems.Add("Does not link back to the page you checked.");
        return (got.Status, problems);
    }
}
