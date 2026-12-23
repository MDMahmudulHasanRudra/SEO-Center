using System.Net;
using System.Text;
using System.Text.Json.Nodes;
using Microsoft.AspNetCore.Builder;
using Microsoft.AspNetCore.Hosting;
using Microsoft.AspNetCore.Http;
using Microsoft.Extensions.Configuration;
using Microsoft.Extensions.DependencyInjection;
using Microsoft.Extensions.Logging.Abstractions;
using Org.BouncyCastle.Crypto.Parameters;
using Org.BouncyCastle.Crypto.Signers;
using Org.BouncyCastle.Security;
using Seo.Api.Core;
using Seo.Api.Crawl;
using Seo.Api.Providers;

namespace Seo.Tests;

public class CoverageTests(App app) : IClassFixture<App>
{
    static string Root()
    {
        for (var at = new DirectoryInfo(Path.GetDirectoryName(Source())!); at is not null; at = at.Parent)
            if (Directory.Exists(Path.Combine(at.FullName, "web", "contracts"))) return at.FullName;
        throw new InvalidOperationException("The project folder was not found");
    }
    static string Source([System.Runtime.CompilerServices.CallerFilePath] string path = "") => path;

    [Fact]
    public void Every_function_of_the_original_has_an_answer()
    {
        var wanted = File.ReadAllLines(Path.Combine(Root(), "web", "contracts", "functions.tsv")).Where(l => l != "").Select(l => l.Trim().Split('\t')).ToList();
        Assert.Equal(208, wanted.Count);
        Assert.Empty(wanted.Select(w => w[0]).Except(RpcHost.Entries.Keys));
        // A function that needs a project there must not be open without one here.
        Assert.Empty(wanted.Where(w => !RpcHost.Entries[w[0]].Scope.ToString().Equals(w[1], StringComparison.OrdinalIgnoreCase)).Select(w => w[0]));
    }

    [Fact]
    public void Every_function_the_new_pages_call_exists()
    {
        var called = Directory.GetFiles(Path.Combine(Root(), "web", "src", "api"), "*.ts").Where(f => Path.GetFileName(f) != "fn.ts").SelectMany(f => System.Text.RegularExpressions.Regex.Matches(File.ReadAllText(f), @"\(\s*""([\w-]+/\w+)""").Select(m => m.Groups[1].Value));
        Assert.Empty(called.Except(RpcHost.Entries.Keys));
    }

    [Fact]
    public async Task Spend_is_reported_by_day_feature_and_project()
    {
        var cache = app.Get<Cache>();
        var organization = (string)(await app.Call("organization/getOrganizationContext"))["organizationId"]!;
        await cache.RecordCost("dataforseo", "/v3/backlinks/summary/live", 0.02, organization, app.ProjectId);
        await cache.RecordCost("openrouter", "chat", 0.05, organization, null);
        await cache.RecordCost("openrouter", "chat", 9, "someone-else", null);
        var usage = await app.Call("billing/getBillingUsage", new { timezone = "Asia/Dhaka" });
        Assert.Equal(31, usage["days"]!.AsArray().Count);
        Assert.Equal(0.07, usage["days"]!.AsArray().Sum(d => (double)d!["usd"]!), 6);
        Assert.Equal(["AI model", "Backlinks"], usage["features"]!.AsArray().Select(f => (string)f!["label"]!));
        Assert.Equal(["Workspace", "Acme"], usage["projects"]!.AsArray().Select(f => (string)f!["label"]!));
        Assert.Equal(HttpStatusCode.NotFound, (await app.Try("billing/createTopUpCheckout", new { amountUsd = 20 })).Status);
        Assert.Equal(HttpStatusCode.NotFound, (await app.Try("account-deletion/getAccountDeletionStatus")).Status);
    }

    [Fact]
    public async Task Skills_can_be_downloaded()
    {
        var lines = (await app.Web.GetStringAsync("/skills")).Trim().Split('\n');
        Assert.Equal(12, lines.Length);
        foreach (var line in lines) Assert.StartsWith("---\nname: ", await app.Web.GetStringAsync(new Uri(line.Split(' ')[0]).AbsolutePath));
        Assert.Equal(HttpStatusCode.NotFound, (await app.Web.GetAsync("/skills/nope.md")).StatusCode);
    }

    [Fact]
    public void Shopify_signatures_are_checked_against_the_domain()
    {
        var secret = new Ed25519PrivateKeyParameters(new SecureRandom());
        const string parameters = "(\"@authority\" \"signature-agent\");keyid=\"k1\";expires=4102444800";
        string Sign(string host)
        {
            var text = Encoding.UTF8.GetBytes($"\"@authority\": {host}\n\"signature-agent\": \"https://shopify.com\"\n\"@signature-params\": {parameters}");
            var signer = new Ed25519Signer();
            signer.Init(true, secret);
            signer.BlockUpdate(text, 0, text.Length);
            return $"sig1=:{Convert.ToBase64String(signer.GenerateSignature())}:";
        }
        (string?, byte[])? key = ("k1", secret.GeneratePublicKey().GetEncoded());
        Assert.Null(ShopifySignature.Find("shop.com", "sig1=" + parameters, Sign("shop.com"), key));
        Assert.Equal(new("wrong_domain", "shop.com", "www.shop.com"), ShopifySignature.Find("shop.com", "sig1=" + parameters, Sign("www.shop.com"), key));
        Assert.Equal("invalid", ShopifySignature.Find("shop.com", "sig1=" + parameters, Sign("else.com"), key)!.Reason);
        Assert.Equal("invalid", ShopifySignature.Find("shop.com", "sig1=" + parameters, "sig1=:AAAA:", key)!.Reason);
        // Shopify unreachable, or another key: saved unchecked.
        Assert.Null(ShopifySignature.Find("shop.com", "sig1=" + parameters, Sign("else.com"), null));
        Assert.Null(ShopifySignature.Find("shop.com", "sig1=" + parameters, Sign("else.com"), ("k2", key.Value.Item2)));
    }

    [Fact]
    public async Task A_streamed_model_answer_is_put_together()
    {
        var lines = Array.Empty<string>();
        var asked = new List<JsonNode>();
        var builder = WebApplication.CreateSlimBuilder();
        builder.WebHost.UseUrls("http://127.0.0.1:0");
        await using var fake = builder.Build();
        fake.MapPost("/chat/completions", async (HttpContext http) =>
        {
            asked.Add((await http.Request.ReadFromJsonAsync<JsonNode>())!);
            if (lines.Length == 0) { http.Response.StatusCode = 402; await http.Response.WriteAsJsonAsync(new { error = new { message = "no credit" } }); return; }
            http.Response.ContentType = "text/event-stream";
            foreach (var line in lines) { await http.Response.WriteAsync(line + "\n\n"); await http.Response.Body.FlushAsync(); }
        });
        await fake.StartAsync();
        var config = new ConfigurationBuilder().AddInMemoryCollection(new Dictionary<string, string?> { ["OpenRouter:ApiKey"] = "test-key", ["OpenRouter:BaseUrl"] = fake.Urls.First() }).Build();
        var router = ActivatorUtilities.CreateInstance<OpenRouter>(app.Services, config, app.Get<Cache>(), NullLogger<OpenRouter>.Instance);
        var said = new StringBuilder();
        Task<JsonObject> Ask() => router.Stream(new() { ["messages"] = new JsonArray(OpenRouter.Said("user", "hi")) }, "chat", t => said.Append(t), default);
        static string Part(string delta, string rest = "") => $$"""data: {"choices":[{"delta":{{delta}}{{rest}}}]}""";

        lines = [": OPENROUTER PROCESSING", Part("""{"content":"Hel"}"""), Part("""{"content":"lo"}"""),
            Part("""{"tool_calls":[{"index":0,"id":"a","function":{"name":"list_projects","arguments":""}}]}"""), Part("""{"tool_calls":[{"index":0,"function":{"arguments":"{\"x\""}}]}"""), Part("""{"tool_calls":[{"index":0,"function":{"arguments":":1}"}},{"index":1,"id":"b","function":{"name":"whoami","arguments":"{}"}}]}"""),
            Part("{}", ""","finish_reason":"tool_calls" """), """data: {"choices":[],"usage":{"cost":0.001}}""", "data: [DONE]"];
        var message = await Ask();
        Assert.Equal("Hello", said.ToString());
        Assert.Equal("Hello", (string)message["content"]!);
        Assert.Equal(["list_projects", "whoami"], message["tool_calls"]!.AsArray().Select(c => (string)c!["function"]!["name"]!));
        Assert.Equal("""{"x":1}""", (string)message["tool_calls"]![0]!["function"]!["arguments"]!);
        Assert.True((bool)asked[0]["stream"]!);

        lines = [Part("""{"content":"cut"}"""), """data: {"error":{"code":429,"message":"slow down"},"choices":[]}"""];
        Assert.Equal("RATE_LIMITED", (await Assert.ThrowsAsync<AppError>(Ask)).Code);
        lines = [Part("""{"content":"cut"}""", ""","finish_reason":"length" """)];
        Assert.Equal("UPSTREAM_UNAVAILABLE", (await Assert.ThrowsAsync<AppError>(Ask)).Code);
        lines = [Part("""{"content":"cut"}""")];
        Assert.Equal("UPSTREAM_UNAVAILABLE", (await Assert.ThrowsAsync<AppError>(Ask)).Code);
        lines = [];
        Assert.Equal("INSUFFICIENT_CREDITS", (await Assert.ThrowsAsync<AppError>(Ask)).Code);
    }
}
