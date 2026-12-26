using System.Text.Json;
using System.Text.Json.Nodes;
using Microsoft.EntityFrameworkCore;
using Microsoft.Extensions.DependencyInjection;
using Seo.Api.Autopilot;
using Seo.Api.Autopilot.Articles;
using Seo.Api.Core;
using Seo.Api.Data;
using Seo.Api.Providers;

namespace Seo.Tests;

public class ArticlesTests(App app) : IClassFixture<App>
{
    const string Opening = "A sore tooth that wakes you usually means the nerve needs attention soon. Lying down sends more blood to the head, which is why it often feels worse after dark. Rinse gently with warm salty water and keep your head raised while you wait for an appointment.";
    const string Middle = "Common reasons include a deep cavity, a cracked filling, swollen gums, grinding during sleep or food trapped between neighbours. Each needs something different, so a short visit is the quickest way to learn which one applies. Bring a list of what you have already tried and mention any medicine you take regularly.";
    const string Last = "Call us the same day when your face swells, you feel feverish or swallowing becomes hard. Those signs should not be left until morning. Otherwise book an ordinary visit, avoid very hot drinks, and chew on the other side so the sore spot can rest before someone examines it carefully.";

    static readonly Profile Dentist = new()
    {
        Business = "Acme Dental", Sells = "dental care", Facts = ["We are in Dhanmondi.", "We open on Friday evenings."], Language = "en",
        Areas = [new("Dhaka", "BD", 90, 23, 91, 24)],
    };
    static readonly List<SitePage> Site = [new("https://acme.test/services", "Our services", "Fillings, cleaning and crowns for families.")];

    static GateInput Good(string body) => new("tooth pain at night", "Tooth pain at night", "Why a tooth hurts more after dark.", body, "en", Dentist.Facts, [Dentist.Sells], [Site[0].Text], "acme.test");
    static string Body => $"{Opening}\n\n## Why\n\n{Middle}\n\n## When to call\n\n{Last}\n\n- [Our services](https://acme.test/services)";

    [Fact]
    public void The_gate_passes_an_honest_article_and_names_each_thing_wrong_with_a_bad_one()
    {
        Assert.Empty(ArticleGate.Check(Good(Body)));
        Assert.Contains(ArticleGate.Check(Good(Body + "\n\nIt costs ৫০০ taka.")), f => f.Text.Contains("500") && !f.Blocking);
        Assert.Contains(ArticleGate.Check(Good(Body + "\n\nRelief is guaranteed.")), f => f.Blocking);
        Assert.Contains(ArticleGate.Check(Good(Body + "\n\n[a partner](https://elsewhere.example/x)")), f => f.Blocking && f.Text.Contains("another website"));
        Assert.Contains(ArticleGate.Check(Good(Body + "\n\nAs an AI, I cannot say.")), f => f.Blocking);
        Assert.Contains(ArticleGate.Check(Good(Body) with { Facts = ["Only one."] }), f => f.Blocking && f.Text.Contains("two true facts"));
        Assert.Contains(ArticleGate.Check(Good(Body) with { Pages = [Body] }), f => f.Text.Contains("repeats too much"));
        Assert.Contains(ArticleGate.Check(Good("Short.")), f => f.Text.Contains("too short"));
    }

    [Fact]
    public void Html_keeps_only_the_owners_links_and_never_the_models_tags()
    {
        var html = ArticleText.Html("## A <b>\n\n- [ours](https://www.acme.test/a)\n- [theirs](https://other.example/b)\n<script>x</script>", "acme.test");
        Assert.Contains("<h2>A &lt;b&gt;</h2>", html);
        Assert.Contains("<a href=\"https://www.acme.test/a\">ours</a>", html);
        Assert.DoesNotContain("other.example", html);
        Assert.DoesNotContain("<script", html);
    }

    [Fact]
    public void A_city_or_a_plural_does_not_make_a_new_idea()
    {
        var places = ArticleText.Places(Dentist).ToList();
        Assert.True(ArticleText.Same(ArticleText.Key("teeth cleaning cost in Dhaka", places), ArticleText.Key("teeth cleaning costs", places)));
        Assert.False(ArticleText.Same(ArticleText.Key("teeth cleaning cost", places), ArticleText.Key("tooth pain at night", places)));
    }

    [Fact]
    public async Task An_article_waits_for_the_owner_unless_they_chose_otherwise()
    {
        await using var t = await Setup();
        await t.Desk.Round(t.Project, default);
        var row = await t.Row();
        Assert.Equal("ready", row.State);
        Assert.Empty(t.Writer.Proposed);
        Assert.Equal(1, await t.Count($"select count(*)::int as \"Value\" from autopilot_log where project_id = {t.Project.Id} and kind = 'article-ready' and needs and answered_at is null"));
        // One a week.
        await t.Desk.Round(t.Project, default);
        Assert.Equal(1, t.Model.Outlines);
    }

    [Fact]
    public async Task With_asking_off_a_clean_article_is_published_once_and_a_doubtful_one_is_held()
    {
        await using var t = await Setup("ask_articles = false");
        await t.Desk.Round(t.Project, default);
        var (change, ask) = Assert.Single(t.Writer.Proposed);
        Assert.False(ask);
        Assert.True(change.Edit.Create!.Publish);
        Assert.Contains("<h2>", change.Edit.Create.Html);
        Assert.Contains("with help from AI", change.Edit.Create.Html);
        Assert.Equal("sent", (await t.Row()).State);

        await using var doubt = await Setup("ask_articles = false");
        doubt.Model.Doubts = ["We treat every tooth painlessly"];
        await doubt.Desk.Round(doubt.Project, default);
        Assert.Empty(doubt.Writer.Proposed);
        Assert.Contains("Not backed by your facts", (await doubt.Row()).Checks);
    }

    [Fact]
    public async Task Pause_and_missing_facts_stop_everything()
    {
        await using var paused = await Setup("ask_articles = false, paused_at = now()");
        await paused.Desk.Round(paused.Project, default);
        Assert.Equal(0, paused.Model.Outlines);
        Assert.Empty(paused.Writer.Proposed);

        await using var bare = await Setup("ask_articles = false", Dentist with { Facts = ["We are in Dhanmondi."] });
        await bare.Desk.Round(bare.Project, default);
        Assert.Equal(0, bare.Model.Outlines);
        Assert.Equal(1, await bare.Count($"select count(*)::int as \"Value\" from autopilot_log where project_id = {bare.Project.Id} and kind = 'article-facts' and needs"));
    }

    [Fact]
    public async Task The_owner_publishes_once_and_a_blocked_text_never_goes_out()
    {
        await using var t = await Setup();
        await t.Desk.Round(t.Project, default);
        var id = (await t.Row()).Id;
        var member = t.Ctx with { Role = "member" };
        await Assert.ThrowsAsync<AppError>(() => t.Desk.Publish(member, new(id), default));

        await t.Desk.Save(t.Ctx, new(id, "Tooth pain at night", "", Body + "\n\nRelief is guaranteed."));
        Assert.False(Ok(await t.Desk.Publish(t.Ctx, new(id), default)));
        Assert.Empty(t.Writer.Proposed);

        await t.Desk.Save(t.Ctx, new(id, "Tooth pain at night", "", Body));
        Assert.True(Ok(await t.Desk.Publish(t.Ctx, new(id, Draft: true), default)));
        Assert.False(Assert.Single(t.Writer.Proposed).Change.Edit.Create!.Publish);
        await Assert.ThrowsAsync<AppError>(() => t.Desk.Publish(t.Ctx, new(id), default));
        Assert.Single(t.Writer.Proposed);
        // Another website's article is not found.
        await using var other = await Setup();
        await Assert.ThrowsAsync<AppError>(() => other.Desk.Get(other.Ctx, new(id)));
    }

    [Fact]
    public async Task Ideas_come_from_searches_without_a_good_page_and_the_owner_orders_them()
    {
        object Row(string query, int impressions, double position) => new { keys = new[] { query, "https://acme.test/" }, clicks = 0, impressions, ctr = 0, position };
        app.Google.Answer = (url, body) => url.EndsWith("/sites") ? new { siteEntry = new[] { new { siteUrl = "sc-domain:acme.test", permissionLevel = "siteOwner" } } }
            : url.Contains("searchAnalytics") ? new { rows = new[] { Row("root canal aftercare", 90, 34), Row("wisdom tooth swelling", 50, 8), Row("acme dental opening", 70, 40) } } : null;
        await using var t = await Setup();
        await app.Call("gsc/setGscSite", new { projectId = t.Project.Id, accountId = await Connected(t.Project.Id), siteUrl = "sc-domain:acme.test" });
        await t.Desk.FindIdeas(t.Ctx, default);
        var list = JsonSerializer.SerializeToNode(await t.Desk.List(t.Ctx, default), JsonSerializerOptions.Web)!["ideas"]!.AsArray();
        var topics = list.Select(i => (string)i!["topic"]!).ToList();
        Assert.Contains("root canal aftercare", topics);
        Assert.DoesNotContain("wisdom tooth swelling", topics);
        Assert.DoesNotContain("acme dental opening", topics);

        await t.Desk.Move(t.Ctx, new((string)list[1]!["id"]!, true));
        var after = JsonSerializer.SerializeToNode(await t.Desk.List(t.Ctx, default), JsonSerializerOptions.Web)!["ideas"]!.AsArray();
        Assert.Equal(topics[1], (string)after[0]!["topic"]!);
    }

    async Task<string> Connected(string projectId)
    {
        var url = (string)(await app.Call("gsc/startGscLink", new { projectId, callbackURL = "/back" }))["url"]!;
        var state = Microsoft.AspNetCore.WebUtilities.QueryHelpers.ParseQuery(new Uri(url).Query)["state"];
        await app.Web.GetAsync($"/api/gsc/oauth/callback?code=good&state={state}");
        return "g-1";
    }

    static bool Ok(object answer) => (bool)JsonSerializer.SerializeToNode(answer, JsonSerializerOptions.Web)!["ok"]!;

    record Kept(string Id, string State, string Checks);

    sealed class Test(IServiceScope scope, Seo.Api.Data.Entities.Project project, FakeModel model, FakeWriter writer, ArticleDesk desk) : IAsyncDisposable
    {
        public Seo.Api.Data.Entities.Project Project => project;
        public FakeModel Model => model;
        public FakeWriter Writer => writer;
        public ArticleDesk Desk => desk;
        public Ctx Ctx => new("u", "owner@example.com", project.OrganizationId, "owner", project);
        SeoDb Db => scope.ServiceProvider.GetRequiredService<SeoDb>();
        public Task<Kept> Row() => Db.Database.SqlQuery<Kept>($"select id as \"Id\", state as \"State\", checks::text as \"Checks\" from articles where project_id = {project.Id} and title is not null").SingleAsync();
        public Task<int> Count(FormattableString sql) => Db.Database.SqlQuery<int>(sql).SingleAsync();
        public ValueTask DisposeAsync() { scope.Dispose(); return default; }
    }

    async Task<Test> Setup(string switches = "ask_articles = true", Profile? profile = null)
    {
        var id = (string)(await app.Call("projects/createProject", new { name = "Acme " + Guid.NewGuid().ToString("N")[..6], domain = "acme.test" }))["id"]!;
        var scope = app.Services.CreateScope();
        var (services, model, writer, world) = (scope.ServiceProvider, new FakeModel(), new FakeWriter(), new FakeWorld());
        var db = services.GetRequiredService<SeoDb>();
        await services.GetRequiredService<AutopilotState>().SaveProfile(id, profile ?? Dentist);
#pragma warning disable EF1002
        await db.Database.ExecuteSqlRawAsync($"update autopilot set seo_on = true, {switches} where project_id = '{id}'");
#pragma warning restore EF1002
        var ideas = ActivatorUtilities.CreateInstance<ArticleIdeas>(services, world);
        var desk = ActivatorUtilities.CreateInstance<ArticleDesk>(services, model, world, writer, ideas);
        return new(scope, await db.Projects.AsNoTracking().SingleAsync(p => p.Id == id), model, writer, desk);
    }

    sealed class FakeWorld : IArticleWorld
    {
        public Task<List<SitePage>> Pages(string website, int most) => Task.FromResult(Site);
        public Task<List<string>> Typed(string query, string language, string country, CancellationToken stop) => Task.FromResult(new List<string> { "tooth pain at night" });
    }

    sealed class FakeModel : IArticleModel
    {
        public bool Configured => true;
        public int Outlines, Sections;
        public string[] Doubts = [];
        public Task<T?> Ask<T>(string operation, string system, object input, JsonObject shape, int maxTokens, CancellationToken stop) where T : class
        {
            object answer = operation switch
            {
                "articles.outline" => new Outline("Tooth pain at night", "Why a tooth hurts more after dark.", ["Why it happens", "When to call"]),
                "articles.section" => new Section((Sections++ % 3) switch { 0 => Opening, 1 => Middle, _ => Last }),
                _ => new Unsupported(Doubts),
            };
            if (operation == "articles.outline") Outlines++;
            return Task.FromResult((T?)answer);
        }
    }

    sealed class FakeWriter : ISiteWriter
    {
        public List<(ProposedChange Change, bool Ask)> Proposed { get; } = [];
        public Task<string?> Kind(string projectId) => Task.FromResult<string?>("wordpress");
        public Task<PageSnapshot?> Read(string projectId, string url, CancellationToken stop = default) => Task.FromResult<PageSnapshot?>(null);
        public Task<ChangeResult> Propose(string projectId, ProposedChange change, bool ask, CancellationToken stop = default)
        {
            Proposed.Add((change, ask));
            return Task.FromResult(new ChangeResult("c" + Guid.NewGuid().ToString("N"), "applied", "Published.", "https://acme.test/new"));
        }
        public Task<ChangeResult> Apply(string projectId, string changeId, CancellationToken stop = default) => throw new NotSupportedException();
        public Task<ChangeResult> Undo(string projectId, string changeId, CancellationToken stop = default) => throw new NotSupportedException();
    }
}
