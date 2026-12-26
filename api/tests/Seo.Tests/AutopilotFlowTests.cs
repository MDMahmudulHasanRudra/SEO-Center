using System.Net;
using System.Text.Json;
using Microsoft.EntityFrameworkCore;
using Microsoft.Extensions.DependencyInjection;
using Microsoft.Extensions.Logging.Abstractions;
using Seo.Api.Alerts;
using Seo.Api.Autopilot;
using Seo.Api.Autopilot.Finder;

namespace Seo.Tests;

/// <summary>The whole way of one customer through the real parts: only the map data, the mail server, the model and Chithii are played.</summary>
public partial class OutreachTests
{
    [Fact]
    public async Task A_business_is_found_written_to_answers_goes_to_Chithii_and_is_won_and_pause_holds_everything()
    {
        await using var chithii = await FakeChithii.Start();
        var hook = await chithii.Connect(app);
        var tool = app.Get<PlacesTool>();
        tool.Releases = _ => Task.FromResult("<x><CommonPrefixes><Prefix>release/2026-12-16.0/</Prefix></CommonPrefixes></x>");
        tool.Run = (_, line, _) => line(JsonSerializer.Serialize(new
        {
            id = "p1", name = "Smile Dental", category = "dental_clinic", words = new[] { "health_care", "dental_clinic" }, website = (string?)null, email = "info@smile.example",
            phone = "01711000001", socials = Array.Empty<string>(), country = "BD", city = "Dhaka", street = "Road 1", confidence = 0.9, lon = 90.4, lat = 23.8,
        }));
        await Setup(app.ProjectId, profile: Owner with { Kinds = ["dentist"], Areas = [new("Dhaka, Bangladesh", "BD", 90.3, 23.7, 90.5, 23.9)] });

        // Found, with the finder's own idea of what is worth writing about.
        await app.Get<LeadFinder>().Find(app.ProjectId, switchedOn: true);
        var lead = Assert.Single(await book.Where("l.project_id = {0}", app.ProjectId));
        Assert.Equal(("info@smile.example", "role", "BD", Stage.New), (lead.Email, lead.EmailKind, lead.Country, lead.Stage));

        var real = scope.ServiceProvider;
        var clock = new OutreachClock { Now = () => now };
        var trouble = new Trouble(db, state);
        var sender = new Outreach(db, state, book, box, real.GetRequiredService<ILeadReader>(), writer, trouble, real.GetRequiredService<Seo.Api.Core.AppAddress>(), real.GetRequiredService<Seo.Api.Core.Secrets>(), clock, NullLogger<Outreach>.Instance);
        var reading = new Replies(db, state, book, box, real.GetRequiredService<IHandover>(), sender, trouble, ai, real.GetRequiredService<AlertSender>(), clock, NullLogger<Replies>.Instance);

        // Paused before the first word: nothing leaves, however often its turn comes.
        await state.Pause(app.ProjectId, "Owner pressed pause.", "owner");
        for (var i = 0; i < 3; i++) { await sender.Turn(project); now = now.AddMinutes(11); }
        Assert.Empty(box.Sent);
        await db.Database.ExecuteSqlAsync($"update autopilot set paused_at = null where project_id = {app.ProjectId}");

        await sender.Turn(project);
        var first = Assert.Single(box.Sent);
        Assert.Equal("info@smile.example", first.To);
        Assert.Contains("https://seo.example.com/u/", first.Text);
        Assert.Equal(Stage.Contacted, await StageOf(lead));

        // They are interested while everything is paused: read and kept, but nothing is answered or handed over.
        var sent = Assert.Single(await Out(lead.Id), m => m.Status == "sent");
        await state.Pause(app.ProjectId, "Owner pressed pause.", "owner");
        ai.Label = "interested";
        box.Incoming.Add(Reply(sent, "info@smile.example", "Yes please, tell me more."));
        await reading.Read(project);
        await reading.Process(project);
        Assert.Equal(Stage.Replied, await StageOf(lead));
        Assert.Empty(chithii.Leads);
        Assert.Single(box.Sent);
        Assert.Equal(1, await Needs("reply"));

        // Started again, they write once more: now they go to Chithii with what they said, and get the link.
        await db.Database.ExecuteSqlAsync($"update autopilot set paused_at = null where project_id = {app.ProjectId}");
        now = now.AddHours(1);
        box.Incoming.Add(Reply(sent, "info@smile.example", "Are you there? We want the free website check."));
        await reading.Read(project);
        await reading.Process(project);
        Assert.Equal(Stage.Interested, await StageOf(lead));
        var handed = Assert.Single(chithii.Leads);
        Assert.Equal("Smile Dental", (string)handed["name"]!);
        Assert.Contains("We want the free website check.", (string)handed["notes"]!);
        now = now.AddMinutes(3);
        await reading.SendAnswers(project);
        Assert.Equal(2, box.Sent.Count);
        Assert.Contains("https://wa.me/8801700000000", box.Sent[1].Text);

        // No follow-up to somebody who is talking to us.
        now = now.AddDays(7);
        for (var i = 0; i < 3; i++) { await sender.Turn(project); now = now.AddMinutes(11); }
        Assert.Equal(2, box.Sent.Count);

        // Sold in Chithii, seen here.
        Assert.Equal(HttpStatusCode.OK, await FakeChithii.Hook(app, hook, new { id = "e1", @event = "lead.stage_changed", data = new { leadId = "ch-1", from = "NEW", to = "WON" } }));
        Assert.Equal(Stage.Won, await StageOf(lead));
        var log = await db.Database.SqlQuery<string>($"select text as \"Value\" from autopilot_log where project_id = {app.ProjectId}").ToListAsync();
        Assert.Contains(log, t => t.StartsWith("Found 1 dentist"));
        Assert.Contains("Wrote to 1 business today.", log);
        Assert.Contains("Moved Smile Dental to Chithii.", log);
        Assert.Contains("Smile Dental is marked won in Chithii.", log);
    }
}
