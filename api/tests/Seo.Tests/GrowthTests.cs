using System.Text.Json.Nodes;
using Microsoft.EntityFrameworkCore;
using Microsoft.Extensions.DependencyInjection;
using Microsoft.Extensions.Logging.Abstractions;
using Seo.Api.Alerts;
using Seo.Api.Autopilot;
using Seo.Api.Autopilot.Growth;
using LivePage = Seo.Api.Autopilot.Growth.LivePage;
using Seo.Api.Core;
using Seo.Api.Data;
using Seo.Api.Data.Entities;
using Seo.Api.Features;
using Seo.Api.Providers;
using LivePage = Seo.Api.Autopilot.Growth.LivePage;

namespace Seo.Tests;

public class GrowthTests(App app) : IClassFixture<App>
{
    static LivePage Page(string url, string title = "Old title of the page", string description = "Old description", string h1 = "Red shoes", string text = "", string jsonLd = "", params string[] links) =>
        new(url, title, description, h1, text == "" ? "Red shoes. We make red leather shoes by hand in Dhaka and repair the pairs we sold." : text, "Acme Shoes " + h1 + " " + text, links, jsonLd);

    class FakeLive : ILivePages
    {
        public Dictionary<string, LivePage> Pages { get; } = [];
        public Task<LivePage?> Get(string url, CancellationToken stop = default) => Task.FromResult(Pages.GetValueOrDefault(url));
    }

    class FakeWriter(SeoDb db) : ISiteWriter
    {
        public string? Site = "wordpress";
        public Dictionary<string, PageSnapshot> Bodies { get; } = [];
        public List<(ProposedChange Change, bool Ask)> Proposed { get; } = [];
        public List<string> Undone { get; } = [];
        public List<string> Applied { get; } = [];
        public Task<string?> Kind(string projectId) => Task.FromResult(Site);
        public Task<PageSnapshot?> Read(string projectId, string url, CancellationToken stop = default) => Task.FromResult(Bodies.GetValueOrDefault(url));
        public async Task<ChangeResult> Propose(string projectId, ProposedChange change, bool ask, CancellationToken stop = default)
        {
            Proposed.Add((change, ask));
            var (id, status) = (Guid.NewGuid().ToString(), ask ? "waiting" : "applied");
            await db.Database.ExecuteSqlAsync($"""
                insert into site_changes (id, project_id, recipe, url, title, reason, edit, baseline, status, applied_at)
                values ({id}, {projectId}, {change.Recipe}, {change.Url}, {change.Title}, {change.Reason}, {Json.Write(change.Edit)}::jsonb, {Json.Write(change.Baseline)}::jsonb, {status}, case when {ask} then null else now() end)
                """);
            return new(id, status, "", change.Url);
        }
        async Task<ChangeResult> Set(string id, string status) { await db.Database.ExecuteSqlAsync($"update site_changes set status = {status} where id = {id}"); return new(id, status, "Done.", null); }
        public Task<ChangeResult> Apply(string projectId, string changeId, CancellationToken stop = default) { Applied.Add(changeId); return Set(changeId, "applied"); }
        public Task<ChangeResult> Undo(string projectId, string changeId, CancellationToken stop = default) { Undone.Add(changeId); return Set(changeId, "undone"); }
    }

    class FakeTitles() : TitleWriter(null!, NullLogger<TitleWriter>.Instance)
    {
        public Queue<TitleAnswer> Answers { get; } = [];
        public int Asked;
        public override bool Available => Answers.Count > 0;
        protected override Task<TitleAnswer?> Ask(TitleAsk ask, string system, CancellationToken stop) { Asked++; return Task.FromResult<TitleAnswer?>(Answers.Count > 0 ? Answers.Dequeue() : null); }
    }

    static readonly TitleAnswer Good = new("Red leather shoes made by hand in Dhaka", "We make red leather shoes by hand in Dhaka and repair the pairs we sold.");

    record World(Grower Grower, FakeWriter Writer, FakeLive Live, FakeTitles Titles, AutopilotState State, SeoDb Db, Project Project, Changes Changes, Ctx Ctx);

    async Task<World> Start(bool ask = true)
    {
        var services = app.Services.CreateScope().ServiceProvider;
        var db = services.GetRequiredService<SeoDb>();
        var project = await db.Projects.AsNoTracking().SingleAsync(p => p.Id == app.ProjectId);
        await db.Database.ExecuteSqlAsync($"delete from site_changes");
        await db.Database.ExecuteSqlAsync($"delete from growth_seen");
        await db.Database.ExecuteSqlAsync($"delete from audits");
        await db.Database.ExecuteSqlAsync($"delete from autopilot_log");
        var state = services.GetRequiredService<AutopilotState>();
        await state.SaveProfile(project.Id, new Profile { Sender = new("Rima", "Acme Shoes", "12 Lake Road, Dhaka") });
        await db.Database.ExecuteSqlAsync($"update autopilot set seo_on = true, ask_seo = {ask}, paused_at = null where project_id = {project.Id}");
        var (writer, live, titles) = (new FakeWriter(db), new FakeLive(), new FakeTitles());
        var grower = new Grower(db, state, writer, live, titles, services.GetRequiredService<SearchConsole>(), services.GetRequiredService<SiteAudit>(), services.GetRequiredService<AlertSender>(), NullLogger<Grower>.Instance);
        CostScope.Current = AutopilotState.Scope(project);
        return new(grower, writer, live, titles, state, db, project, new Changes(db, state, writer, live), new("u", "owner@example.com", project.OrganizationId, "owner", project));
    }

    static async Task Audit(World w, params (string Url, string? Title, string? Description)[] pages)
    {
        var audit = new Audit { Id = Guid.NewGuid().ToString(), ProjectId = w.Project.Id, StartedByUserId = (await w.Db.Members.FirstAsync()).UserId, StartUrl = "https://acme.test/", Status = "completed", Config = "{}", Trigger = "manual", StartedAt = Clock.NowIso() };
        w.Db.Add(audit);
        foreach (var (url, title, description) in pages)
            w.Db.Add(new AuditPage { Id = Guid.NewGuid().ToString(), AuditId = audit.Id, Url = url, StatusCode = 200, FetchClass = "ok", IsIndexable = true, Title = title, MetaDescription = description, HasStructuredData = true });
        await w.Db.SaveChangesAsync();
    }

    static object Row(double clicks, double impressions, double position, params string[] keys) => new { keys, clicks, impressions, ctr = clicks / impressions, position };
    static readonly object[] Searches =
    [
        Row(2, 1000, 6, "red shoes", "https://acme.test/red"), Row(60, 1000, 6, "blue shoes", "https://acme.test/blue"),
        Row(70, 1000, 6, "green shoes", "https://acme.test/green"), Row(50, 1000, 6, "black shoes", "https://acme.test/black"),
    ];

    async Task Console(Func<JsonNode, object[]>? rows = null)
    {
        app.Google.Answer = (url, body) => url.EndsWith("/sites") ? new { siteEntry = new[] { new { siteUrl = "sc-domain:acme.test", permissionLevel = "siteOwner" } } }
            : url.Contains("searchAnalytics") ? new { rows = rows?.Invoke(body!) ?? (body!["dimensions"]!.AsArray().Count == 2 ? Searches : []) }
            : url.Contains("urlInspection") ? new { inspectionResult = new { indexStatusResult = new { verdict = "PASS" } } } : null;
        await app.ConnectGoogle("gsc");
        await app.Call("gsc/setGscSite", new { accountId = "g-1", siteUrl = "sc-domain:acme.test" });
    }

    [Fact]
    public void Only_pages_clicked_far_less_than_their_neighbours_are_picked()
    {
        var rows = new[] { ("/a", 2), ("/b", 60), ("/c", 70), ("/d", 50) }.Select(p => new SearchRow(["q", p.Item1], p.Item2, 1000, p.Item2 / 1000.0, 6)).ToList();
        Assert.Equal("/a", Assert.Single(Recipes.LowClicks(rows)).Url);
        Assert.Empty(Recipes.LowClicks(rows.Take(3)));
        Assert.True(Recipes.Brand("acme shoes price", "www.acme.test", ""));
        Assert.False(Recipes.Brand("red shoes", "acme.test", "Acme Shoes"));
    }

    [Fact]
    public void A_link_goes_only_into_plain_paragraph_words_and_changes_nothing_else()
    {
        const string html = "<!-- wp:heading --><h2>Red shoes</h2>\n<p title=\"a > red shoes\">See <a href=\"/x\">red shoes</a> and [box name=\"red shoes\"] today.</p>\n<p>Our Red Shoes last&nbsp;long.<br/></p>";
        var linked = Recipes.AddLink(html, "https://acme.test/red", ["red shoes"]);
        Assert.Equal(html.Replace("Our Red Shoes", "Our <a href=\"https://acme.test/red\">Red Shoes</a>"), linked!.Value.Html);
        Assert.Null(Recipes.AddLink("<h2>red shoes</h2><div>red shoes</div><p>bored shoeshine</p>", "https://acme.test/red", ["red shoes"]));
    }

    [Fact]
    public void Texts_with_new_claims_are_refused()
    {
        const string proof = "We make red leather shoes by hand in Dhaka since 2015 and repair them.";
        Assert.Null(TitleWriter.Problem("Red leather shoes made by hand in Dhaka", "We make red leather shoes by hand and repair them. Made since 2015.", proof));
        Assert.NotNull(TitleWriter.Problem("Best red leather shoes in Dhaka", "We make red leather shoes by hand and repair them since 2015.", proof));
        Assert.NotNull(TitleWriter.Problem("Red leather shoes from 500 taka", "We make red leather shoes by hand and repair them since 2015.", proof));
        Assert.NotNull(TitleWriter.Problem("Red leather shoes by hand in London", "We make red leather shoes by hand and repair them since 2015.", proof));
        Assert.NotNull(TitleWriter.Problem("Red leather shoes by hand in Dhaka", "We make red leather shoes by hand, see www.other.test for more of them.", proof));
    }

    [Fact]
    public async Task A_refused_text_is_asked_for_once_more_then_given_up()
    {
        var titles = new FakeTitles();
        var ask = new TitleAsk("/red", "en", "Old", "", [], "We make red leather shoes by hand in Dhaka and repair the pairs we sold.", "Acme Shoes", [], []);
        titles.Answers.Enqueue(new("Guaranteed red shoes for everyone", "x"));
        titles.Answers.Enqueue(Good);
        Assert.Equal(Good, await titles.Write(ask));
        titles.Answers.Enqueue(new("bad", "x")); titles.Answers.Enqueue(new("bad", "x")); titles.Answers.Enqueue(Good);
        Assert.Null(await titles.Write(ask));
        Assert.Equal(4, titles.Asked);
    }

    [Fact]
    public void A_verdict_compares_with_the_rest_of_the_site_and_needs_enough_visits()
    {
        var (before, rest) = (new Numbers(40, 1000, 6), new Numbers(500, 10000, 8));
        Assert.Equal("hurt", Recipes.Judge(true, before, new(20, 1000, 6), rest, rest)!.Value.Verdict);
        Assert.Equal("helped", Recipes.Judge(true, before, new(60, 1000, 6), rest, rest)!.Value.Verdict);
        // The whole site fell by half too, so the page did no worse.
        Assert.Equal("none", Recipes.Judge(true, before, new(20, 1000, 6), rest, new(250, 10000, 8))!.Value.Verdict);
        Assert.Equal("none", Recipes.Judge(true, new(2, 1000, 6), new(0, 1000, 6), rest, rest)!.Value.Verdict);
        Assert.Null(Recipes.Judge(true, before, new(1, 50, 6), rest, rest));
    }

    [Fact]
    public void Business_data_holds_only_what_the_page_shows()
    {
        var home = LivePages.Read("https://acme.test/", "<html><head><title>Acme Shoes</title></head><body><p>Red shoes</p><footer>12 Lake Road, Dhaka · 01711-000000</footer></body></html>");
        var data = Recipes.Organization(home, "Acme Shoes", "01999 999999", "12 Lake Road, Dhaka")!.Value;
        Assert.Equal("LocalBusiness", data.Type);
        Assert.Contains("12 Lake Road", data.Json);
        Assert.DoesNotContain("999999", data.Json);
        Assert.DoesNotContain("Rating", data.Json);
        Assert.Null(Recipes.Organization(home, "Other Company", null, null));
        Assert.DoesNotContain("</script>", Recipes.Article(home with { H1 = "Shoes </script> care" })!);
    }

    [Fact]
    public async Task A_weak_title_is_proposed_once_and_not_while_paused()
    {
        await Console();
        var w = await Start();
        w.Live.Pages["https://acme.test/red"] = Page("https://acme.test/red");
        w.Titles.Answers.Enqueue(Good);
        await w.State.Pause(w.Project.Id, "stop", "owner");
        await w.Grower.Grow(w.Project);
        Assert.Empty(w.Writer.Proposed);
        await w.Db.Database.ExecuteSqlAsync($"update autopilot set paused_at = null");
        await Audit(w);
        await w.Grower.Grow(w.Project);
        var (change, ask) = Assert.Single(w.Writer.Proposed);
        Assert.Equal(("title", Good.Title, true), (change.Recipe, change.Edit.SeoTitle, ask));
        Assert.Single(await w.Db.Database.SqlQuery<string>($"select text as \"Value\" from autopilot_log where needs and kind = 'changes'").ToListAsync());
        w.Titles.Answers.Enqueue(Good);
        await w.Grower.Grow(w.Project);
        Assert.Single(w.Writer.Proposed);
    }

    [Fact]
    public async Task Without_Search_Console_missing_texts_come_from_the_page_five_a_day()
    {
        await app.Try("gsc/disconnect");
        await app.Get<SeoDb>().Database.ExecuteSqlAsync($"delete from gsc_connections");
        var w = await Start(ask: false);
        var urls = Enumerable.Range(1, 8).Select(i => $"https://acme.test/page{i}").ToArray();
        await Audit(w, urls.Select(u => (u, (string?)$"Title of {u}", (string?)null)).ToArray());
        foreach (var url in urls) w.Live.Pages[url] = Page(url, description: "");
        await w.Grower.Grow(w.Project);
        Assert.Equal(5, w.Writer.Proposed.Count);
        Assert.All(w.Writer.Proposed, p => { Assert.False(p.Ask); Assert.Null(p.Change.Edit.SeoTitle); Assert.StartsWith("We make red leather shoes", p.Change.Edit.SeoDescription); });
        await w.Grower.Grow(w.Project);
        Assert.Equal(5, w.Writer.Proposed.Count);
    }

    [Fact]
    public async Task A_link_is_added_only_where_the_body_may_change_and_a_fall_is_told_once()
    {
        var cut = DateTime.UtcNow.AddDays(-20).ToString("yyyy-MM-dd");
        await Console(body => body["dimensions"]!.AsArray().Count == 2 ? [Row(5, 300, 12, "leather care", "https://acme.test/care")]
            : [Row(string.CompareOrdinal((string)body["endDate"]!, cut) < 0 ? 90 : 20, 1000, 6, "https://acme.test/old")]);
        var w = await Start();
        await Audit(w, ("https://acme.test/builder", "Page builder page", "d"), ("https://acme.test/blog", "Our blog", "d"));
        await w.Db.Database.ExecuteSqlAsync($"update audit_pages set word_count = 400");
        foreach (var (url, editable) in new[] { ("https://acme.test/builder", false), ("https://acme.test/blog", true) })
        {
            w.Live.Pages[url] = Page(url);
            w.Writer.Bodies[url] = new(url, "post", "1", "t", null, null, "<p>Good leather care keeps shoes soft.</p>", null, editable);
        }
        await w.Grower.Grow(w.Project);
        var (change, _) = Assert.Single(w.Writer.Proposed);
        Assert.Equal(("internal-link", "https://acme.test/blog"), (change.Recipe, change.Url));
        Assert.Equal("<p>Good <a href=\"https://acme.test/care\">leather care</a> keeps shoes soft.</p>", change.Edit.Html);
        await w.Grower.Grow(w.Project);
        Assert.Single(await w.Db.Database.SqlQuery<string>($"select text as \"Value\" from autopilot_log where kind = 'falling'").ToListAsync());
    }

    [Fact]
    public async Task A_title_that_did_worse_is_put_back()
    {
        var cut = DateTime.UtcNow.AddDays(-40).ToString("yyyy-MM-dd");
        await Console(body => body["dimensions"]!.AsArray().Count == 2 ? [] :
            [Row(string.CompareOrdinal((string)body["startDate"]!, cut) < 0 ? 50 : 10, 1000, 6, "https://acme.test/red"), Row(500, 10000, 8, "https://acme.test/")]);
        var w = await Start();
        await Audit(w);
        await w.Writer.Propose(w.Project.Id, new("title", "https://acme.test/red", "t", "r", new("New")), false);
        await w.Db.Database.ExecuteSqlAsync($"update site_changes set applied_at = now() - interval '40 days', created_at = now() - interval '40 days'");
        await w.Grower.Grow(w.Project);
        Assert.Single(w.Writer.Undone);
        Assert.Equal("hurt", (await w.Db.Database.SqlQuery<string>($"select verdict as \"Value\" from site_changes").ToListAsync())[0]);
    }

    [Fact]
    public async Task Approving_waits_for_the_pause_and_pasting_is_checked_on_the_page()
    {
        var w = await Start();
        var id = (await w.Writer.Propose(w.Project.Id, new("title", "https://acme.test/red", "t", "r", new("Red shoes by hand")), true)).Id;
        await w.State.Pause(w.Project.Id, "stop", "owner");
        Assert.False((await w.Changes.Approve(w.Ctx, new(id), default)).Ok);
        Assert.False((await w.Changes.ApproveAll(w.Ctx, default)).Ok);
        Assert.Empty(w.Writer.Applied);
        await w.Db.Database.ExecuteSqlAsync($"update autopilot set paused_at = null");
        await Assert.ThrowsAsync<AppError>(() => w.Changes.Approve(w.Ctx with { Role = "member" }, new(id), default));

        await w.Db.Database.ExecuteSqlAsync($"update site_changes set status = 'byhand'");
        w.Live.Pages["https://acme.test/red"] = Page("https://acme.test/red");
        Assert.False((await w.Changes.Pasted(w.Ctx, new(id), default)).Ok);
        w.Live.Pages["https://acme.test/red"] = Page("https://acme.test/red", title: "Red shoes by hand | Acme");
        Assert.True((await w.Changes.Pasted(w.Ctx, new(id), default)).Ok);
        Assert.Equal("applied", (await app.Call("changes/list"))["changes"]![0]!["status"]!.GetValue<string>());

        var other = (string)(await app.Call("projects/createProject", new { name = "Other", domain = "other.test" }))["id"]!;
        var (status, _) = await app.Try("changes/get", new { projectId = other, id });
        Assert.Equal(System.Net.HttpStatusCode.NotFound, status);
    }
}
