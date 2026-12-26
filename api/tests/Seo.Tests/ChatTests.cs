using System.Net.Http.Json;
using System.Text.Json.Nodes;
using Microsoft.EntityFrameworkCore;
using Microsoft.Extensions.DependencyInjection;
using Seo.Api.Auth;
using Seo.Api.Autopilot;
using Seo.Api.Core;
using Seo.Api.Data;
using Seo.Api.Features;
using Seo.Api.Integrations;
using Seo.Api.Providers;

namespace Seo.Tests;

public class ChatTests(App app) : IClassFixture<App>
{
    const string GoogleKey = "AIza" + "SyA-abcdefghijklmnopqrstuvwxyz1Q3ZA";

    [Theory]
    [InlineData("here is my key " + GoogleKey + " please", "here is my key [Google key ••••Q3ZA] please")]
    [InlineData("sk-or-v1-abcdefabcdefabcd9999", "[OpenRouter key ••••9999]")]
    [InlineData("bot 123456789:AAHabcdefghijklmnopqrstuvwxyz012345", "bot [Telegram bot key ••••2345]")]
    [InlineData("https://hooks.slack.com/services/T0/B0/abcd", "[Slack webhook ••••abcd]")]
    [InlineData("me@example.com password: hunter22", "me@example.com password: [Password ••••]")]
    [InlineData("my app password is abcd efgh ijkl mnop", "my app password is [Password ••••]")]
    [InlineData("AbCd 1234 EfGh 5678 IjKl 9012", "[Password ••••]")]
    [InlineData("0123456789abcdef0123456789abcdef", "[Key ••••cdef]")]
    [InlineData("""{"web":{"client_id":"1.apps.googleusercontent.com","client_secret":"x"}}""", "[Google file ••••]")]
    public void Keys_and_passwords_are_hidden(string text, string expected) => Assert.Equal((expected, true), KeyShapes.Mask(text));

    [Theory]
    [InlineData("How do I improve my title tags?")]
    [InlineData("Is my password page indexed? the password is wrong")]
    [InlineData("Find more from this site with good data here")]
    [InlineData("how-to-fix-404-errors-on-a-shop-2026")]
    [InlineData("https://example.com/blog/how-to-choose-2026")]
    [InlineData("আমার ওয়েবসাইট কেমন চলছে?")]
    public void Ordinary_text_is_left_alone(string text) => Assert.Equal((text, false), KeyShapes.Mask(text));

    [Fact]
    public void Keys_of_services_we_cannot_use_are_offered_to_nobody() => Assert.Empty(KeyShapes.Recognize("sk-ant-api03-abcdefabcdefabcdef").Guesses);

    async Task<JsonNode> Send(string text)
    {
        var history = await app.Web.PostAsJsonAsync("/api/rpc/agent/getChatHistory", new { projectId = app.ProjectId });
        var last = (await history.Content.ReadFromJsonAsync<JsonNode>())!["turns"]!.AsArray().LastOrDefault();
        var response = await app.Web.PostAsJsonAsync("/api/rpc/agent/sendMessage", new { projectId = app.ProjectId, id = Guid.NewGuid(), parentId = (string?)last?["id"], text });
        var body = await response.Content.ReadAsStringAsync();
        Assert.True(response.IsSuccessStatusCode, body);
        return JsonNode.Parse(body.Trim().Split('\n')[^1])!;
    }

    async Task<T> With<T>(Func<IServiceProvider, Task<T>> work)
    {
        using var scope = app.Services.CreateScope();
        return await work(scope.ServiceProvider);
    }

    [Fact]
    public async Task A_key_sent_to_the_chat_is_neither_kept_nor_answered_by_a_model()
    {
        var turn = await Send("use this " + GoogleKey);
        Assert.Equal("complete", (string)turn["status"]!);
        Assert.Equal("use this [Google key ••••Q3ZA]", (string)turn["question"]!);
        Assert.Equal("any", (string)turn["activity"]![0]!["connect"]![0]!);
        var stored = await With(s => s.GetRequiredService<SeoDb>().AgentTurns.AsNoTracking().ToListAsync());
        Assert.DoesNotContain(stored, t => (t.Question + t.Answer + t.Activity).Contains(GoogleKey));
    }

    [Theory]
    [InlineData("Connect my mailbox", "mailbox")]
    [InlineData("how do I connect Gemini?", "ai")]
    [InlineData("wordpress connect koro", "website")]
    [InlineData("what is left to connect?", "ai,mailbox,website,search-console,chithii,telegram,email")]
    public async Task Connecting_shows_cards_without_asking_a_model(string text, string ids)
    {
        var turn = await Send(text);
        Assert.Equal("complete", (string)turn["status"]!);
        Assert.Equal(ids, string.Join(',', turn["activity"]![0]!["connect"]!.AsArray().Select(i => (string)i!)));
    }

    Task<AgentAnswers.Ready?> Answer(string text, bool ai) => With(async s =>
    {
        var db = s.GetRequiredService<SeoDb>();
        var project = await db.Projects.AsNoTracking().SingleAsync(p => p.Id == app.ProjectId);
        var ctx = new Ctx("u", "owner@example.com", project.OrganizationId, "owner") { OpenProject = project };
        CostScope.Current = ctx;
        return await AgentAnswers.For(s, ctx, text, false, ai);
    });

    Task<AutopilotState.Row> Row() => With(s => s.GetRequiredService<AutopilotState>().Read(app.ProjectId));
    Task<int> Sql(FormattableString sql) => With(s => s.GetRequiredService<SeoDb>().Database.ExecuteSqlAsync(sql));

    [Fact]
    public async Task The_chat_pauses_and_starts_again_but_not_over_a_stop_the_program_made()
    {
        await Sql($"insert into autopilot (project_id, customers_on) values ({app.ProjectId}, true) on conflict (project_id) do update set customers_on = true, paused_at = null, paused_by = null");
        Assert.Null(await Answer("How do I stop bots from visiting?", ai: true));
        await Answer("pause the autopilot", ai: true);
        Assert.NotNull((await Row()).PausedAt);
        await Answer("start the autopilot again", ai: true);
        Assert.Null((await Row()).PausedAt);

        await With(async s => { await s.GetRequiredService<AutopilotState>().Pause(app.ProjectId, "Many mails came back."); return 0; });
        var refused = await Answer("start the autopilot", ai: true);
        Assert.Contains("Many mails came back.", refused!.Answer);
        Assert.NotNull((await Row()).PausedAt);
    }

    [Fact]
    public async Task With_no_model_the_chat_still_says_what_happened_and_how_to_connect_one()
    {
        await With(async s => { await s.GetRequiredService<AutopilotState>().Log(app.ProjectId, Seo.Api.Autopilot.Half.Customers, "found", "Found 40 dentists in Dhaka"); return 0; });
        Assert.Contains("Found 40 dentists in Dhaka", (await Answer("What did you do today?", ai: false))!.Answer);
        Assert.Contains("\"ai\"", (await Answer("How do I rank higher?", ai: false))!.Item!.ToJsonString());
        Assert.Null(await Answer("How do I rank higher?", ai: true));
    }

    [Fact]
    public void Only_the_persons_own_words_can_start_the_autopilot_again()
    {
        Assert.True(AgentAnswers.AsksToStart("Please start it again"));
        Assert.False(AgentAnswers.AsksToStart("Show me the latest leads"));
    }
}
