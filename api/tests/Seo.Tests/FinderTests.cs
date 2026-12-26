using System.Net;
using System.Net.Sockets;
using System.Text.Json;
using Hangfire;
using Microsoft.AspNetCore.Builder;
using Microsoft.AspNetCore.Hosting;
using Microsoft.AspNetCore.Http;
using Microsoft.EntityFrameworkCore;
using Microsoft.Extensions.Configuration;
using Microsoft.Extensions.Logging.Abstractions;
using Seo.Api.Autopilot;
using Seo.Api.Autopilot.Finder;
using Seo.Api.Core;
using Seo.Api.Crawl;
using Seo.Api.Data;
using Seo.Api.Features;

namespace Seo.Tests;

public class FinderTests(App app) : IClassFixture<App>
{
    static readonly Area Dhaka = new("Dhaka, Bangladesh", "BD", 90.3, 23.7, 90.5, 23.9);
    static IConfiguration Config(params (string Key, string Value)[] values) => new ConfigurationBuilder().AddInMemoryCollection(values.Select(v => new KeyValuePair<string, string?>(v.Key, v.Value))).Build();

    static string Place(string id, string name, string word, string? email = null, string? website = null, double lon = 90.4) =>
        JsonSerializer.Serialize(new { id, name, category = word, words = new[] { "health_care", word }, website, email, phone = "0171100000" + id[1], socials = new[] { "https://facebook.com/" + id }, country = "BD", city = "Dhaka", address = "Road 1", lon, lat = 23.8, confidence = 0.9, dataset = "meta", licence = "CDLA-Permissive-2.0" });

    [Fact]
    public void Kinds_are_many_grouped_and_safe_to_put_into_sql()
    {
        Assert.InRange(PlaceKinds.All.Length, 50, 75);
        Assert.InRange(PlaceKinds.All.Select(k => k.Group).Distinct().Count(), 8, 12);
        Assert.Equal(PlaceKinds.All.Length, PlaceKinds.All.Select(k => k.Id).Distinct().Count());
        Assert.All(PlaceKinds.All.SelectMany(k => k.Words), w => Assert.Matches("^[a-z0-9_]+$", w));
        var culture = Thread.CurrentThread.CurrentCulture;
        Thread.CurrentThread.CurrentCulture = new("de-DE");
        try
        {
            var sql = PlacesImport.Sql("2026-12-16.0", Dhaka with { Label = "'; drop table places; --" });
            Assert.DoesNotContain("drop table", sql);
            Assert.Contains("BETWEEN 90.3 AND 90.5", sql);
            Assert.Contains("confidence >= 0.5", sql);
            Assert.Contains("memory_limit='400MB'", sql);
        }
        finally { Thread.CurrentThread.CurrentCulture = culture; }
    }

    [Fact]
    public async Task A_missing_program_is_said_plainly()
    {
        var tool = new PlacesTool(Config(("Places:DuckDb", "no-such-program-here")), null!);
        var error = await Assert.ThrowsAsync<AppError>(() => tool.Run("select 1;", _ => Task.CompletedTask, default));
        Assert.Equal(PlacesTool.Missing, error.Message);
    }

    [Fact]
    public async Task Leads_are_found_once_from_one_shared_import()
    {
        var tool = app.Get<PlacesTool>();
        var runs = 0;
        tool.Releases = _ => Task.FromResult("<x><CommonPrefixes><Prefix>release/2026-11-01.0/</Prefix></CommonPrefixes><CommonPrefixes><Prefix>release/2026-12-16.0/</Prefix></CommonPrefixes></x>");
        tool.Run = async (sql, line, _) =>
        {
            runs++;
            Assert.Contains("release/2026-12-16.0/", sql);
            await line(Place("p1", "Smile Dental", "dental_clinic", "info@smile.example"));
            await line(Place("p2", "Tooth House", "dental_clinic", "hello@tooth.example"));
            await line(Place("p3", "Blocked Dental", "dental_clinic", "info@blocked.example"));
            await line(Place("p4", "Noodle Bar", "restaurant", "info@noodle.example"));
            await line(Place("p5", "Far Dental", "dental_clinic", "info@far.example", lon: 91.5));
        };
        var state = app.Get<AutopilotState>();
        var book = app.Get<LeadBook>();
        var project = app.ProjectId;
        var organization = await app.Get<SeoDb>().Projects.Where(p => p.Id == project).Select(p => p.OrganizationId).FirstAsync();
        await book.Block(organization, "email", "info@blocked.example", "asked");

        Assert.Equal("idle", (string)(await app.Call("finder/run"))["state"]!);
        await state.SaveProfile(project, new() { Kinds = ["dentist"], Areas = [Dhaka] });

        await app.Call("finder/run");
        var status = await app.Call("finder/status");
        for (var i = 0; i < 100 && (string)status["state"]! == "working"; i++) { await Task.Delay(200); status = await app.Call("finder/status"); }
        Assert.Equal("ready", (string)status["state"]!);
        Assert.Equal(2, (int)status["found"]!);

        var leads = await book.Where("l.project_id = {0} order by l.name", project);
        Assert.Equal(["Smile Dental", "Tooth House"], leads.Select(l => l.Name));
        var lead = leads[0];
        Assert.Equal(("info@smile.example", "role", "Dentists", "+8801711000001"), (lead.Email, lead.EmailKind, lead.Category, lead.Phone));
        Assert.Contains("CDLA", lead.Licence);
        Assert.NotNull(lead.CheckedAt);
        Assert.True(lead.Score >= 60);
        Assert.Contains(lead.Signals, s => s.Id == "no-website");

        // Deleted stays deleted, and the area is not fetched again.
        await app.Get<SeoDb>().Database.ExecuteSqlAsync($"delete from leads where id = {lead.Id}");
        await app.Get<LeadFinder>().Find(project, switchedOn: false);
        Assert.Single(await book.Where("l.project_id = {0}", project));
        Assert.Equal(1, runs);
        var log = await app.Get<SeoDb>().Database.SqlQuery<string>($"select text as \"Value\" from autopilot_log where project_id = {project} and kind = 'found'").ToListAsync();
        Assert.Equal("Found 2 dentists in Dhaka, 2 with an email address", Assert.Single(log));

        // Pause wins, and a scheduled run needs the switch.
        await state.SaveProfile(project, new() { Kinds = ["restaurant"], Areas = [Dhaka] });
        await app.Get<LeadFinder>().Find(project, switchedOn: true);
        await app.Get<SeoDb>().Database.ExecuteSqlAsync($"update autopilot set customers_on = true, paused_at = now() where project_id = {project}");
        await app.Get<LeadFinder>().Find(project, switchedOn: false);
        Assert.Single(await book.Where("l.project_id = {0}", project));
        Assert.Contains("paused", (string)(await app.Call("finder/run"))["message"]!);
        await app.Get<SeoDb>().Database.ExecuteSqlAsync($"update autopilot set paused_at = null where project_id = {project}");
        await app.Get<LeadFinder>().Hourly();
        Assert.Equal(2, (await book.Where("l.project_id = {0}", project)).Count);

        // Without the program the owner is told, and the rest keeps working.
        tool.Run = (_, _, _) => throw new AppError("AUTH_CONFIG_MISSING", PlacesTool.Missing);
        await state.SaveProfile(project, new() { Kinds = ["dentist"], Areas = [new("Chattogram", "BD", 91.7, 22.3, 91.9, 22.4)] });
        await app.Get<LeadFinder>().Find(project, switchedOn: false);
        Assert.Equal("failed", (string)(await app.Call("finder/status"))["state"]!);
        Assert.Equal(PlacesTool.Missing, await app.Get<SeoDb>().Database.SqlQuery<string>($"select text as \"Value\" from autopilot_log where project_id = {project} and kind = 'places-tool' and needs").SingleAsync());
    }

    class Answers(string json) : HttpMessageHandler, IHttpClientFactory
    {
        public HttpClient CreateClient(string name) => new(this, false);
        protected override Task<HttpResponseMessage> SendAsync(HttpRequestMessage request, CancellationToken stop) => Task.FromResult(new HttpResponseMessage { Content = new StringContent(json) });
    }

    [Fact]
    public async Task A_typed_place_becomes_a_box_and_a_country_is_too_large()
    {
        LeadFinder Finder(string json) => new(app.Get<SeoDb>(), app.Get<AutopilotState>(), app.Get<LeadBook>(), app.Get<ILeadReader>(), app.Get<PlacesImport>(), new NearbyBusinesses(new Answers(json), Config(), app.Get<Cache>()), app.Get<Cache>(), app.Get<IBackgroundJobClient>(), NullLogger<LeadFinder>.Instance);
        var box = JsonSerializer.SerializeToElement(await Finder("""[{"display_name":"Gulshan, Dhaka, Bangladesh","boundingbox":["23.77","23.80","90.40","90.42"],"address":{"country_code":"bd"}}]""").Areas(null!, new("gulshan " + Guid.NewGuid()), default), JsonSerializerOptions.Web);
        Assert.True(box.GetProperty("ok").GetBoolean());
        var area = box.GetProperty("areas")[0];
        Assert.Equal("Gulshan, Bangladesh", area.GetProperty("label").GetString());
        Assert.Equal("BD", area.GetProperty("country").GetString());
        Assert.Equal(90.395, area.GetProperty("west").GetDouble(), 3);
        var country = JsonSerializer.SerializeToElement(await Finder("""[{"display_name":"Bangladesh","boundingbox":["20.6","26.6","88.0","92.7"]}]""").Areas(null!, new("bangladesh " + Guid.NewGuid()), default), JsonSerializerOptions.Web);
        Assert.False(country.GetProperty("ok").GetBoolean());
        Assert.Contains("too large", country.GetProperty("message").GetString());
    }

    // ---- Reading websites: every name leads to one little server in this test; port 443 is closed. ----

    static volatile bool Down;
    static async Task<WebApplication> Sites()
    {
        var builder = WebApplication.CreateSlimBuilder();
        builder.WebHost.UseUrls("http://127.0.0.1:0");
        var server = builder.Build();
        server.Map("/{**path}", async (HttpContext http) =>
        {
            var (host, path) = (http.Request.Host.Host, http.Request.Path.Value);
            var (status, body) = (host, path) switch
            {
                ("closed.example", "/robots.txt") => (200, "User-agent: *\nDisallow: /"),
                (_, "/robots.txt") => (404, ""),
                _ when Down => (503, "later"),
                ("shy.example", _) => (403, "no"),
                ("parked.example", _) => (200, "<title>parked.example</title><body>This domain is for sale.</body>"),
                ("smile.example", "/") => (200, """
                    <html><head><title>Smile Dental</title><script type="application/ld+json">{"@type":"Dentist","telephone":"01811 222333","sameAs":["https://www.instagram.com/smile"]}</script></head><body>
                    Smile Dental in Dhaka. <a href="/contact-us">Contact</a> <a href="/about">About</a> <a href="mailto:info@smile.example">Mail</a> <a href="https://wa.me/8801911222333">Chat</a> <a href="https://facebook.com/smiledental">fb</a> Site by dev@webagency.example</body></html>
                    """),
                ("smile.example", "/about") => (200, "<body>Write to rahim@smile.example</body>"),
                _ => (404, "gone"),
            };
            http.Response.StatusCode = status;
            http.Response.ContentType = "text/html";
            await http.Response.WriteAsync(body);
        });
        await server.StartAsync();
        return server;
    }

    [Fact]
    public async Task A_website_gives_contacts_and_only_true_problems()
    {
        await using var server = await Sites();
        var port = new Uri(server.Urls.First()).Port;
        var web = new PublicWeb(Config(("Crawler:AllowPrivateHosts", "true")))
        {
            Resolve = (_, _) => Task.FromResult(new[] { IPAddress.Loopback }),
            Dial = async (to, stop) =>
            {
                if (to.Port == 443) throw new SocketException((int)SocketError.ConnectionRefused);
                var socket = new Socket(AddressFamily.InterNetwork, SocketType.Stream, ProtocolType.Tcp);
                await socket.ConnectAsync(IPAddress.Loopback, port, stop);
                return new NetworkStream(socket, true);
            },
        };
        var book = app.Get<LeadBook>();
        var reader = new LeadReader(book, app.Get<SeoDb>(), web, app.Get<AutopilotState>(), Config(("Finder:GapSeconds", "0")));
        var project = (string)(await app.Call("projects/createProject", new { name = "Reader", domain = "reader.test" }))["id"]!;
        async Task<Lead> Read(string name, string site) => (await reader.Refresh(project, (await book.Add(project, new(name, "places") { Website = site, Country = "BD" }))!.Value.Lead.Id))!;

        var lead = await Read("Smile Dental", "smile.example");
        Assert.Equal(("info@smile.example", "role"), (lead.Email, lead.EmailKind));
        Assert.Equal(["broken-link", "no-description", "no-https", "no-mobile"], lead.Signals.Select(s => s.Id).Order());
        Assert.Equal("Your contact page link /contact-us leads to an error page (404).", lead.Signals.Single(s => s.Id == "broken-link").Text);
        var values = lead.Contacts.Select(c => c.Value).ToList();
        Assert.Contains("rahim@smile.example", values);
        Assert.Contains("+8801811222333", values);
        Assert.Contains("+8801911222333", values);
        Assert.Contains("https://facebook.com/smiledental", values);
        Assert.Contains("https://www.instagram.com/smile", values);
        Assert.DoesNotContain("dev@webagency.example", values);
        Assert.Equal("http://smile.example/about", lead.Contacts.Single(c => c.Value == "rahim@smile.example").SourceUrl);
        // Reading again does not double anything.
        Assert.Equal(values.Count, (await reader.Refresh(project, lead.Id))!.Contacts.Length);

        // An outage takes nothing away, and nobody writes from what could not be checked.
        Down = true;
        try { Assert.Null(await reader.Refresh(project, lead.Id)); } finally { Down = false; }
        var kept = (await book.Find(project, lead.Id))!;
        Assert.Equal((4, values.Count, lead.Score), (kept.Signals.Length, kept.Contacts.Length, kept.Score));
        Assert.Equal(4, (await reader.Refresh(project, lead.Id))!.Signals.Length);

        foreach (var (name, site) in new[] { ("Shy Clinic", "shy.example"), ("Closed Clinic", "closed.example") })
        {
            var added = (await book.Add(project, new(name, "places") { Website = site, Country = "BD" }))!.Value.Lead;
            Assert.Null(await reader.Refresh(project, added.Id));
            Assert.Empty((await book.Find(project, added.Id))!.Signals);
        }
        var parked = await Read("Parked Clinic", "parked.example");
        Assert.Null(parked.Website);
        Assert.Null(parked.Domain);
        Assert.Empty(parked.Signals);
        // Nor is it claimed later that they have no website.
        Assert.Empty((await reader.Refresh(project, parked.Id))!.Signals);
    }
}
