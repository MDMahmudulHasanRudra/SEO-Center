using System.Text;
using System.Text.RegularExpressions;
using Seo.Api.Core;
using Seo.Api.Crawl;

namespace Seo.Api.Features.Tools;

/// <summary>Drafts an llms.txt (llmstxt.org) from the home page and the pages it links to.</summary>
public partial class LlmsTxt(ToolsSiteFetch fetch)
{
    const int MaxPages = 15;
    [GeneratedRegex(@"/(cart|checkout|login|log-in|signin|sign-in|signup|sign-up|register|account|search|wp-admin|admin)(/|$)", RegexOptions.IgnoreCase)] private static partial Regex Skip();
    [GeneratedRegex(@"privacy|terms|cookie|legal|refund|shipping|disclaimer", RegexOptions.IgnoreCase)] private static partial Regex Minor();

    public record Entry(string Url, string Title, string Note);
    public record Result(string Text, int Pages, bool Exists) { public bool Ok => true; }

    // Square brackets and line breaks would break the list's link syntax.
    static string Line(string text, int max = 200) { text = text.ReplaceLineEndings(" ").Replace('[', '(').Replace(']', ')').Trim(); return text.Length > max ? text[..max].TrimEnd() + "…" : text; }

    public static string Draft(string name, string summary, IReadOnlyList<Entry> pages)
    {
        var text = new StringBuilder($"# {Line(name, 100)}\n");
        if (Line(summary) is { Length: > 0 } about) text.Append($"\n> {about}\n");
        void Section(string heading, List<Entry> list)
        {
            if (list.Count == 0) return;
            text.Append($"\n## {heading}\n\n");
            foreach (var page in list) text.Append($"- [{Line(page.Title, 100)}]({page.Url.Replace("(", "%28").Replace(")", "%29")}){(Line(page.Note) is { Length: > 0 } note ? ": " + note : "")}\n");
        }
        Section("Pages", pages.Where(p => !Minor().IsMatch(new Uri(p.Url).AbsolutePath)).ToList());
        Section("Optional", pages.Where(p => Minor().IsMatch(new Uri(p.Url).AbsolutePath)).ToList());
        return text.ToString();
    }

    [Rpc("tools-site/draftLlms")]
    public async Task<object> Make(Ctx ctx, ToolsSiteUrl input, CancellationToken stop)
    {
        try
        {
            var typed = await fetch.Start(ctx, input.Url);
            var home = await fetch.ReadPage(ToolsSiteFetch.Origin(typed) + "/");
            var origin = ToolsSiteFetch.Origin(home.Url);
            var front = PageReader.Read(home.Text, new(home.Url, home.Status, "ok", 0));
            var robotsFile = await fetch.Get(origin + "/robots.txt", 500 * 1024, stop: stop);
            var robots = new Robots(robotsFile.Good ? robotsFile.Text : null);
            var links = front.Links.Where(l => l.Internal && l.Url != Urls.Normalize(home.Url) && !l.Url.Contains('?') && Urls.LooksLikePage(l.Url, false) && !Skip().IsMatch(new Uri(l.Url).AbsolutePath) && robots.Allows(l.Url))
                .Select(l => l.Url).Take(MaxPages).ToList();
            using var time = CancellationTokenSource.CreateLinkedTokenSource(stop);
            time.CancelAfter(TimeSpan.FromSeconds(30));
            var entries = new List<Entry>();
            foreach (var batch in links.Chunk(4))
                foreach (var (url, got) in await Task.WhenAll(batch.Select(async u => (u, await fetch.Get(u, stop: time.Token)))))
                {
                    if (!got.Good || !got.Html || got.Blocked) continue;
                    var page = PageReader.Read(got.Text, new(url, got.Status, "ok", 0) { XRobotsTag = got.RobotsHeader });
                    if (page.Indexable && page.Title != "") entries.Add(new(url, page.Title, page.Description));
                }
            var name = ctx.Project.Domain is { } domain && Urls.SameSite("https://" + domain, "https://" + new Uri(origin).Host) && ctx.Project.Name is { Length: > 0 } project ? project : front.Title is { Length: > 0 } title ? title : new Uri(origin).Host;
            var existing = await fetch.Get(origin + "/llms.txt", 100_000, stop: stop);
            return new Result(Draft(name, front.Description, entries), entries.Count, existing.Good && !existing.Html);
        }
        catch (ToolsSiteProblem e) { return new ToolsSiteFail(e.Message); }
    }
}
