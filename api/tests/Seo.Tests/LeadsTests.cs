using System.Net;
using System.Text.Json.Nodes;
using Microsoft.EntityFrameworkCore;
using Seo.Api.Autopilot;
using Seo.Api.Data;

namespace Seo.Tests;

public class LeadsTests(App app) : IClassFixture<App>
{
    Task<JsonNode> List(object? filter = null) => app.Call("leads/list", filter);
    static string[] Names(JsonNode list) => [.. list["rows"]!.AsArray().Select(r => (string)r!["name"]!)];

    async Task<string> New(string name, string? email = null, string? phone = null, string? website = null, string? city = null, string? country = "BD")
    {
        var added = await app.Call("leads/add", new { lead = new { name, email, phone, website, city, country } });
        return (string)added["id"]!;
    }

    [Fact]
    public async Task List_filters_searches_sorts_and_pages_on_the_server()
    {
        var a = await New("Filter Alpha 100%", email: "info@filter-alpha.test", city: "Dhaka");
        await New("Filter Beta", phone: "01711000001", city: "Khulna");
        for (var i = 0; i < 52; i++) await New($"Paged {i:00}", city: "Paged");

        Assert.Equal(["Filter Alpha 100%"], Names(await List(new { search = "100%" })));
        Assert.Empty(Names(await List(new { search = "Filter%Beta" })));
        Assert.Equal(["Filter Beta"], Names(await List(new { search = "Filter", phone = true })));
        Assert.Equal(["Filter Alpha 100%"], Names(await List(new { search = "Filter", email = true })));
        Assert.Equal(["Filter Beta"], Names(await List(new { city = "Khulna" })));
        Assert.Empty(Names(await List(new { search = "Filter", minScore = 1 })));

        var second = await List(new { city = "Paged", sort = "name", ascending = true, page = 2 });
        Assert.Equal(52, (int)second["total"]!);
        Assert.Equal(["Paged 50", "Paged 51"], Names(second));
        // A sort the server does not know is not put into the query.
        Assert.Equal(52, (int)(await List(new { city = "Paged", sort = "name; drop table leads" }))["total"]!);

        await app.Call("leads/move", new { id = a, stage = "won" });
        var list = await List(new { stage = "won" });
        Assert.Equal(["Filter Alpha 100%"], Names(list));
        Assert.Equal(1, (int)list["numbers"]!["won"]!);
        Assert.Equal(1, (int)list["numbers"]!["writtenTo"]!);
        var board = await app.Call("leads/board", new { search = "Filter" });
        Assert.Equal(1, (int)board["columns"]!.AsArray().Single(c => (string)c!["stage"]! == "won")!["total"]!);
    }

    [Fact]
    public async Task Details_moves_notes_and_value_and_nobody_reaches_another_projects_lead()
    {
        var id = await New("Detail Dental", phone: "01711000002", website: "detail-dental.test");
        await app.Get<SeoDb>().Database.ExecuteSqlAsync($"insert into lead_messages (id, project_id, lead_id, direction, step, status, body) values ('m-detail', {app.ProjectId}, {id}, 'out', 2, 'queued', 'follow up')");
        await app.Call("leads/move", new { id, stage = "replied" });
        await app.Call("leads/note", new { id, text = "Called, busy" });
        await app.Call("leads/value", new { id, value = 5000, currency = "bdt" });

        var got = await app.Call("leads/get", new { id });
        Assert.Equal("replied", (string)got["lead"]!["stage"]!);
        Assert.Equal("BDT", (string)got["lead"]!["currency"]!);
        Assert.Equal("Called, busy", (string)got["events"]![0]!["text"]!);
        Assert.Equal("tel:+8801711000002", (string)got["call"]!);
        Assert.StartsWith("https://wa.me/8801711000002?text=Hello", (string)got["whatsapp"]!);
        Assert.Equal("cancelled", await app.Get<SeoDb>().Database.SqlQuery<string>($"select status as \"Value\" from lead_messages where id = 'm-detail'").SingleAsync());

        var other = (string)(await app.Call("projects/createProject", new { name = "Other", domain = "other.test" }))["id"]!;
        foreach (var (function, input) in new (string, object)[] { ("leads/get", new { projectId = other, id }), ("leads/move", new { projectId = other, id, stage = "won" }), ("leads/note", new { projectId = other, id, text = "x" }),
            ("leads/value", new { projectId = other, id, value = 1 }), ("leads/block", new { projectId = other, id }), ("leads/delete", new { projectId = other, id }) })
            Assert.Equal(HttpStatusCode.NotFound, (await app.Try(function, input)).Status);
    }

    [Fact]
    public async Task Dont_contact_blocks_every_address_and_delete_keeps_the_block()
    {
        var id = await New("Stop Shop", email: "owner@stop-shop.test", phone: "01711000003", website: "stop-shop.test");
        await app.Call("leads/block", new { id });
        var got = await app.Call("leads/get", new { id });
        Assert.True((bool)got["blocked"]!);
        Assert.Null(got["whatsapp"]);
        Assert.Null(got["call"]);
        Assert.Equal("lost", (string)got["lead"]!["stage"]!);

        await app.Call("leads/delete", new { id, neverAgain = false });
        Assert.Equal(HttpStatusCode.NotFound, (await app.Try("leads/get", new { id })).Status);
        foreach (var again in new object[] { new { name = "A", email = "owner@stop-shop.test" }, new { name = "B", website = "https://www.stop-shop.test/" }, new { name = "C", phone = "+880 1711-000003" } })
            Assert.False((bool)(await app.Call("leads/add", new { lead = again }))["ok"]!);

        // Deleting with "never again" blocks a lead that was not blocked before.
        var second = await New("Gone Co", email: "hi@gone-co.test");
        await app.Call("leads/delete", new { id = second });
        Assert.False((bool)(await app.Call("leads/add", new { lead = new { name = "Gone", email = "hi@gone-co.test" } }))["ok"]!);
    }

    [Fact]
    public async Task Only_admins_delete()
    {
        var id = await New("Keep Me");
        var db = app.Get<SeoDb>();
        await db.Database.ExecuteSqlRawAsync("insert into member_projects (member_id, project_id) select m.id, p.id from member m, projects p on conflict do nothing; update member set role = 'member'");
        try
        {
            Assert.Equal(HttpStatusCode.Forbidden, (await app.Try("leads/delete", new { id })).Status);
            Assert.False((bool)(await app.Call("leads/get", new { id }))["canRemove"]!);
        }
        finally { await db.Database.ExecuteSqlRawAsync("update member set role = 'owner'"); }
    }

    [Fact]
    public async Task Import_previews_then_adds_and_reports_duplicates_and_blocked()
    {
        await New("Already There", email: "info@already.test");
        var blocked = await New("No Thanks", email: "no@thanks.test");
        await app.Call("leads/block", new { id = blocked });
        object[] rows =
        [
            new { name = "Fresh One", phone = "01711000004", city = "Imported" },
            new { name = "Fresh One again", phone = "+8801711000004", city = "Imported" },
            new { name = "Already", email = "INFO@already.test" },
            new { name = "Blocked", email = "no@thanks.test" },
            new { name = "", city = "nothing to go by" },
        ];
        var preview = await app.Call("leads/import", new { rows, country = "Bangladesh", preview = true });
        Assert.Equal((1, 2, 1, 1), ((int)preview["added"]!, (int)preview["duplicates"]!, (int)preview["blocked"]!, (int)preview["empty"]!));
        Assert.Equal(0, (int)(await List(new { city = "Imported" }))["total"]!);

        var done = await app.Call("leads/import", new { rows, country = "BD" });
        Assert.Equal((1, 2, 1, 1), ((int)done["added"]!, (int)done["duplicates"]!, (int)done["blocked"]!, (int)done["empty"]!));
        Assert.Equal("Blocked", (string)done["blockedNames"]![0]!);
        Assert.Equal(["Fresh One"], Names(await List(new { city = "Imported" })));

        Assert.Equal(HttpStatusCode.BadRequest, (await app.Try("leads/import", new { rows = Enumerable.Range(0, 5001).Select(i => new { name = "x" + i }) })).Status);
    }

    [Fact]
    public async Task Export_cannot_run_a_formula()
    {
        await New("=HYPERLINK(\"http://evil.test\")", city: "Formula");
        await New("\t@SUM(1)", city: "Formula");
        var csv = (string)(await app.Call("leads/export", new { city = "Formula" }))["csv"]!;
        Assert.Contains("\"'=HYPERLINK(\"\"http://evil.test\"\")\"", csv);
        Assert.DoesNotContain("\"@SUM", csv);
        Assert.Equal("\"'+1\"", Leads.Cell("+1"));
        Assert.StartsWith("\"' -2", Leads.Cell(" -2"));
    }
}
