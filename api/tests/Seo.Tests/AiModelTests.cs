using System.Text;
using System.Text.Json.Nodes;
using Microsoft.AspNetCore.Builder;
using Microsoft.AspNetCore.Hosting;
using Microsoft.AspNetCore.Http;
using Microsoft.EntityFrameworkCore;
using Microsoft.Extensions.Configuration;
using Microsoft.Extensions.DependencyInjection;
using Microsoft.Extensions.Logging.Abstractions;
using Seo.Api.Auth;
using Seo.Api.Core;
using Seo.Api.Crawl;
using Seo.Api.Data;
using Seo.Api.Features;
using Seo.Api.Integrations;
using Seo.Api.Providers;

namespace Seo.Tests;

public class AiModelTests(App app) : IClassFixture<App>
{
    public record Reply(int Status, string Body, string Type = "application/json");
    public record Asked(string Path, string? Auth, JsonNode? Body);
    record Answered(string Name, string[] Tags);

    /// <summary>A model server in this process. Whatever host a provider has, its requests land here.</summary>
    sealed class Fake : DelegatingHandler, IHttpClientFactory, IAsyncDisposable
    {
        WebApplication server = null!;
        public List<Asked> Got { get; } = [];
        public Func<Asked, Reply> Answer { get; set; } = _ => Said("ok");
        public HttpClient CreateClient(string name) => new(this, false);
        public static async Task<Fake> Start()
        {
            var fake = new Fake { InnerHandler = new HttpClientHandler() };
            var builder = WebApplication.CreateSlimBuilder();
            builder.WebHost.UseUrls("http://127.0.0.1:0");
            fake.server = builder.Build();
            fake.server.Map("/{**path}", async (HttpContext http) =>
            {
                var text = await new StreamReader(http.Request.Body).ReadToEndAsync();
                var asked = new Asked(http.Request.Path, http.Request.Headers.Authorization.ToString() is { Length: > 0 } auth ? auth : null, text == "" ? null : JsonNode.Parse(text));
                fake.Got.Add(asked);
                var reply = fake.Answer(asked);
                http.Response.StatusCode = reply.Status;
                http.Response.ContentType = reply.Type;
                await http.Response.WriteAsync(reply.Body);
            });
            await fake.server.StartAsync();
            return fake;
        }
        protected override Task<HttpResponseMessage> SendAsync(HttpRequestMessage request, CancellationToken stop)
        {
            var here = new Uri(server.Urls.First());
            request.RequestUri = new UriBuilder(request.RequestUri!) { Scheme = "http", Host = here.Host, Port = here.Port }.Uri;
            return base.SendAsync(request, stop);
        }
        public async ValueTask DisposeAsync() { await server.DisposeAsync(); Dispose(); }
    }

    static Reply Said(string content) => new(200, new JsonObject { ["choices"] = new JsonArray(new JsonObject { ["message"] = new JsonObject { ["role"] = "assistant", ["content"] = content, ["reasoning"] = "hm" } }) }.ToJsonString());
    static Reply Events(params string[] data) => new(200, string.Concat(data.Select(d => $"data: {d}\n\n")) + "data: [DONE]\n\n", "text/event-stream");
    const string Call = """{"id":"","type":"function","function":{"name":"find","arguments":"{}"},"extra_content":{"google":{"thought_signature":"SIG"}}}""";
    static JsonObject Hello() => new() { ["messages"] = new JsonArray(OpenRouter.Said("user", "hi")) };
    static readonly ModelTool[] Tools = [new("find", "Finds.", Shape.Of(("q", Shape.Text())), (_, _) => Task.FromResult<object?>("found"))];
    static readonly JsonObject Wanted = Shape.Of(("name", Shape.Text()), ("tags", Shape.List(Shape.Text(), 1, 3)));

    static Dictionary<string, string?> Settings(string provider, string? key = "test-key-123456", string? model = null) => new() { ["Ai:Provider"] = provider, ["Ai:ApiKey"] = key, ["Ai:Model"] = model };
    OpenRouter Router(Fake fake, Dictionary<string, string?> settings) =>
        ActivatorUtilities.CreateInstance<OpenRouter>(app.Services, (IHttpClientFactory)fake, (IConfiguration)new ConfigurationBuilder().AddInMemoryCollection(settings).Build(), app.Get<Cache>(), NullLogger<OpenRouter>.Instance);

    [Fact]
    public void Old_keys_still_mean_openrouter_and_sample_stays_sample()
    {
        AiSetup From(params (string, string)[] values) => AiSetup.From(k => values.FirstOrDefault(v => v.Item1 == k).Item2);
        var old = From(("OpenRouter:ApiKey", "sk-or-x"), ("OpenRouter:BaseUrl", "http://proxy/v1/"));
        Assert.Equal(("openrouter", "sk-or-x", "~openai/gpt-luna-latest", "http://proxy/v1"), (old.Provider.Id, old.Key, old.Model, old.Url));
        Assert.True(From(("OpenRouter:ApiKey", "sample")).Sample);
        var picked = From(("Ai:Provider", "gemini"), ("Ai:ApiKey", "AIza"), ("Ai:BaseUrl", "http://elsewhere"), ("OpenRouter:ApiKey", "sk-or-x"), ("OpenRouter:Model", "old/model"));
        Assert.Equal(("AIza", "gemini-3.5-flash-lite", "https://generativelanguage.googleapis.com/v1beta/openai"), (picked.Key, picked.Model, picked.Url));
        Assert.Equal("z-ai/glm-5.3:free", From(("Ai:Provider", "openrouter"), ("Ai:ApiKey", "k")).Model);
        Assert.False(From(("Ai:Provider", "groq"), ("OpenRouter:ApiKey", "sk-or-x")).Configured);
        Assert.True(From(("Ai:Provider", "ollama")).Configured);
    }

    [Fact]
    public async Task A_streamed_tool_call_goes_round_with_its_thought_signature()
    {
        await using var fake = await Fake.Start();
        fake.Answer = _ => Events("""{"choices":[{"delta":{"content":"Look"}}]}""", """{"choices":[{"delta":{"tool_calls":[{"id":"a","function":{"name":"find","arguments":"{}"},"extra_content":{"google":{"thought_signature":"SIG"}}}]}}]}""",
            """{"choices":[{"delta":{"tool_calls":[{"id":"b","function":{"name":"find","arguments":"{}"}}]},"finish_reason":"tool_calls"}]}""");
        var router = Router(fake, Settings("gemini"));
        var said = new StringBuilder();
        var body = Hello();
        body["tools"] = OpenRouter.Describe(Tools);
        var message = await router.Stream(body, "chat", t => said.Append(t), default);
        Assert.Equal("Look", said.ToString());
        Assert.Equal(["a", "b"], message["tool_calls"]!.AsArray().Select(c => (string)c!["id"]!));
        Assert.Equal("SIG", (string)message["tool_calls"]![0]!["extra_content"]!["google"]!["thought_signature"]!);
        Assert.DoesNotContain("additionalProperties", fake.Got[0].Body!["tools"]!.ToJsonString());
        Assert.Null(fake.Got[0].Body!["reasoning"]);

        fake.Answer = _ => Events("""{"choices":[{"delta":{"content":"Done"},"finish_reason":"stop"}]}""");
        var next = new JsonObject { ["messages"] = new JsonArray(OpenRouter.Said("user", "hi"), message.DeepClone(), await router.Run(Tools, message["tool_calls"]![0]!, default)) };
        Assert.Equal("Done", (string)(await router.Stream(next, "chat", _ => { }, default))["content"]!);
        Assert.Contains("thought_signature", fake.Got[1].Body!.ToJsonString());
    }

    [Fact]
    public async Task Without_schema_support_the_answer_is_asked_in_words_and_repaired()
    {
        await using var fake = await Fake.Start();
        var turn = 0;
        fake.Answer = asked => asked.Body!["response_format"] is not null ? new(400, """{"error":{"message":"response_format is not supported"}}""")
            : ++turn switch
            {
                1 => new(200, """{"choices":[{"message":{"role":"assistant","content":null,"tool_calls":[""" + Call + "]}}]}"),
                2 => Said("Here you go: not json"),
                _ => Said("```json\n{\"name\":\"Acme\",\"tags\":[\"a\"]}\n```"),
            };
        var made = await Router(fake, Settings("groq")).Ask<Answered>("x", "Be brief.", new { }, Wanted, "low", 500, default, Tools);
        Assert.Equal("Acme", made!.Name);
        var first = fake.Got[0].Body!;
        Assert.Null(first["response_format"]);
        Assert.Null(first["reasoning_effort"]);
        Assert.Null(first["max_tokens"]);
        Assert.Equal(500, (int)first["max_completion_tokens"]!);
        Assert.Contains("JSON schema", (string)first["messages"]![0]!["content"]!);
        var last = fake.Got[^1].Body!;
        Assert.Null(last["tools"]);
        Assert.DoesNotContain("\"reasoning\"", last["messages"]!.ToJsonString());
        Assert.Contains("\"tool_call_id\"", last["messages"]!.ToJsonString());
    }

    [Fact]
    public async Task Openrouter_keeps_its_own_fields_and_schema_with_tools()
    {
        await using var fake = await Fake.Start();
        fake.Answer = _ => Said("""{"name":"Acme","tags":[]}""");
        Assert.NotNull(await Router(fake, new() { ["OpenRouter:ApiKey"] = "old-key-123456" }).Ask<Answered>("x", "s", new { }, Wanted, "high", 500, default, Tools));
        var body = fake.Got.Single().Body!;
        Assert.Equal("high", (string)body["reasoning"]!["effort"]!);
        Assert.True((bool)body["response_format"]!["json_schema"]!["strict"]!);
        Assert.NotNull(body["tools"]);
    }

    [Fact]
    public async Task Chithii_ai_uses_the_model_that_is_there_and_keeps_answers_short()
    {
        await using var fake = await Fake.Start();
        fake.Answer = asked => asked.Path.EndsWith("/models") ? new(200, """{"data":[{"id":"loaded-model"}]}""") : Said("""{"name":"Acme","tags":["a"]}""");
        Assert.NotNull(await Router(fake, Settings("chithii")).Ask<Answered>("x", "s", new { }, Wanted, "high", 16_000, default));
        var body = fake.Got[^1].Body!;
        Assert.Equal(("loaded-model", 2500), ((string)body["model"]!, (int)body["max_tokens"]!));
        Assert.NotNull(body["response_format"]);
        Assert.Null(body["reasoning_effort"]);
        Assert.Equal("Bearer test-key-123456", fake.Got[^1].Auth);
        Assert.Equal(TimeSpan.FromMinutes(2.4), Router(fake, Settings("chithii")).Allow(TimeSpan.FromMinutes(1)));
        Assert.Equal(TimeSpan.FromMinutes(1), Router(fake, Settings("gemini")).Allow(TimeSpan.FromMinutes(1)));

        await Router(fake, Settings("chithii")).Chat(Hello(), "x");
        Assert.Equal(2500, (int)fake.Got[^1].Body!["max_tokens"]!);
    }

    [Fact]
    public async Task Chithii_ai_is_made_to_start_with_the_tool_an_answer_needs()
    {
        await using var fake = await Fake.Start();
        var turn = 0;
        fake.Answer = asked => asked.Path.EndsWith("/models") ? new(200, """{"data":[{"id":"loaded-model"}]}""")
            : ++turn == 1 ? new(200, """{"choices":[{"message":{"role":"assistant","content":null,"tool_calls":[""" + Call + "]}}]}") : Said("""{"name":"Acme","tags":["a"]}""");
        ModelTool[] needed = [Tools[0] with { First = true }];
        Assert.NotNull(await Router(fake, Settings("chithii")).Ask<Answered>("x", "s", new { }, Wanted, "high", 500, default, needed));
        var asked = fake.Got.Where(g => g.Body is not null).Select(g => g.Body!).ToList();
        Assert.Equal((2, needed[0].Name), (asked.Count, (string)asked[0]["tool_choice"]!["function"]!["name"]!));
        Assert.NotNull(asked[1]["tools"]);
        Assert.Null(asked[1]["tool_choice"]);

        await Router(fake, Settings("gemini")).Ask<Answered>("x", "s", new { }, Wanted, "high", 500, default, needed);
        Assert.Null(fake.Got[^1].Body!["tool_choice"]);
    }

    [Fact]
    public async Task Chithii_ai_gets_the_facts_in_the_chat_instead_of_tools()
    {
        await using var fake = await Fake.Start();
        fake.Answer = asked => asked.Path.EndsWith("/models") ? new(200, """{"data":[{"id":"loaded-model"}]}""") : Events("""{"choices":[{"delta":{"content":"Fix the titles."}}]}""");
        var db = app.Get<SeoDb>();
        var project = await db.Projects.SingleAsync(p => p.Id == app.ProjectId);
        var member = await db.Members.SingleAsync(m => m.OrganizationId == project.OrganizationId);
        var audit = new Seo.Api.Data.Entities.Audit { Id = Guid.NewGuid().ToString(), ProjectId = project.Id, StartedByUserId = member.UserId, StartUrl = "https://acme.test/", Status = "completed", StartedAt = Clock.NowIso() };
        var page = new Seo.Api.Data.Entities.AuditPage { Id = Guid.NewGuid().ToString(), AuditId = audit.Id, Url = "https://acme.test/no-title" };
        db.Audits.Add(audit);
        db.AuditPages.Add(page);
        db.AuditIssues.Add(new() { Id = Guid.NewGuid().ToString(), AuditId = audit.Id, PageId = page.Id, PageUrl = page.Url, IssueType = "missing-title", Severity = "critical" });
        await db.SaveChangesAsync();

        async Task<(string Answer, JsonNode Body)> Ask(string question)
        {
            var turn = new Agent.Turn { Id = Guid.NewGuid().ToString(), Position = 0, UpdatedAt = Clock.NowIso(), Question = question };
            var run = ActivatorUtilities.CreateInstance<AgentRun>(app.Services.CreateScope().ServiceProvider, Router(fake, Settings("chithii")));
            await run.Answer(new Ctx(member.UserId, "owner@acme.test", project.OrganizationId, "owner", project), turn, null, [], null, "http://localhost", _ => { }, () => Task.FromResult(true), default);
            return (turn.Answer, fake.Got[^1].Body!);
        }

        var (answer, body) = await Ask("What should I fix first?");
        Assert.Equal("Fix the titles.", answer);
        Assert.Null(body["tools"]);
        var facts = (string)body["messages"]![0]!["content"]!;
        Assert.Contains("missing-title", facts);
        Assert.Contains("https://acme.test/no-title", facts);
        Assert.Contains("in English", (string)body["messages"]![1]!["content"]!);
        Assert.Contains("in Bangla.", (string)(await Ask("আগে কী ঠিক করব?")).Body["messages"]![1]!["content"]!);
    }

    [Theory]
    [InlineData("gemini", 400, """[{"error":{"code":400,"message":"Please pass a valid API key","status":"INVALID_ARGUMENT"}}]""", "AUTH_CONFIG_MISSING", "did not accept the API key")]
    [InlineData("mistral", 401, """{"detail":"Invalid API Key"}""", "AUTH_CONFIG_MISSING", "did not accept")]
    [InlineData("openrouter", 402, """{"error":{"message":"no credit","code":402}}""", "INSUFFICIENT_CREDITS", "out of credit")]
    [InlineData("gemini", 429, """[{"error":{"code":429,"message":"Quota exceeded","status":"RESOURCE_EXHAUSTED"}}]""", "RATE_LIMITED", "midnight Pacific")]
    [InlineData("groq", 503, "<html><body>Bad gateway</body></html>", "UPSTREAM_UNAVAILABLE", "having trouble")]
    [InlineData("other", 200, "<html>Welcome</html>", "UPSTREAM_UNAVAILABLE", "not an AI answer")]
    [InlineData("other", 404, """{"error":"model 'm' not found"}""", "UPSTREAM_UNAVAILABLE", "does not have the model")]
    public async Task Every_shape_of_refusal_becomes_a_sentence(string provider, int status, string answer, string code, string says)
    {
        await using var fake = await Fake.Start();
        fake.Answer = _ => new(status, answer, answer.StartsWith('<') ? "text/html" : "application/json");
        var settings = Settings(provider, model: "m");
        settings["Ai:BaseUrl"] = "http://model.test/v1";
        var router = Router(fake, settings);
        foreach (var ask in new Func<Task>[] { () => router.Chat(Hello(), "x"), () => router.Stream(Hello(), "x", _ => { }, default) })
        {
            var error = await Assert.ThrowsAsync<AppError>(ask);
            Assert.Equal(code, error.Code);
            Assert.Contains(says, error.Message);
        }
    }

    [Fact]
    public async Task The_connection_test_speaks_plainly()
    {
        await using var fake = await Fake.Start();
        var test = new AiModel(fake, app.Get<PublicWeb>());
        Task<Check> Try(Dictionary<string, string?> settings) => test.Test(new Values(k => settings.GetValueOrDefault(k)), default);

        fake.Answer = _ => new(429, """[{"error":{"code":429,"message":"Quota exceeded"}}]""");
        var limited = await Try(Settings("gemini"));
        Assert.True(limited.Ok);
        Assert.Contains("used up", limited.Message);

        fake.Answer = _ => new(400, """[{"error":{"message":"Please pass a valid API key"}}]""");
        Assert.False((await Try(Settings("gemini"))).Ok);

        fake.Got.Clear();
        fake.Answer = _ => new(200, """{"data":[{"id":"qwen3:8b"}]}""");
        var local = await Try(Settings("ollama"));
        Assert.True(local.Ok, local.Message);
        Assert.Equal(("/v1/models", (string?)null), (fake.Got.Single().Path, fake.Got.Single().Auth));
        Assert.False((await Try(Settings("ollama", model: "missing"))).Ok);
        Assert.False((await Try(Settings("gemini", "gsk_abc"))).Ok);
        Assert.False((await Try(Settings("gemini", "rudra_abc"))).Ok);

        fake.Got.Clear();
        var own = await Try(Settings("chithii", "rudra_abc"));
        Assert.True(own.Ok, own.Message);
        Assert.Equal(("/v1/models", (string?)"Bearer rudra_abc"), (fake.Got.Single().Path, fake.Got.Single().Auth));
        fake.Answer = _ => new(401, "");
        Assert.Contains("did not accept the API key", (await Try(Settings("chithii", "rudra_abc"))).Message);
        Assert.True((await Try(Settings("gemini", "sample"))).Ok);

        var listed = (await app.Call("integrations/list"))["items"]!.AsArray().Single(i => (string)i!["id"]! == "ai")!;
        Assert.Equal("on", (string)listed["status"]!);
    }
}
