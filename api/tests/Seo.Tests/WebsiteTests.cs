using System.Net;
using System.Net.Http.Json;
using System.Text;
using System.Text.Json.Nodes;
using Microsoft.AspNetCore.Builder;
using Microsoft.AspNetCore.Hosting;
using Microsoft.AspNetCore.Http;
using Microsoft.EntityFrameworkCore;
using Microsoft.Extensions.DependencyInjection;
using Microsoft.Extensions.Logging.Abstractions;
using Seo.Api.Autopilot;
using Seo.Api.Core;
using Seo.Api.Crawl;
using Seo.Api.Data;

namespace Seo.Tests;

/// <summary>A WordPress site with one page, one SEO plugin and the faults the tests ask for.</summary>
public class FakeWordPress : IAsyncDisposable
{
    public class Item
    {
        public string Type = "pages", Title = "About", Content = "<p>We fix <a href=\"/shop\">bikes</a> in Dhaka since 2010.</p>", Status = "publish", Slug = "about", YoastTitle = "", YoastDescription = "";
        public int Version = 1;
    }
    public Dictionary<int, Item> Items { get; } = new() { [5] = new() };
    public List<string> Writes { get; } = [];
    public string? Plugin = "yoast";
    public bool DropMeta, StripAuth, Wordfence, LoseAnswer;
    public const string Password = "abcdEFGH1234abcdEFGH1234";
    WebApplication app = null!;
    public string Url { get; private set; } = "";

    public async Task Start()
    {
        var host = WebApplication.CreateSlimBuilder();
        host.WebHost.UseUrls("http://127.0.0.1:0");
        app = host.Build();
        app.Map("/{**path}", (Delegate)Serve);
        await app.StartAsync();
        Url = app.Urls.First();
    }

    public async ValueTask DisposeAsync() => await app.DisposeAsync();

    /// <summary>A person edits the page in WordPress.</summary>
    public void Edit(Action<Item> change) { change(Items[5]); Items[5].Version++; }

    JsonObject Json(int id, Item i)
    {
        var o = new JsonObject
        {
            ["id"] = id, ["link"] = $"{Url}/{i.Slug}/", ["status"] = i.Status, ["modified_gmt"] = "2026-01-01T00:00:" + i.Version.ToString("00"),
            ["title"] = new JsonObject { ["raw"] = i.Title }, ["content"] = new JsonObject { ["raw"] = i.Content },
        };
        if (Plugin == "yoast") o["meta"] = new JsonObject { ["_yoast_wpseo_title"] = i.YoastTitle, ["_yoast_wpseo_metadesc"] = i.YoastDescription };
        return o;
    }

    async Task<IResult> Serve(HttpContext http)
    {
        var path = http.Request.Path.Value!.TrimEnd('/');
        var method = http.Request.Method;
        if (!path.StartsWith("/wp-json")) return Page(http, path);
        var rest = path.Length > 8 ? path[9..] : "";
        if (rest == "") return Results.Json(new
        {
            namespaces = Plugin is null ? new[] { "wp/v2" } : ["wp/v2", Plugin + "/v1"],
            authentication = Wordfence ? (object)Array.Empty<int>() : new Dictionary<string, object> { ["application-passwords"] = new { endpoints = new { authorization = Url + "/wp-admin/authorize-application.php" } } },
        });
        IResult No(string code) => Results.Json(new { code, message = code }, statusCode: 401);
        if (StripAuth) return No("rest_not_logged_in");
        if (http.Request.Headers.Authorization != "Basic " + Convert.ToBase64String(Encoding.UTF8.GetBytes("owner:" + Password))) return No("incorrect_password");
        if (rest == "wp/v2/users/me") return Results.Json(new { id = 1, capabilities = new { edit_published_posts = true, edit_published_pages = true, upload_files = true, unfiltered_html = true } });
        if (rest.EndsWith("introspect")) return Results.Json(new { uuid = "u-1" });
        var body = method == "POST" ? await http.Request.ReadFromJsonAsync<JsonObject>() : null;
        if (method is "POST" or "DELETE") Writes.Add($"{method} {rest}{http.Request.QueryString} {body?.ToJsonString()}");
        var parts = rest.Split('/');
        if (parts.Length == 3)
        {
            var type = parts[2];
            if (method == "GET") return Results.Json(new JsonArray(Items.Where(i => i.Value.Type == type && i.Value.Status != "trash"
                && (http.Request.Query["slug"].Count == 0 || i.Value.Slug == http.Request.Query["slug"])
                && (http.Request.Query["search"].Count == 0 || i.Value.Title.Contains(http.Request.Query["search"]!))).Select(i => (JsonNode)Json(i.Key, i.Value)).ToArray()));
            var id = Items.Keys.Max() + 1;
            Items[id] = new Item { Type = type, Title = body!["title"]!.ToString(), Content = body["content"]?.ToString() ?? "", Status = body["status"]!.ToString(), Slug = body["slug"]?.ToString() ?? "p" + id };
            if (LoseAnswer) { LoseAnswer = false; return Results.StatusCode(502); }
            return Results.Json(Json(id, Items[id]), statusCode: 201);
        }
        if (parts.Length != 4 || !int.TryParse(parts[3], out var number) || !Items.TryGetValue(number, out var item)) return Results.NotFound();
        if (method == "DELETE") item.Status = "trash";
        if (method == "POST")
        {
            if (body!["content"] is { } content) item.Content = content.ToString();
            if (body["status"] is { } status) item.Status = status.ToString();
            if (!DropMeta && body["meta"] is JsonObject meta)
            {
                if (meta["_yoast_wpseo_title"] is { } t) item.YoastTitle = t.ToString();
                if (meta["_yoast_wpseo_metadesc"] is { } d) item.YoastDescription = d.ToString();
            }
            item.Version++;
        }
        return Results.Json(Json(number, item));
    }

    IResult Page(HttpContext http, string path)
    {
        http.Response.Headers.Link = $"<{Url}/wp-json/>; rel=\"https://api.w.org/\"";
        var found = Items.FirstOrDefault(i => "/" + i.Value.Slug == path && i.Value.Status == "publish");
        if (path == "") return Results.Content("<html><head><title>Home</title></head><body>wp-content/</body></html>", "text/html");
        if (found.Value is not { } item) return Results.NotFound();
        var title = item.YoastTitle != "" ? item.YoastTitle : item.Title + " - Acme";
        return Results.Content($"<html><head><title>{title}</title><meta name=\"description\" content=\"{item.YoastDescription}\">" +
            $"<link rel=\"alternate\" type=\"application/json\" href=\"{Url}/wp-json/wp/v2/{item.Type}/{found.Key}\"></head><body><h1>{item.Title}</h1>{item.Content}</body></html>", "text/html");
    }
}

public class WebsiteTests : IAsyncLifetime
{
    readonly App app = new();
    readonly FakeWordPress wp = new();
    string About => wp.Url + "/about/";
    FakeWordPress.Item Page => wp.Items[5];

    public async Task InitializeAsync()
    {
        await ((IAsyncLifetime)app).InitializeAsync();
        await wp.Start();
        await Sql($"update projects set domain = '127.0.0.1' where id = '{app.ProjectId}'");
    }

    public async Task DisposeAsync() { await wp.DisposeAsync(); await ((IAsyncLifetime)app).DisposeAsync(); }

    Task Sql(string sql) => app.Get<SeoDb>().Database.ExecuteSqlRawAsync(sql);
    async Task<string?> Text(string sql) => (await app.Get<SeoDb>().Database.SqlQueryRaw<string?>(sql).ToListAsync()).FirstOrDefault();
    SiteWriter Writer => app.Get<SiteWriter>();

    async Task Connect()
    {
        var answer = await app.Call("site/wordpressPassword", new { url = wp.Url, username = "owner", password = FakeWordPress.Password });
        Assert.True((bool)answer["ok"]!, answer.ToJsonString());
        wp.Writes.Clear();
    }

    Task<ChangeResult> Propose(PageEdit edit, bool ask = true, string? url = null, string recipe = "title") =>
        Writer.Propose(app.ProjectId, new(recipe, edit.Create is null ? url ?? About : null, "Better title for /about", "Few people click it.", edit), ask);

    static PageEdit NewTitle => new(SeoTitle: "Bike repair in Dhaka", SeoDescription: "We fix bikes since 2010.");

    [Fact]
    public async Task Connecting_checks_rights_with_a_trashed_draft_and_seals_the_password()
    {
        var bad = await app.Call("site/wordpressPassword", new { url = wp.Url, username = "owner", password = "wrong" });
        Assert.False((bool)bad["ok"]!);
        Assert.Contains("password is wrong", (string)bad["message"]!);
        await Connect();
        Assert.Equal("trash", wp.Items.Values.Single(i => i.Title.Contains("connection test")).Status);
        var stored = await Text($"select secret as \"Value\" from site_connections where project_id = '{app.ProjectId}'");
        Assert.DoesNotContain(FakeWordPress.Password, stored!);
        var status = await app.Call("site/get");
        Assert.Equal("wordpress", (string)status["kind"]!);
        Assert.True((bool)status["ok"]!);
        Assert.DoesNotContain(FakeWordPress.Password, status.ToJsonString());
    }

    [Fact]
    public async Task Known_traps_are_named()
    {
        async Task<string> Try() => (string)(await app.Call("site/wordpressPassword", new { url = wp.Url, username = "owner", password = FakeWordPress.Password }))["message"]!;
        wp.StripAuth = true;
        Assert.Contains(".htaccess", await Try());
        wp.StripAuth = false; wp.Wordfence = true;
        Assert.Contains("Wordfence", (string)(await app.Call("site/wordpressStart", new { url = wp.Url }))["message"]!);
        Assert.Contains("different website", (string)(await app.Call("site/wordpressStart", new { url = "http://example.org" }))["message"]!);
    }

    [Fact]
    public async Task The_way_back_from_WordPress_needs_the_state_the_session_and_the_same_site()
    {
        async Task<string> State()
        {
            var url = (string)(await app.Call("site/wordpressStart", new { url = wp.Url }))["approveUrl"]!;
            var back = Microsoft.AspNetCore.WebUtilities.QueryHelpers.ParseQuery(new Uri(url).Query)["success_url"].ToString();
            return Microsoft.AspNetCore.WebUtilities.QueryHelpers.ParseQuery(new Uri(back).Query)["state"]!;
        }
        string Return(string state, string site) => $"/connect/wordpress?state={state}&site_url={Uri.EscapeDataString(site)}&user_login=owner&password={FakeWordPress.Password}";
        async Task<string?> Kind() => await Writer.Kind(app.ProjectId);

        var state = await State();
        using var stranger = app.CreateClient(new() { AllowAutoRedirect = false });
        Assert.Equal("/", (await stranger.GetAsync(Return(state, wp.Url))).Headers.Location!.ToString());
        await app.Web.GetAsync(Return("made-up", wp.Url));
        Assert.Null(await Kind());
        var other = await app.Web.GetAsync(Return(state, "https://evil.example"));
        Assert.EndsWith("result=failed", other.Headers.Location!.ToString());
        Assert.Null(await Kind());
        // Used once: the same ticket does nothing now.
        await app.Web.GetAsync(Return(state, wp.Url));
        Assert.Null(await Kind());
        var good = await app.Web.GetAsync(Return(await State(), wp.Url));
        Assert.Equal($"/p/{app.ProjectId}/growth/website?result=connected", good.Headers.Location!.ToString());
        Assert.DoesNotContain(FakeWordPress.Password, good.Headers.Location!.ToString());
        Assert.Equal("wordpress", await Kind());
    }

    [Fact]
    public async Task A_change_waits_keeps_a_copy_writes_only_its_fields_and_can_be_undone()
    {
        await Connect();
        Page.YoastDescription = "Old words.";
        var waiting = await Propose(NewTitle);
        Assert.Equal("waiting", waiting.Status);
        Assert.Empty(wp.Writes);

        var done = await Writer.Apply(app.ProjectId, waiting.Id);
        Assert.Equal("applied", done.Status);
        Assert.Equal("Bike repair in Dhaka", Page.YoastTitle);
        var row = (await Writer.Change(app.ProjectId, waiting.Id))!;
        Assert.Equal("Old words.", row.Before!.SeoDescription);
        Assert.Equal("Bike repair in Dhaka", row.After!.SeoTitle);
        var write = Assert.Single(wp.Writes);
        Assert.DoesNotContain("slug", write);
        Assert.DoesNotContain("status", write);
        Assert.DoesNotContain("content", write);
        // A second press writes nothing more.
        await Writer.Apply(app.ProjectId, waiting.Id);
        Assert.Single(wp.Writes);

        Assert.Equal("undone", (await Writer.Undo(app.ProjectId, waiting.Id)).Status);
        Assert.Equal("", Page.YoastTitle);
        Assert.Equal("Old words.", Page.YoastDescription);
        await Assert.ThrowsAsync<AppError>(() => Writer.Undo("another-project", waiting.Id));
    }

    [Fact]
    public async Task A_persons_edit_is_never_overwritten()
    {
        await Connect();
        var change = await Propose(NewTitle);
        wp.Edit(i => i.YoastTitle = "My own title");
        Assert.Equal("rejected", (await Writer.Apply(app.ProjectId, change.Id)).Status);
        Assert.Empty(wp.Writes);

        // The owner typed the very same words: nothing of ours, so nothing to undo.
        var same = await Propose(new(SeoTitle: "Same words"), ask: true, recipe: "same");
        wp.Edit(i => i.YoastTitle = "Same words");
        Assert.Equal("rejected", (await Writer.Apply(app.ProjectId, same.Id)).Status);
        Assert.Equal("This can't be undone right now.", (await Writer.Undo(app.ProjectId, same.Id)).Message);

        var second = await Propose(new(SeoTitle: "Second"), ask: true, recipe: "other");
        Assert.Equal("applied", (await Writer.Apply(app.ProjectId, second.Id)).Status);
        wp.Edit(i => i.Content = "<p>Rewritten by the owner.</p>");
        wp.Writes.Clear();
        var undo = await Writer.Undo(app.ProjectId, second.Id);
        Assert.Equal("applied", undo.Status);
        Assert.Contains("Somebody changed", undo.Message);
        Assert.Empty(wp.Writes);
        Assert.Equal("Second", Page.YoastTitle);
    }

    [Fact]
    public async Task Nothing_is_written_while_paused_or_switched_off()
    {
        await Connect();
        // Switched off: an automatic change only waits.
        var off = await Propose(NewTitle, ask: false);
        Assert.Equal("waiting", off.Status);
        await Sql($"insert into autopilot (project_id, seo_on, paused_at) values ('{app.ProjectId}', true, now())");
        var paused = await Writer.Apply(app.ProjectId, off.Id);
        Assert.Equal("waiting", paused.Status);
        Assert.Contains("paused", paused.Message);
        Assert.Empty(wp.Writes);
        await Sql($"update autopilot set paused_at = null");
        var on = await Propose(new(SeoTitle: "Automatic"), ask: false, recipe: "other");
        Assert.Equal("applied", on.Status);
    }

    [Fact]
    public async Task A_restart_in_the_middle_keeps_the_first_copy_and_writes_no_second_time()
    {
        await Connect();
        Page.YoastTitle = "First title";
        var change = await Propose(new(SeoTitle: "New title"));
        await Writer.Apply(app.ProjectId, change.Id);
        // As if the server stopped right after the write, before the row was finished.
        await Sql($"update site_changes set status = 'applying', claimed_at = now(), after = null, applied_at = null where id = '{change.Id}'");
        Assert.Equal("applying", (await Writer.Apply(app.ProjectId, change.Id)).Status);
        await Sql($"update site_changes set claimed_at = now() - interval '10 minutes' where id = '{change.Id}'");
        wp.Writes.Clear();
        Assert.Equal("applied", (await Writer.Apply(app.ProjectId, change.Id)).Status);
        Assert.Empty(wp.Writes);
        await Writer.Undo(app.ProjectId, change.Id);
        Assert.Equal("First title", Page.YoastTitle);
    }

    [Fact]
    public async Task A_change_WordPress_silently_drops_is_reported_as_failed()
    {
        await Connect();
        wp.DropMeta = true;
        var change = await Propose(NewTitle);
        var done = await Writer.Apply(app.ProjectId, change.Id);
        Assert.Equal("failed", done.Status);
        Assert.Contains("did not keep it", done.Message);
    }

    [Fact]
    public async Task A_new_article_is_made_once_and_undo_takes_it_offline_without_deleting()
    {
        await Connect();
        var article = new PageEdit(Create: new("How to fix a flat", "<p>Steps.</p>", "fix-flat", "Fix a flat", "Short.", "en", true));
        wp.LoseAnswer = true;
        var change = await Propose(article, recipe: "article");
        var done = await Writer.Apply(app.ProjectId, change.Id);
        Assert.Equal("applied", done.Status);
        Assert.Equal(wp.Url + "/fix-flat/", done.Url);
        var again = await Propose(article, recipe: "article");
        await Writer.Apply(app.ProjectId, again.Id);
        var post = Assert.Single(wp.Items.Values, i => i.Title == "How to fix a flat");
        Assert.Equal("publish", post.Status);

        Assert.Equal("undone", (await Writer.Undo(app.ProjectId, change.Id)).Status);
        Assert.Equal("draft", post.Status);
        Assert.DoesNotContain(wp.Writes, w => w.StartsWith("DELETE"));
    }

    [Fact]
    public async Task Page_text_keeps_what_was_there_and_builder_pages_stay_untouched()
    {
        await Connect();
        var removes = await Propose(new(Html: "<p>Buy now, the best bikes anywhere around.</p>"));
        Assert.Equal("failed", removes.Status);
        var added = Page.Content + "<p>See our <a href=\"/prices\">prices</a>.</p>";
        var good = await Propose(new(Html: added), recipe: "internal-link");
        Assert.Equal("applied", (await Writer.Apply(app.ProjectId, good.Id)).Status);
        Assert.Equal(added, Page.Content);
        Assert.Equal("undone", (await Writer.Undo(app.ProjectId, good.Id)).Status);
        Assert.DoesNotContain("prices", Page.Content);

        Page.Content = "<div class=\"elementor-element\">Built</div>";
        Assert.False((await Writer.Read(app.ProjectId, About))!.BodyEditable);
        Assert.Null(SiteText.JsonLd("""{"@type":"Organization","aggregateRating":{"ratingValue":5}}"""));
        await Assert.ThrowsAsync<AppError>(() => Propose(NewTitle, url: "https://evil.example/about"));
    }

    [Fact]
    public async Task Without_an_SEO_plugin_the_owner_pastes_and_it_is_checked_live()
    {
        wp.Plugin = null;
        await Connect();
        var change = await Propose(new(SeoTitle: "Bike repair in Dhaka"));
        var byhand = await Writer.Apply(app.ProjectId, change.Id);
        Assert.Equal("byhand", byhand.Status);
        Assert.Contains("Bike repair in Dhaka", byhand.Message);
        Assert.Empty(wp.Writes);
        Assert.Equal("byhand", (await Writer.Apply(app.ProjectId, change.Id)).Status);
        Page.YoastTitle = "Bike repair in Dhaka";
        Assert.Equal("applied", (await Writer.Apply(app.ProjectId, change.Id)).Status);

        var undo = await Writer.Undo(app.ProjectId, change.Id);
        Assert.Equal("byhand", undo.Status);
        Assert.Contains("About - Acme", undo.Message);
        Page.YoastTitle = "";
        Assert.Equal("undone", (await Writer.Apply(app.ProjectId, change.Id)).Status);
    }

    class GitHubFake : HttpMessageHandler, IHttpClientFactory
    {
        public Dictionary<string, string> Files = new() { ["main"] = "---\ntitle: Old\n---\n\nText\n" };
        public bool Merged, Closed;
        public HttpClient CreateClient(string name) => new(this, false);
        protected override async Task<HttpResponseMessage> SendAsync(HttpRequestMessage request, CancellationToken stop)
        {
            var (path, query) = (request.RequestUri!.AbsolutePath, request.RequestUri.Query);
            var body = request.Content is null ? null : JsonNode.Parse(await request.Content.ReadAsStringAsync(stop));
            HttpResponseMessage Ok(object o, HttpStatusCode code = HttpStatusCode.OK) => new(code) { Content = JsonContent.Create(o) };
            var on = query.Contains("seo-center") ? "branch" : "main";
            if (path.Contains("/git/trees/")) return Ok(new { tree = new[] { new { type = "blob", path = "content/about.md" } } });
            if (path.Contains("/git/ref/")) return Ok(new { @object = new { sha = "abc" } });
            if (path.EndsWith("/git/refs")) { Files["branch"] = Files["main"]; return Ok(new { }, HttpStatusCode.Created); }
            if (path.Contains("/contents/") && request.Method == HttpMethod.Get) return Ok(new { sha = "s", content = Convert.ToBase64String(Encoding.UTF8.GetBytes(Files[on])) });
            if (path.Contains("/contents/")) { Files["branch"] = Encoding.UTF8.GetString(Convert.FromBase64String(body!["content"]!.ToString())); return Ok(new { }); }
            if (path.EndsWith("/pulls")) { Merged = Closed = false; return Ok(new { number = 7, html_url = "https://github.com/a/b/pull/7" }, HttpStatusCode.Created); }
            if (request.Method == HttpMethod.Patch) Closed = true;
            return Ok(new { number = 7, html_url = "u", state = Merged || Closed ? "closed" : "open", merged = Merged });
        }
    }

    [Fact]
    public async Task GitHub_changes_are_pull_requests_and_undo_respects_later_edits()
    {
        var github = new GitHubFake();
        using var scope = app.Services.CreateScope();
        var s = scope.ServiceProvider;
        var writer = new SiteWriter(s.GetRequiredService<SeoDb>(), s.GetRequiredService<AutopilotState>(), s.GetRequiredService<PublicWeb>(), s.GetRequiredService<Secrets>(), github, s, NullLogger<SiteWriter>.Instance);
        var info = Seo.Api.Core.Json.Write(new SiteInfo(Repo: "a/b", Branch: "main"));
        await s.GetRequiredService<SeoDb>().Database.ExecuteSqlAsync($"insert into site_connections (project_id, kind, url, secret, info) values ({app.ProjectId}, 'github', {wp.Url}, {s.GetRequiredService<Secrets>().Seal("token")}, {info}::jsonb)");

        var change = await writer.Propose(app.ProjectId, new("title", About, "Title", "Why", new(SeoTitle: "New")), ask: true);
        var opened = await writer.Apply(app.ProjectId, change.Id);
        Assert.Equal("byhand", opened.Status);
        Assert.Contains("pull/7", opened.Message);
        Assert.Contains("title: \"New\"", github.Files["branch"]);
        Assert.Contains("title: Old", github.Files["main"]);
        // Not merged yet: undo just closes the pull request.
        Assert.Equal("undone", (await writer.Undo(app.ProjectId, change.Id)).Status);
        Assert.True(github.Closed);

        var second = await writer.Propose(app.ProjectId, new("other", About, "Title", "Why", new(SeoTitle: "New")), ask: true);
        await writer.Apply(app.ProjectId, second.Id);
        github.Files["main"] = github.Files["branch"];
        github.Merged = true;
        Page.YoastTitle = "New";
        Assert.Equal("applied", (await writer.Apply(app.ProjectId, second.Id)).Status);
        github.Files["main"] += "An edit by a person.";
        Assert.Contains("Somebody changed", (await writer.Undo(app.ProjectId, second.Id)).Message);
    }

    [Fact]
    public void Files_and_front_matter()
    {
        Assert.Equal("src/about.md", GitHubSite.Match(["src/about.md", "docs/deep/about.md"], "/about/"));
        Assert.Null(GitHubSite.Match(["a/about.md", "b/about.md"], "/about"));
        var html = GitHubSite.Change("a.html", "<head><title>x</title></head>", "A & B", "Words")!;
        Assert.Contains("<title>A &amp; B</title>", html);
        Assert.Contains("content=\"Words\"", html);
        Assert.Null(GitHubSite.Change("a.md", "---\ntitle: >\n  long\n---\n", "New", null));
        Assert.Contains("draft: true", GitHubSite.Draft("---\ntitle: a\n---\nx"));
    }
}
