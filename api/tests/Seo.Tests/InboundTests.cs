using System.Net;
using System.Net.Http.Json;
using System.Text;
using System.Text.Json.Nodes;
using Microsoft.EntityFrameworkCore;
using Microsoft.Extensions.Configuration;
using Seo.Api.Autopilot;
using Seo.Api.Core;
using Seo.Api.Crawl;
using Seo.Api.Data;

namespace Seo.Tests;

public class InboundTests(App app) : IClassFixture<App>
{
    const string Site = "https://acme.test";

    async Task<string> On(object? extra = null)
    {
        var settings = JsonNode.Parse("""{"language":"en","color":"#112233","title":"","intro":"","button":"","consent":"","thanks":"","contact":true,"check":true,"whatsapp":"+8801712345678","phone":"","domains":["shop.example"]}""")!.AsObject();
        if (extra is not null) foreach (var (k, v) in System.Text.Json.JsonSerializer.SerializeToNode(extra)!.AsObject()) settings[k] = v?.DeepClone();
        var saved = await app.Call("forms/save", new { enabled = true, settings });
        Assert.True((bool)saved["ok"]!, saved.ToJsonString());
        app.Get<InboundLimit>().Clear();
        return (string)(await app.Call("forms/get"))["key"]!;
    }

    Dictionary<string, object?> Body(string key, string contact, string consent, int age = 10) => new()
    {
        ["form"] = "contact", ["name"] = "Rahim", ["contact"] = contact, ["message"] = "I need help", ["website"] = "", ["consent"] = true, ["v"] = FormSettings.Mark(consent),
        ["ts"] = app.Get<Forms>().Ticket(key, DateTimeOffset.UtcNow.AddSeconds(-age)), ["companyUrl"] = "",
    };
    async Task<string> Sentence() => (string)(await app.Call("forms/get"))["defaults"]!["en"]!["consent"]!;

    async Task<(HttpStatusCode Status, JsonNode Body, HttpResponseMessage Response)> Post(string key, object body, string? origin = Site, string type = "application/json")
    {
        var request = new HttpRequestMessage(HttpMethod.Post, $"/f/{key}/send") { Content = new StringContent(body as string ?? System.Text.Json.JsonSerializer.Serialize(body), Encoding.UTF8, type) };
        if (origin is not null) request.Headers.Add("Origin", origin);
        var response = await app.CreateClient(new() { HandleCookies = false }).SendAsync(request);
        var text = await response.Content.ReadAsStringAsync();
        return (response.StatusCode, text.StartsWith('{') ? JsonNode.Parse(text)! : new JsonObject(), response);
    }

    Task<int> Count(string sql) => app.Get<SeoDb>().Database.SqlQueryRaw<int>($"select count(*)::int as \"Value\" from {sql}").SingleAsync();

    [Fact]
    public async Task A_message_becomes_a_lead_with_the_consent_sentence_word_for_word()
    {
        var key = await On();
        var sentence = await Sentence();
        var sent = await Post(key, Body(key, "rahim@example.org", sentence));
        Assert.True((bool)sent.Body["ok"]!, sent.Body.ToJsonString());
        Assert.Equal(Site, sent.Response.Headers.GetValues("Access-Control-Allow-Origin").Single());
        var lead = (await app.Get<LeadBook>().Where("l.project_id = {0} and l.email = 'rahim@example.org'", app.ProjectId)).Single();
        Assert.Equal(sentence, lead.Consent!.Words);
        Assert.Equal("website-form", lead.Source);
        Assert.Contains("Acme", sentence);
        Assert.Equal(1, await Count("inbound_entries where contact = 'rahim@example.org'"));
        Assert.Equal(1, await Count("autopilot_log where kind = 'form' and text like 'Rahim wrote%' and ref in (select id from leads where email = 'rahim@example.org')"));
        // Sending again says the same and stores nothing new: nothing shows whether somebody is known.
        var again = await Post(key, Body(key, "rahim@example.org", sentence));
        Assert.Equal(sent.Body.ToJsonString(), again.Body.ToJsonString());
        Assert.Equal(1, await Count("inbound_entries where contact = 'rahim@example.org'"));
    }

    [Fact]
    public async Task Robots_hurry_and_missing_consent_store_nothing()
    {
        var key = await On();
        var sentence = await Sentence();
        var trap = Body(key, "bot@example.org", sentence);
        trap["companyUrl"] = "http://spam.example";
        Assert.True((bool)(await Post(key, trap)).Body["ok"]!);
        Assert.False((bool)(await Post(key, Body(key, "bot@example.org", sentence, age: 0))).Body["ok"]!);
        Assert.False((bool)(await Post(key, Body(key, "bot@example.org", sentence, age: 90_000))).Body["ok"]!);
        var forged = Body(key, "bot@example.org", sentence);
        forged["ts"] = "123";
        Assert.False((bool)(await Post(key, forged)).Body["ok"]!);
        var no = Body(key, "bot@example.org", sentence);
        no["consent"] = false;
        Assert.False((bool)(await Post(key, no)).Body["ok"]!);
        Assert.False((bool)(await Post(key, Body(key, "bot@example.org", "another sentence"))).Body["ok"]!);
        app.Get<InboundLimit>().Clear();
        Assert.False((bool)(await Post(key, Body(key, "not an address", sentence))).Body["ok"]!);
        Assert.Equal(0, await Count("inbound_entries where contact like '%bot@%' or contact = 'not an address'"));
    }

    [Fact]
    public async Task Only_the_owners_websites_may_post_and_only_as_json()
    {
        var key = await On();
        var body = Body(key, "cors@example.org", await Sentence());
        foreach (var origin in new[] { "https://evil.example", "https://acme.test.evil.example", "https://evilacme.test", "null", null })
        {
            var refused = await Post(key, body, origin);
            Assert.Equal(HttpStatusCode.Forbidden, refused.Status);
            Assert.False(refused.Response.Headers.Contains("Access-Control-Allow-Origin"));
        }
        Assert.Equal(HttpStatusCode.UnsupportedMediaType, (await Post(key, body, type: "text/plain")).Status);
        Assert.Equal(HttpStatusCode.RequestEntityTooLarge, (await Post(key, "{\"message\":\"" + new string('a', 20_000) + "\"}")).Status);
        Assert.Equal(HttpStatusCode.BadRequest, (await Post(key, "{oops")).Status);
        Assert.Equal(0, await Count("inbound_entries where contact = 'cors@example.org'"));

        app.Get<InboundLimit>().Clear();
        var preflight = new HttpRequestMessage(HttpMethod.Options, $"/f/{key}/send");
        preflight.Headers.Add("Origin", "https://www.shop.example");
        var answer = await app.CreateClient().SendAsync(preflight);
        Assert.Equal("https://www.shop.example", answer.Headers.GetValues("Access-Control-Allow-Origin").Single());
        Assert.False(answer.Headers.Contains("Access-Control-Allow-Credentials"));
    }

    [Fact]
    public async Task One_address_cannot_flood()
    {
        var key = await On();
        var sentence = await Sentence();
        var statuses = new List<HttpStatusCode>();
        for (var i = 0; i < 7; i++) statuses.Add((await Post(key, Body(key, $"flood{i}@example.org", sentence))).Status);
        Assert.Equal(HttpStatusCode.TooManyRequests, statuses[^1]);
        Assert.Equal(5, await Count("inbound_entries where contact like 'flood%'"));
        Assert.Equal("AB", PublicForms.Caller(IPAddress.Parse("::ffff:1.2.3.4")) == "1.2.3.4" ? "AB" : "");
        Assert.Equal(PublicForms.Caller(IPAddress.Parse("2001:db8:1:2::1")), PublicForms.Caller(IPAddress.Parse("2001:db8:1:2:ffff::9")));
    }

    [Fact]
    public async Task A_stranger_cannot_give_consent_for_a_found_business()
    {
        var key = await On();
        var sentence = await Sentence();
        var book = app.Get<LeadBook>();
        var (byDomain, _) = (await book.Add(app.ProjectId, new("Victim Dental", "places") { Website = "https://victim-dental.example", Email = "info@victim-dental.example", Phone = "+8801811111111" }))!.Value;
        var body = Body(key, "stranger@example.org", sentence);
        body["website"] = "victim-dental.example";
        Assert.True((bool)(await Post(key, body)).Body["ok"]!);
        Assert.True((bool)(await Post(key, Body(key, "+8801811111111", sentence))).Body["ok"]!);
        var after = (await book.Find(app.ProjectId, byDomain.Id))!;
        Assert.Null(after.Consent);
        Assert.Equal("info@victim-dental.example", after.Email);
        // Without an address on file, a stranger's mail still does not move in.
        var (bare, _) = (await book.Add(app.ProjectId, new("Bare Shop", "places") { Website = "https://bare-shop.example" }))!.Value;
        var second = Body(key, "other@example.org", sentence);
        second["website"] = "bare-shop.example";
        await Post(key, second);
        Assert.Null((await book.Find(app.ProjectId, bare.Id))!.Email);
    }

    [Fact]
    public async Task Html_and_control_characters_stay_harmless()
    {
        var key = await On(new { title = "<img src=x onerror=alert(1)></script>" });
        var body = Body(key, "html@example.org", await Sentence());
        body["name"] = "<script>@everyone\r\nBcc: x</script>";
        body["message"] = "<b>bold</b>\u0000";
        Assert.True((bool)(await Post(key, body)).Body["ok"]!);
        Assert.Equal(1, await Count("inbound_entries where contact = 'html@example.org' and name !~ '[<>@\\n]' and message = '<b>bold</b>'"));
        var client = app.CreateClient();
        var page = await client.GetStringAsync($"/f/{key}");
        Assert.DoesNotContain("<img", page);
        var script = await client.GetStringAsync($"/f/{key}/widget.js");
        Assert.DoesNotContain("</script>", script);
        Assert.DoesNotContain("innerHTML", script);
    }

    [Fact]
    public async Task The_hosted_page_can_be_framed_by_the_owner_only_and_loads_nothing_else()
    {
        var key = await On();
        var client = app.CreateClient();
        var page = await client.GetAsync($"/f/{key}");
        var policy = page.Headers.GetValues("Content-Security-Policy").Single();
        Assert.Contains("default-src 'none'", policy);
        Assert.Contains("frame-ancestors 'self' https://shop.example", policy);
        Assert.Contains("https://acme.test", policy);
        Assert.DoesNotContain("*", policy);
        Assert.False(page.Headers.Contains("Set-Cookie"));
        var widget = await client.GetByteArrayAsync($"/f/{key}/widget.js");
        Assert.True(widget.Length < 10_000, $"{widget.Length} bytes");
        await app.Call("forms/save", new { enabled = false, settings = new FormSettings() });
        foreach (var url in new[] { $"/f/{key}", $"/f/{key}/widget.js", "/f/nothing-like-a-key-at-all" }) Assert.Equal(HttpStatusCode.NotFound, (await client.GetAsync(url)).StatusCode);
        Assert.Equal(HttpStatusCode.NotFound, (await Post(key, new { })).Status);
    }

    [Fact]
    public async Task Saving_refuses_bad_values()
    {
        await On();
        foreach (var bad in new object[] { new FormSettings { Domains = ["*.com"] }, new FormSettings { Whatsapp = "hello" }, new FormSettings { Contact = false, Check = false } })
            Assert.False((bool)(await app.Call("forms/save", new { enabled = true, settings = bad }))["ok"]!);
        await app.Call("forms/save", new { enabled = true, settings = new FormSettings { Color = "red;}body{display:none" } });
        Assert.Equal("#2563eb", (string)(await app.Call("forms/get"))["settings"]!["color"]!);
    }

    [Fact]
    public async Task The_website_check_never_opens_a_private_address()
    {
        var web = new PublicWeb(new ConfigurationBuilder().Build());
        web.Resolve = (host, _) => Task.FromResult(new[] { IPAddress.Parse(host == "inside.example" ? "10.0.0.5" : IPAddress.TryParse(host, out var ip) ? ip.ToString() : "93.184.216.34") });
        var dialled = new List<IPEndPoint>();
        web.Dial = (to, _) => { dialled.Add(to); return new(new Answering("HTTP/1.1 302 Found\r\nLocation: http://169.254.169.254/latest/meta-data\r\nContent-Length: 0\r\nConnection: close\r\n\r\n")); };
        foreach (var address in new[] { "http://127.0.0.1", "http://[::1]", "http://169.254.169.254", "http://10.1.2.3", "inside.example", "http://user:pw@public.example", "public.example:8080", "file:///etc/passwd", "http://public.example" })
        {
            var (result, why) = await SiteCheck.Run(web, address, default);
            Assert.Null(result);
            Assert.False(string.IsNullOrEmpty(why), address);
        }
        Assert.All(dialled, to => Assert.Equal("93.184.216.34", to.Address.ToString()));
    }

    /// <summary>A server that says one thing and ignores what it is told.</summary>
    class Answering(string answer) : MemoryStream
    {
        readonly MemoryStream reply = new(Encoding.ASCII.GetBytes(answer));
        readonly TaskCompletionSource asked = new(TaskCreationOptions.RunContinuationsAsynchronously);
        public override void Write(byte[] buffer, int offset, int count) => asked.TrySetResult();
        public override void Write(ReadOnlySpan<byte> buffer) => asked.TrySetResult();
        public override ValueTask WriteAsync(ReadOnlyMemory<byte> buffer, CancellationToken stop = default) { asked.TrySetResult(); return default; }
        public override Task WriteAsync(byte[] buffer, int offset, int count, CancellationToken stop) { asked.TrySetResult(); return Task.CompletedTask; }
        public override async ValueTask<int> ReadAsync(Memory<byte> buffer, CancellationToken stop = default) { await asked.Task.WaitAsync(stop); return reply.Read(buffer.Span); }
    }

    class Box : IMailbox
    {
        public List<OutgoingMail> Sent { get; } = [];
        public Task<MailboxStatus> Status(CancellationToken stop = default) => Task.FromResult(new MailboxStatus(true, "hello@acme.test", true, null, true, null));
        public Task<Sent> Send(OutgoingMail mail, CancellationToken stop = default) { Sent.Add(mail); return Task.FromResult(new Sent("sent")); }
        public Task<int> Read(Func<IncomingMail, Task> handle, CancellationToken stop = default) => Task.FromResult(0);
        public Task<bool?> Reachable(string email, CancellationToken stop = default) => Task.FromResult<bool?>(true);
    }

    [Fact]
    public async Task The_report_goes_once_and_never_to_somebody_who_said_stop_or_while_paused()
    {
        await On();
        var db = app.Get<SeoDb>();
        var book = app.Get<LeadBook>();
        var box = new Box();
        var job = new SiteReportMail(db, box, book, app.Get<AutopilotState>());
        async Task<string> Entry(string email)
        {
            var (lead, _) = (await book.Add(app.ProjectId, new(email, "website-check") { Email = email, Consent = new(DateTime.UtcNow, "yes", "website check form") }))!.Value;
            var id = Guid.NewGuid().ToString();
            var result = Json.Write(new SiteCheck.Result("https://x.example/", 60, "Needs work", [new("https", "The page is not secure (no https)", "Turn on https.")]));
            await db.Database.ExecuteSqlAsync($"insert into inbound_entries (id, project_id, lead_id, kind, name, contact, result) values ({id}, {app.ProjectId}, {lead.Id}, 'check', '', {email}, {result}::jsonb)");
            return id;
        }
        var first = await Entry("report@example.org");
        await job.Send(first);
        await job.Send(first);
        await job.Send(await Entry("report@example.org"));
        var mail = Assert.Single(box.Sent);
        Assert.Contains("Turn on https.", mail.Text);
        Assert.Contains("STOP", mail.Text);

        var organization = await db.Projects.Where(p => p.Id == app.ProjectId).Select(p => p.OrganizationId).SingleAsync();
        await book.Block(organization, "email", "stopped@example.org", "asked");
        await job.Send(await Entry("stopped@example.org"));
        await app.Get<AutopilotState>().SaveProfile(app.ProjectId, new());
        await app.Get<AutopilotState>().Pause(app.ProjectId, "test", "a person");
        await job.Send(await Entry("paused@example.org"));
        Assert.Single(box.Sent);
        await db.Database.ExecuteSqlAsync($"update autopilot set paused_at = null where project_id = {app.ProjectId}");
    }

    [Fact]
    public async Task A_website_check_on_the_form_shows_three_problems_and_a_test_adds_no_lead()
    {
        var key = await On();
        var web = app.Get<PublicWeb>();
        var (resolve, dial) = (web.Resolve, web.Dial);
        const string html = "<html><head></head><body><h1>Shop</h1></body></html>";
        web.Resolve = (_, _) => Task.FromResult(new[] { IPAddress.Parse("93.184.216.34") });
        web.Dial = (_, _) => new(new Answering($"HTTP/1.1 200 OK\r\nContent-Type: text/html\r\nContent-Length: {html.Length}\r\nConnection: close\r\n\r\n{html}"));
        try
        {
            var body = Body(key, "check@example.org", await Sentence());
            body["form"] = "check";
            body["website"] = "http://shop-to-check.example";
            var checkedSite = await Post(key, body);
            Assert.True((bool)checkedSite.Body["ok"]!, checkedSite.Body.ToJsonString());
            Assert.Equal(3, checkedSite.Body["problems"]!.AsArray().Count);
            Assert.InRange((int)checkedSite.Body["score"]!, 0, 99);
            // No mailbox is connected here, so no mail is promised.
            Assert.DoesNotContain("email you", (string)checkedSite.Body["message"]!);
            Assert.Equal(1, await Count("leads where email = 'check@example.org' and source = 'website-check' and website = 'http://shop-to-check.example' and consent is not null"));
        }
        finally { (web.Resolve, web.Dial) = (resolve, dial); }
        var before = await Count("leads");
        Assert.True((bool)(await app.Call("forms/test"))["ok"]!);
        Assert.Equal(before, await Count("leads"));
    }
}
