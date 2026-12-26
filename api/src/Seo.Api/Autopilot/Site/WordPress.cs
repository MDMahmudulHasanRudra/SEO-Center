using System.Net;
using System.Net.Http.Headers;
using System.Text;
using System.Text.Json;
using System.Text.Json.Nodes;
using System.Text.RegularExpressions;
using Seo.Api.Core;
using Seo.Api.Crawl;

namespace Seo.Api.Autopilot;

/// <summary>A reason in words the owner can act on.</summary>
public class SiteProblem(string message) : Exception(message);

/// <summary>What the snapshot needs besides the page itself. <c>RawTitle</c> is what the SEO plugin holds, "" meaning its own default.</summary>
public record PageExtra(string? RawTitle, string? RawDescription, string? Plugin, string? Status, bool Unfiltered);

/// <summary>The WordPress REST API with an application password. Credentials go to the site's own host and nowhere else.</summary>
public partial class WordPressClient(PublicWeb web, string root, string user, string password)
{
    public const string Yoast = "yoast", RankMath = "rankmath", Aioseo = "aioseo";

    public string Root => root;
    public record Answer(int Status, JsonNode? Body)
    {
        public string Code => Body is JsonObject o ? o["code"]?.ToString() ?? "" : "";
        public bool Ok => Status is >= 200 and < 300 && Body is not null;
    }

    public static string Address(string root, string path)
    {
        var (bare, query) = path.Split('?', 2) is [var a, var b] ? (a, b) : (path, "");
        return root.Contains("rest_route=") ? root.TrimEnd('/') + "/" + bare + (query == "" ? "" : "&" + query) : root.TrimEnd('/') + "/" + bare + (query == "" ? "" : "?" + query);
    }

    public async Task<Answer> Send(HttpMethod method, string path, object? body = null, CancellationToken stop = default)
    {
        var headers = new Dictionary<string, string> { ["Authorization"] = "Basic " + Convert.ToBase64String(Encoding.UTF8.GetBytes(user + ":" + password)), ["Accept"] = "application/json" };
        using var content = body is null ? null : new StringContent(Json.Write(body), Encoding.UTF8, "application/json");
        try
        {
            using var response = await web.Send(Address(root, path), headers, TimeSpan.FromSeconds(30), method, content, stop);
            var text = await PublicWeb.Text(response, 5_000_000);
            JsonNode? node = null;
            try { node = JsonNode.Parse(text); } catch (JsonException) { }
            return new((int)response.StatusCode, node);
        }
        catch (Exception e) when (e is HttpRequestException or OperationCanceledException or IOException) { return new(0, null); }
    }

    /// <summary>Why a call did not work, in words.</summary>
    public static string Explain(Answer a) => (a.Status, a.Code) switch
    {
        (0, _) => "Your website did not answer. Try again in a few minutes.",
        (_, "application_passwords_disabled" or "application_passwords_disabled_for_user") => Disabled,
        (_, "incorrect_password" or "invalid_username" or "invalid_email") => "WordPress says the username or application password is wrong. Make a new application password and connect again.",
        (401, "rest_not_logged_in") => "Your hosting removes the sign-in from requests before WordPress sees it. Ask your host, or add this line at the top of the .htaccess file: SetEnvIf Authorization \"(.*)\" HTTP_AUTHORIZATION=$1",
        (401, _) => "WordPress did not accept the sign-in. Make a new application password and connect again.",
        (403 or 406 or 429, _) when a.Body is null => Blocked,
        (403, _) => "This WordPress user is not allowed to do that. Connect with an Editor or Administrator.",
        _ when a.Body is null => Blocked,
        _ => "WordPress answered with an error" + (a.Body["message"] is { } m ? ": " + SiteText.Plain(m.ToString()) : "."),
    };
    public const string Disabled = "Application passwords are switched off on your website. If you use Wordfence, open Wordfence, then All Options, and untick \"Disable WordPress application passwords\".";
    public const string Blocked = "A security plugin or your host's firewall blocks the connection (Wordfence and similar do this). Allow the WordPress REST API, then try again.";

    async Task<JsonNode> Get(string path, CancellationToken stop) => await Send(HttpMethod.Get, path, stop: stop) is { Ok: true } a ? a.Body! : throw new SiteProblem("Your website could not be read.");

    [GeneratedRegex(@"\[(et_pb_|vc_row|fusion_|fl_builder)|<!-- wp:elementor", RegexOptions.IgnoreCase)] private static partial Regex BuilderText();
    [GeneratedRegex("""class\s*=\s*["'][^"']*\b(elementor-section|elementor-element|e-con-inner|et_pb_section|fl-builder-content|wpb_row|fusion-builder-row|brxe-section|ct-section)\b""")] private static partial Regex BuilderPage();
    [GeneratedRegex(@"<(script|iframe|style)\b", RegexOptions.IgnoreCase)] private static partial Regex Fragile();

    public static string Route(string type, string id) => $"wp/v2/{type}/{id}";

    /// <summary>The post or page as WordPress holds it, with what a visitor sees.</summary>
    public async Task<PageSnapshot> Load(string type, string id, string? plugin, bool unfiltered, CancellationToken stop)
    {
        var post = await Get(Route(type, id) + "?context=edit", stop);
        var link = post["link"]?.ToString() ?? "";
        var status = post["status"]?.ToString();
        var live = status == "publish" ? await LivePage.Fetch(web, link, fresh: true) : null;
        var (rawTitle, rawDescription) = plugin switch
        {
            Yoast => (post["meta"]?["_yoast_wpseo_title"]?.ToString(), post["meta"]?["_yoast_wpseo_metadesc"]?.ToString()),
            Aioseo => (post["aioseo_meta_data"]?["title"]?.ToString() ?? (post["aioseo_meta_data"] is null ? null : ""), post["aioseo_meta_data"]?["description"]?.ToString() ?? (post["aioseo_meta_data"] is null ? null : "")),
            // Rank Math has no way to read its fields, so what visitors see stands for them.
            RankMath => (live?.Title, live?.Description),
            _ => (null, null),
        };
        var html = post["content"]?["raw"]?.ToString();
        var editable = html is { Length: > 0 } && !BuilderText().IsMatch(html) && !(live is not null && BuilderPage().IsMatch(live.Html)) && (unfiltered || !Fragile().IsMatch(html));
        var title = post["title"]?["raw"]?.ToString();
        return new(link, type, id, title, rawTitle is { Length: > 0 } ? rawTitle : live?.Title ?? title, rawDescription is { Length: > 0 } ? rawDescription : live?.Description,
            html, post["modified_gmt"]?.ToString(), editable, JsonSerializer.SerializeToElement(new PageExtra(rawTitle, rawDescription, plugin, status, unfiltered), Json.Options));
    }

    [GeneratedRegex(@"wp/v2/([a-z0-9_-]+)/(\d+)")] private static partial Regex ObjectRoute();

    /// <summary>The post or page behind an address: WordPress names it in the page's head; otherwise it is searched by its last part.</summary>
    public async Task<(string Type, string Id)?> Find(string url, CancellationToken stop)
    {
        if (await LivePage.Fetch(web, url) is { } page)
        {
            var doc = new AngleSharp.Html.Parser.HtmlParser().ParseDocument(page.Html);
            foreach (var link in doc.QuerySelectorAll("link[rel=alternate][type='application/json']"))
                if (ObjectRoute().Match(Uri.UnescapeDataString(link.GetAttribute("href") ?? "")) is { Success: true } m) return (m.Groups[1].Value, m.Groups[2].Value);
        }
        var path = new Uri(url).AbsolutePath.Trim('/');
        if (path == "") return null;
        foreach (var type in new[] { "posts", "pages" })
        {
            var found = await Send(HttpMethod.Get, $"wp/v2/{type}?context=edit&slug={Uri.EscapeDataString(path.Split('/')[^1])}", stop: stop);
            if (found.Ok && found.Body is JsonArray list)
                foreach (var item in list)
                    if (Uri.TryCreate(item?["link"]?.ToString(), UriKind.Absolute, out var link) && link.AbsolutePath.Trim('/') == path) return (type, item!["id"]!.ToString());
        }
        return null;
    }
}
