using System.Net;
using System.Net.Http.Json;
using System.Security.Cryptography;
using System.Text;
using System.Text.Json.Nodes;
using Microsoft.AspNetCore.Builder;
using Microsoft.AspNetCore.Hosting;
using Microsoft.AspNetCore.Http;
using Microsoft.EntityFrameworkCore;
using Microsoft.Extensions.DependencyInjection;
using Seo.Api.Autopilot;
using Seo.Api.Data;
using Seo.Api.Integrations;

namespace Seo.Tests;

/// <summary>Chithii played by this process: it takes leads and can be switched to fail.</summary>
public sealed class FakeChithii : IAsyncDisposable
{
    WebApplication server = null!;
    public string Url { get; private set; } = "";
    public List<JsonNode> Leads { get; } = [];
    public int Status { get; set; } = 201;

    public static async Task<FakeChithii> Start()
    {
        var fake = new FakeChithii();
        var host = WebApplication.CreateSlimBuilder();
        host.WebHost.UseUrls("http://127.0.0.1:0");
        fake.server = host.Build();
        fake.server.MapPost("/api/public/v1/leads", async (HttpContext http) =>
        {
            if (http.Request.Headers.Authorization != "Bearer ga_testkey123456") return Results.Unauthorized();
            var body = (await http.Request.ReadFromJsonAsync<JsonNode>())!;
            if (body["name"] is null) return Results.BadRequest();
            if (fake.Status != 201) return Results.StatusCode(fake.Status);
            lock (fake.Leads) fake.Leads.Add(body);
            return Results.Json(new { data = new { id = "ch-" + fake.Leads.Count, stage = "new" } }, statusCode: 201);
        });
        await fake.server.StartAsync();
        fake.Url = fake.server.Urls.First();
        return fake;
    }

    public ValueTask DisposeAsync() => server.DisposeAsync();

    /// <summary>Connects through the Integrations page and returns the webhook's path.</summary>
    public async Task<string> Connect(App app, string secret = "whsec-test")
    {
        Dictionary<string, string> values = new() { ["Chithii:Url"] = Url, ["Chithii:ApiKey"] = "ga_testkey123456", ["Chithii:ChatKey"] = "https://chithii.com/c/abcd1234" };
        var first = await app.Call("integrations/save", new { id = "chithii", values });
        Assert.True((bool)first["ok"]!, first.ToJsonString());
        Assert.True((bool)(await app.Call("integrations/save", new { id = "chithii", values = new Dictionary<string, string> { ["Chithii:WebhookSecret"] = secret } }))["ok"]!);
        var organization = (await app.Get<SeoDb>().Projects.SingleAsync(p => p.Id == app.ProjectId)).OrganizationId;
        return "/hooks/chithii/" + app.Get<SettingsStore>().Find(organization, "Chithii:HookKey")!.Value;
    }

    public static async Task<HttpStatusCode> Hook(App app, string path, object message, string secret = "whsec-test", int age = 0)
    {
        var body = System.Text.Json.JsonSerializer.Serialize(message);
        var t = DateTimeOffset.UtcNow.ToUnixTimeSeconds() - age;
        var v1 = Convert.ToHexStringLower(HMACSHA256.HashData(Encoding.UTF8.GetBytes(secret), Encoding.UTF8.GetBytes($"{t}.{body}")));
        var request = new HttpRequestMessage(HttpMethod.Post, path) { Content = new StringContent(body, Encoding.UTF8, "application/json") };
        request.Headers.Add("X-Chithii-Signature", $"t={t},v1={v1}");
        return (await app.Web.SendAsync(request)).StatusCode;
    }
}

public class ChithiiTests(App app) : IClassFixture<App>
{
    async Task<Lead> NewLead(string name) => (await app.Get<LeadBook>().Add(app.ProjectId, new NewLead(name, "manual") { Email = $"info@{Guid.NewGuid():N}.test" }))!.Value.Lead;
    async Task<Lead> Read(Lead lead) => (await app.Get<LeadBook>().Find(app.ProjectId, lead.Id))!;
    async Task Retry()
    {
        using var scope = app.Services.CreateScope();
        await ActivatorUtilities.CreateInstance<Handover>(scope.ServiceProvider).Retry();
    }
    Task DueNow() => app.Get<SeoDb>().Database.ExecuteSqlRawAsync("update chithii_handovers set next_at = now() where done_at is null");

    [Fact]
    public async Task A_lead_goes_over_once_waits_while_Chithii_is_down_or_paused_and_comes_back_won()
    {
        await using var chithii = await FakeChithii.Start();
        var handover = app.Get<IHandover>();
        await app.Call("integrations/remove", new { id = "chithii" });
        Assert.False(await handover.Connected(app.ProjectId));
        var path = await chithii.Connect(app);
        Assert.True(await handover.Connected(app.ProjectId));

        var lead = await NewLead("Dhaka Dental");
        await handover.Give(lead, "Asked for the price. " + new string('x', 5000));
        await handover.Give(lead, "again");
        var sent = Assert.Single(chithii.Leads);
        Assert.Equal("Dhaka Dental", (string)sent["name"]!);
        Assert.Equal(4000, ((string)sent["notes"]!).Length);
        Assert.Equal("ch-1", (await Read(lead)).ChithiiId);

        // Down: kept, and sent by the job later.
        chithii.Status = 503;
        var second = await NewLead("Gulshan Clinic");
        await handover.Give(second, "Wants a call.");
        Assert.Null((await Read(second)).ChithiiId);
        chithii.Status = 201;
        await DueNow();
        await app.Get<AutopilotState>().SaveProfile(app.ProjectId, new Profile());
        await app.Get<AutopilotState>().Pause(app.ProjectId, "test", "owner");
        await Retry();
        Assert.Single(chithii.Leads);
        await app.Get<SeoDb>().Database.ExecuteSqlRawAsync("update autopilot set paused_at = null");
        await Retry();
        Assert.Equal(2, chithii.Leads.Count);
        Assert.Equal("ch-2", (await Read(second)).ChithiiId);

        // Won and lost come back, only signed and fresh, and each event once.
        object Event(string id, string to) => new { id, @event = "lead.stage_changed", data = new { leadId = "ch-1", from = "new", to } };
        Assert.Equal(HttpStatusCode.Unauthorized, await FakeChithii.Hook(app, path, Event("e1", "WON"), "wrong"));
        Assert.Equal(HttpStatusCode.Unauthorized, await FakeChithii.Hook(app, path, Event("e1", "WON"), age: 600));
        Assert.Equal(HttpStatusCode.NotFound, await FakeChithii.Hook(app, "/hooks/chithii/nothing", Event("e1", "WON")));
        Assert.Equal(Stage.New, (await Read(lead)).Stage);
        Assert.Equal(HttpStatusCode.OK, await FakeChithii.Hook(app, path, Event("e1", "WON")));
        Assert.Equal(Stage.Won, (await Read(lead)).Stage);
        await app.Get<LeadBook>().Move(app.ProjectId, lead.Id, Stage.Interested, byUser: "Owner");
        Assert.Equal(HttpStatusCode.OK, await FakeChithii.Hook(app, path, Event("e1", "WON")));
        Assert.Equal(Stage.Interested, (await Read(lead)).Stage);
        Assert.Equal(HttpStatusCode.OK, await FakeChithii.Hook(app, path, Event("e2", "lost")));
        Assert.Equal(Stage.Lost, (await Read(lead)).Stage);
    }

    [Fact]
    public async Task An_unanswered_post_is_never_repeated_and_the_link_follows_the_goal()
    {
        await using var chithii = await FakeChithii.Start();
        await chithii.Connect(app);
        var handover = app.Get<IHandover>();
        var state = app.Get<AutopilotState>();

        chithii.Status = 504;
        var lead = await NewLead("Mirpur Gym");
        await handover.Give(lead, "Interested.");
        chithii.Status = 201;
        await DueNow();
        await Retry();
        Assert.Empty(chithii.Leads);

        async Task<string?> Link(string kind, string? value)
        {
            await state.SaveProfile(app.ProjectId, new Profile { Goal = new(kind, value), Areas = [new("Dhaka", "BD", 90, 23, 91, 24)] });
            return await handover.Link(app.ProjectId, lead);
        }
        var reference = lead.Id.Replace("-", "")[..8];
        Assert.Null(await Link("reply", null));
        Assert.StartsWith($"https://wa.me/8801711000000?text=", await Link("whatsapp", "01711-000000"));
        Assert.Contains(reference, Uri.UnescapeDataString((await Link("whatsapp", "01711-000000"))!));
        Assert.Equal("tel:+8801711000000", await Link("call", "01711000000"));
        Assert.Equal("https://acme.test/book", await Link("link", "https://acme.test/book"));
        Assert.Equal($"{chithii.Url}/c/abcd1234?utm_campaign=seo-{reference}", await Link("chithii", null));
    }

    [Fact]
    public async Task The_card_refuses_a_wrong_key_and_shows_the_code_for_the_owners_website()
    {
        await using var chithii = await FakeChithii.Start();
        var wrong = await app.Call("integrations/save", new { id = "chithii", values = new Dictionary<string, string> { ["Chithii:Url"] = chithii.Url, ["Chithii:ApiKey"] = "ga_wrongkey123456" } });
        Assert.False((bool)wrong["ok"]!);
        await chithii.Connect(app);
        Assert.Empty(chithii.Leads);
        var card = (await app.Call("integrations/list"))["items"]!.AsArray().Single(i => (string)i!["id"]! == "chithii")!;
        Assert.Contains("data-key=\"abcd1234\"", card["steps"]!.ToJsonString().Replace("\\u0022", "\""));
        Assert.Contains("/hooks/chithii/", card["steps"]!.ToJsonString());
    }
}
