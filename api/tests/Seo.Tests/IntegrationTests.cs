using System.Net;
using System.Text.Json.Nodes;
using Microsoft.Extensions.Configuration;
using Npgsql;
using Seo.Api.Integrations;

namespace Seo.Tests;

public class IntegrationTests(App app) : IClassFixture<App>
{
    async Task<JsonNode> Item(string id) => (await app.Call("integrations/list"))["items"]!.AsArray().Single(i => (string)i!["id"]! == id)!;

    [Fact]
    public async Task Saved_keys_work_at_once_and_never_come_back()
    {
        var config = app.Get<IConfiguration>();
        Assert.Equal("client", config["Google:ClientId"]);
        Assert.True((bool)(await Item("google-signin"))["fromFile"]!);

        var wrong = await app.Call("integrations/save", new { id = "google-signin", values = new Dictionary<string, string> { ["Google:ClientId"] = "nonsense" } });
        Assert.False((bool)wrong["ok"]!);
        Assert.Contains("googleusercontent", (string)wrong["message"]!);

        const string id = "123-abc.apps.googleusercontent.com", secret = "GOCSPX-verysecretvalue";
        var saved = await app.Call("integrations/save", new { id = "google-signin", values = new Dictionary<string, string> { ["Google:ClientId"] = id, ["Google:ClientSecret"] = secret } });
        Assert.True((bool)saved["ok"]!, saved.ToJsonString());
        Assert.Equal((id, secret), (config["Google:ClientId"], config["Google:ClientSecret"]));
        var item = await Item("google-signin");
        Assert.Equal("on", (string)item["status"]!);
        Assert.DoesNotContain("verysecret", (await app.Call("integrations/list")).ToJsonString());
        Assert.Equal("••••alue", (string)item["fields"]![1]!["hint"]!);

        await using var db = NpgsqlDataSource.Create(config["ConnectionStrings:Db"]!);
        await using var read = db.CreateCommand("select value from app_settings where key = 'Google:ClientSecret'");
        Assert.DoesNotContain("verysecret", (string)(await read.ExecuteScalarAsync())!);

        await app.Get<SettingsStore>().Load();
        Assert.Equal(secret, config["Google:ClientSecret"]);

        // Remove also switches off what the .env file sets.
        await app.Call("integrations/remove", new { id = "google-signin" });
        Assert.Equal("off", (string)(await Item("google-signin"))["status"]!);
        Assert.Equal("", config["Google:ClientId"]);
    }

    [Fact]
    public async Task Unknown_fields_and_strangers_are_refused()
    {
        Assert.Equal(HttpStatusCode.BadRequest, (await app.Try("integrations/save", new { id = "dataforseo", values = new Dictionary<string, string> { ["ConnectionStrings:Db"] = "x" } })).Status);
        using var stranger = app.CreateClient();
        Assert.Equal(HttpStatusCode.Unauthorized, (await stranger.PostAsync("/api/rpc/integrations/list", new StringContent("{}", System.Text.Encoding.UTF8, "application/json"))).StatusCode);
    }

    [Fact]
    public void Every_integration_is_complete()
    {
        var all = typeof(IIntegration).Assembly.GetTypes().Where(t => t.IsClass && !t.IsAbstract && t.IsAssignableTo(typeof(IIntegration)))
            .Select(t => ((IIntegration)Microsoft.Extensions.DependencyInjection.ActivatorUtilities.CreateInstance(app.Services, t)).Info).ToList();
        Assert.Equal(all.Count, all.Select(i => i.Id).Distinct().Count());
        foreach (var i in all)
        {
            Assert.Contains(i.Group, new[] { "start", "google", "ai", "customers", "data", "alerts", "advanced" });
            Assert.True(i.Unlocks.Length > 0 && i.Fields.Length > 0 && i.Steps.Length > 0, i.Id);
            Assert.All(i.Steps.Where(s => s.Url is not null), s => Assert.StartsWith("https://", s.Url));
        }
    }
}
