using System.Net;
using System.Net.Http.Headers;
using System.Net.Http.Json;
using System.Text;
using System.Text.Json;
using System.Text.Json.Nodes;
using System.Text.RegularExpressions;
using Seo.Api.Core;

namespace Seo.Api.Autopilot;

public record Pull(int Number, string Url, bool Open, bool Merged);

/// <summary>A repository that builds a website. Changes are only ever pull requests; the owner merges them.</summary>
public partial class GitHubSite(HttpClient client, string repo, string branch, string token)
{
    public const string Api = "https://api.github.com/";

    async Task<(int Status, JsonNode? Body)> Send(HttpMethod method, string path, object? body = null)
    {
        using var request = new HttpRequestMessage(method, Api + path) { Content = body is null ? null : JsonContent.Create(body) };
        request.Headers.Authorization = new AuthenticationHeaderValue("Bearer", token);
        request.Headers.TryAddWithoutValidation("Accept", "application/vnd.github+json");
        request.Headers.TryAddWithoutValidation("User-Agent", "SEO-Center");
        request.Headers.TryAddWithoutValidation("X-GitHub-Api-Version", "2022-11-28");
        try
        {
            using var response = await client.SendAsync(request, new CancellationTokenSource(TimeSpan.FromSeconds(30)).Token);
            var text = await response.Content.ReadAsStringAsync();
            JsonNode? node = null;
            try { node = JsonNode.Parse(text); } catch (JsonException) { }
            return ((int)response.StatusCode, node);
        }
        catch (Exception e) when (e is HttpRequestException or OperationCanceledException) { throw new SiteProblem("GitHub did not answer. Try again in a few minutes."); }
    }

    async Task<JsonNode> Ok(HttpMethod method, string path, object? body = null) => await Send(method, path, body) switch
    {
        ( >= 200 and < 300, { } node) => node,
        (401, _) => throw new SiteProblem("GitHub did not accept the key. Make a new one and connect again."),
        (403 or 404, _) => throw new SiteProblem("The GitHub key can't do that. It needs read and write access to Contents and Pull requests of this repository."),
        var (status, _) => throw new SiteProblem($"GitHub answered with an error ({status})."),
    };

    /// <summary>The default branch, after checking that the key may write here.</summary>
    public async Task<string> Check()
    {
        var info = await Ok(HttpMethod.Get, $"repos/{repo}");
        if (info["permissions"]?["push"]?.GetValue<bool>() != true) throw new SiteProblem("The key can read this repository but not change it. Give it write access.");
        return info["default_branch"]!.ToString();
    }

    static string Escape(string path) => string.Join('/', path.Split('/').Select(Uri.EscapeDataString));

    public async Task<(string Text, string Sha)?> File(string path, string? on = null)
    {
        var (status, body) = await Send(HttpMethod.Get, $"repos/{repo}/contents/{Escape(path)}?ref={Uri.EscapeDataString(on ?? branch)}");
        if (status == 404) return null;
        if (status != 200 || body?["content"] is null) throw new SiteProblem("A file could not be read from GitHub.");
        return (Encoding.UTF8.GetString(Convert.FromBase64String(body["content"]!.ToString().Replace("\n", ""))), body["sha"]!.ToString());
    }

    /// <summary>The one file that makes the page at this path, or null when none or several could.</summary>
    public async Task<string?> Find(string path)
    {
        var tree = await Ok(HttpMethod.Get, $"repos/{repo}/git/trees/{Uri.EscapeDataString(branch)}?recursive=1");
        var files = tree["tree"]!.AsArray().Where(f => f?["type"]?.ToString() == "blob").Select(f => f!["path"]!.ToString())
            .Where(p => Regex.IsMatch(p, @"\.(html?|md|mdx|markdown)$", RegexOptions.IgnoreCase) && !Regex.IsMatch(p, @"(^|/)(node_modules|dist|build|vendor|README)", RegexOptions.IgnoreCase)).ToList();
        return Match(files, path);
    }

    public static string? Match(IReadOnlyList<string> files, string urlPath)
    {
        var want = Uri.UnescapeDataString(urlPath).Trim('/');
        want = Regex.Replace(want, @"\.html?$", "");
        string[] stems = want == "" ? ["index"] : [want, want + "/index"];
        var found = files.Where(f => Regex.Replace(f, @"\.[^./]+$", "") is var stem && stems.Any(s => stem.Equals(s, StringComparison.OrdinalIgnoreCase) || stem.EndsWith("/" + s, StringComparison.OrdinalIgnoreCase)))
            .GroupBy(f => f.Count(c => c == '/')).OrderBy(g => g.Key).FirstOrDefault()?.ToList();
        return found is { Count: 1 } ? found[0] : null;
    }

    public async Task<Pull> Propose(string head, string path, string text, string title, string reason)
    {
        var sha = (await Ok(HttpMethod.Get, $"repos/{repo}/git/ref/heads/{Escape(branch)}"))["object"]!["sha"]!.ToString();
        // 422 when an earlier try made the branch already.
        var made = await Send(HttpMethod.Post, $"repos/{repo}/git/refs", new Dictionary<string, object> { ["ref"] = "refs/heads/" + head, ["sha"] = sha });
        if (made.Status is not (201 or 422)) throw new SiteProblem("GitHub did not let us make a branch. The key needs write access to Contents.");
        var there = await File(path, head);
        if (there is null || there.Value.Text != text)
        {
            var body = new Dictionary<string, object> { ["message"] = title, ["content"] = Convert.ToBase64String(Encoding.UTF8.GetBytes(text)), ["branch"] = head };
            if (there is { } old) body["sha"] = old.Sha;
            await Ok(HttpMethod.Put, $"repos/{repo}/contents/{Escape(path)}", body);
        }
        var (status, pull) = await Send(HttpMethod.Post, $"repos/{repo}/pulls", new Dictionary<string, object> { ["title"] = title, ["head"] = head, ["base"] = branch, ["body"] = reason });
        if (status == 422)
            pull = (await Ok(HttpMethod.Get, $"repos/{repo}/pulls?state=open&head={Uri.EscapeDataString(repo.Split('/')[0] + ":" + head)}")).AsArray().FirstOrDefault();
        return pull?["number"] is { } n ? new(n.GetValue<int>(), pull["html_url"]!.ToString(), true, false) : throw new SiteProblem("GitHub did not open the pull request. Check the key's access to Pull requests.");
    }

    public async Task<Pull> Pull(int number)
    {
        var p = await Ok(HttpMethod.Get, $"repos/{repo}/pulls/{number}");
        return new(number, p["html_url"]!.ToString(), p["state"]!.ToString() == "open", p["merged"]?.GetValue<bool>() == true);
    }

    public Task Close(int number) => Ok(HttpMethod.Patch, $"repos/{repo}/pulls/{number}", new { state = "closed" });

    // ---- Files ----

    [GeneratedRegex(@"<title>[\s\S]*?</title>", RegexOptions.IgnoreCase)] private static partial Regex TitleTag();
    [GeneratedRegex("""<meta\s[^>]*name\s*=\s*["']description["'][^>]*>""", RegexOptions.IgnoreCase)] private static partial Regex DescriptionTag();
    [GeneratedRegex(@"\A---\r?\n([\s\S]*?)\r?\n---")] private static partial Regex FrontMatter();

    /// <summary>The file with the new title and description, or null when it has no place for them.</summary>
    public static string? Change(string path, string text, string? title, string? description)
    {
        if (path.EndsWith(".htm", StringComparison.OrdinalIgnoreCase) || path.EndsWith(".html", StringComparison.OrdinalIgnoreCase))
        {
            if (!TitleTag().IsMatch(text)) return null;
            if (description is not null)
            {
                var tag = $"<meta name=\"description\" content=\"{WebUtility.HtmlEncode(description)}\">";
                text = DescriptionTag().IsMatch(text) ? DescriptionTag().Replace(text, _ => tag, 1) : TitleTag().Replace(text, m => m.Value + "\n  " + tag, 1);
            }
            return title is null ? text : TitleTag().Replace(text, _ => $"<title>{WebUtility.HtmlEncode(title)}</title>", 1);
        }
        if (FrontMatter().Match(text) is not { Success: true } front) return null;
        var block = front.Groups[1].Value;
        foreach (var (key, value) in new[] { ("title", title), ("description", description) })
        {
            if (value is null) continue;
            var line = $"{key}: {Quote(value)}";
            var found = new Regex($@"^{key}:(?![ \t]*[|>])[^\r\n]*", RegexOptions.Multiline);
            // A value over several lines is left alone: replacing its first line would break the file.
            if (Regex.IsMatch(block, $@"^{key}:[ \t]*([|>].*)?\r?\n[ \t]+\S", RegexOptions.Multiline)) return null;
            block = found.IsMatch(block) ? found.Replace(block, _ => line, 1) : block + "\n" + line;
        }
        return text[..front.Groups[1].Index] + block + text[(front.Groups[1].Index + front.Groups[1].Length)..];
    }

    static string Quote(string value) => JsonSerializer.Serialize(value, Json.Options);

    public static string Article(NewPost post) =>
        $"---\ntitle: {Quote(post.Title)}\n" + (post.SeoDescription is null ? "" : $"description: {Quote(post.SeoDescription)}\n") + $"date: {DateTime.UtcNow:yyyy-MM-dd}\n" + (post.Publish ? "" : "draft: true\n") + $"---\n\n{post.Html}\n";

    public static string Draft(string article) => FrontMatter().Match(article) is { Success: true } front && !front.Value.Contains("\ndraft: true")
        ? article.Insert(front.Groups[1].Index + front.Groups[1].Length, "\ndraft: true") : article;

    public static string Name(string? slug, string title)
    {
        var name = Regex.Replace((slug is { Length: > 0 } ? slug : title).ToLowerInvariant(), @"[^\p{L}\p{M}\p{Nd}]+", "-").Trim('-');
        return name == "" ? DateTime.UtcNow.ToString("yyyy-MM-dd") + "-article" : name[..Math.Min(name.Length, 80)];
    }
}
