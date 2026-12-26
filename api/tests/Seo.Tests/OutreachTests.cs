using System.Net;
using System.Text.Json.Nodes;
using Microsoft.EntityFrameworkCore;
using Microsoft.Extensions.Configuration;
using Microsoft.Extensions.DependencyInjection;
using Microsoft.Extensions.Logging.Abstractions;
using Seo.Api.Alerts;
using Seo.Api.Autopilot;
using Seo.Api.Core;
using Seo.Api.Data;
using Seo.Api.Data.Entities;
using Seo.Api.Providers;

namespace Seo.Tests;

public partial class OutreachTests : IAsyncLifetime
{
    readonly App app = new();
    IServiceScope scope = null!;
    SeoDb db = null!;
    LeadBook book = null!;
    AutopilotState state = null!;
    Outreach outreach = null!;
    Replies replies = null!;
    MessageWriter writer = null!;
    Project project = null!;
    readonly FakeBox box = new();
    readonly FakeHandover handover = new();
    FakeAi ai = null!;
    FakeReader reader = null!;
    // A Monday, 11:00 in Dhaka.
    DateTime now = new(2026, 12, 28, 5, 0, 0, DateTimeKind.Utc);

    public async Task InitializeAsync()
    {
        await ((IAsyncLifetime)app).InitializeAsync();
        app.Services.GetRequiredService<IConfiguration>()["PublicUrl"] = "https://seo.example.com";
        scope = app.Services.CreateScope();
        var s = scope.ServiceProvider;
        (db, book, state) = (s.GetRequiredService<SeoDb>(), s.GetRequiredService<LeadBook>(), s.GetRequiredService<AutopilotState>());
        var router = s.GetRequiredService<OpenRouter>();
        ai = new(router);
        reader = new(book);
        var clock = new OutreachClock { Now = () => now };
        var trouble = new Trouble(db, state);
        writer = new(ai, NullLogger<MessageWriter>.Instance);
        outreach = new(db, state, book, box, reader, writer, trouble, s.GetRequiredService<AppAddress>(), s.GetRequiredService<Secrets>(), clock, NullLogger<Outreach>.Instance);
        replies = new(db, state, book, box, handover, outreach, trouble, ai, s.GetRequiredService<AlertSender>(), clock, NullLogger<Replies>.Instance);
        project = await db.Projects.AsNoTracking().FirstAsync(p => p.Id == app.ProjectId);
        await Setup(app.ProjectId);
    }

    public async Task DisposeAsync()
    {
        scope.Dispose();
        await ((IAsyncLifetime)app).DisposeAsync();
    }

    static readonly Profile Owner = new()
    {
        Business = "Softify", Sells = "Websites for clinics", Offer = "a free website check", Sender = new("Rudra", "Softify", "12 Lake Road, Dhaka 1212"),
        Facts = ["We work in Dhaka.", "A website starts at 15000 taka."], Goal = new("whatsapp", "+8801700000000"),
    };

    async Task Setup(string projectId, bool ask = false, Profile? profile = null)
    {
        await state.SaveProfile(projectId, profile ?? Owner);
        await db.Database.ExecuteSqlAsync($"update autopilot set customers_on = true, ask_customers = {ask}, approved_at = now(), paused_at = null where project_id = {projectId}");
    }

    async Task<Lead> Lead(string name, string? country = "BD", string? email = null, bool signal = true, string? projectId = null, Consent? consent = null)
    {
        var host = name.ToLowerInvariant().Replace(" ", "") + ".example";
        email ??= "info@" + host;
        var (lead, _) = (await book.Add(projectId ?? app.ProjectId, new NewLead(name, "places")
        {
            Website = "https://" + host, Email = email, Country = country, SourceUrl = $"https://{host}/contact", Consent = consent,
        }))!.Value;
        if (signal)
            await db.Database.ExecuteSqlAsync($"update leads set signals = {Json.Write(new[] { new Signal("broken-link", "Your contact page link /contact leads to an error page (404).", $"https://{host}/", now) })}::jsonb where id = {lead.Id}");
        return (await book.Find(lead.ProjectId, lead.Id))!;
    }

    async Task Turns(int count, int minutes = 11)
    {
        for (var i = 0; i < count; i++) { await outreach.Turn(project); now = now.AddMinutes(minutes); }
    }
    Task<List<Msg>> Out(string leadId) => outreach.Messages("m.lead_id = {0} and m.direction = 'out' order by m.step, m.created_at", leadId);
    async Task<string> StageOf(Lead lead) => (await book.Find(lead.ProjectId, lead.Id))!.Stage;
    Task<bool> Blocked(string email) => book.Blocked(project.OrganizationId, email, null, null);
    async Task<bool> Paused() => (await state.Read(app.ProjectId)).PausedAt is not null;
    Task<int> Needs(string kind) => db.Database.SqlQuery<int>($"select count(*)::int as \"Value\" from autopilot_log where needs and answered_at is null and kind = {kind}").SingleAsync();

    async Task<(Lead Lead, Msg Sent)> Written(string name = "Rahman Dental")
    {
        var lead = await Lead(name);
        await Turns(1);
        return (lead, Assert.Single(await Out(lead.Id), m => m.Status == "sent"));
    }

    IncomingMail Reply(Msg to, string from, string text, string kind = "reply", string subject = "Re: A note") =>
        new(Guid.NewGuid() + "@them", to.MessageId, [], from, null, subject, text, now, kind);

    async Task Receive(params IncomingMail[] mail)
    {
        box.Incoming.AddRange(mail);
        await replies.Read(project);
        await replies.Process(project);
    }

    async Task SendDueAnswers()
    {
        now = now.AddMinutes(3);
        await replies.SendAnswers(project);
    }

    [Fact]
    public async Task A_first_message_goes_once_with_who_why_and_a_way_out()
    {
        var (lead, sent) = await Written();
        var mail = Assert.Single(box.Sent);
        Assert.Equal(lead.Email, mail.To);
        Assert.Contains("Your contact page link /contact leads to an error page (404).", mail.Text);
        foreach (var part in new[] { "Rudra, Softify", "12 Lake Road, Dhaka 1212", "I found your address at https://rahmandental.example/contact", "STOP" }) Assert.Contains(part, mail.Text);
        Assert.StartsWith("https://seo.example.com/u/", mail.Unsubscribe);
        Assert.Contains(mail.Unsubscribe!, mail.Text);
        Assert.False(mail.Automatic);
        Assert.True(MessageWriter.Words(mail.Text[..mail.Text.IndexOf("\n\n-- ")]) <= 90);
        Assert.Equal("contacted", await StageOf(lead));
        await Turns(5);
        Assert.Single(box.Sent);
        Assert.Equal(1, await db.Database.SqlQuery<int>($"select count(*)::int as \"Value\" from autopilot_log where kind = 'outreach-sent'").SingleAsync());
    }

    [Fact]
    public async Task Nothing_leaves_unless_every_rule_allows_it()
    {
        var lead = await Lead("Rahman Dental");
        async Task Refused(Func<Task> change, Func<Task> back)
        {
            await change();
            await Turns(2);
            Assert.Empty(box.Sent);
            await back();
        }
        Task Sql(FormattableString sql) => db.Database.ExecuteSqlInterpolatedAsync(sql);
        await Refused(() => Sql($"update autopilot set approved_at = null"), () => Sql($"update autopilot set approved_at = now()"));
        await Refused(() => Sql($"update autopilot set paused_at = now()"), () => Sql($"update autopilot set paused_at = null"));
        await Refused(() => Sql($"update autopilot set customers_on = false"), () => Sql($"update autopilot set customers_on = true"));
        await Refused(() => state.SaveProfile(app.ProjectId, Owner with { Sender = new("Rudra", "Softify", " ") }), () => state.SaveProfile(app.ProjectId, Owner));
        await Refused(() => { box.MayWriteFirst = false; return Task.CompletedTask; }, () => { box.MayWriteFirst = true; return Task.CompletedTask; });
        await Refused(() => { box.DnsOk = false; return Task.CompletedTask; }, () => { box.DnsOk = true; return Task.CompletedTask; });
        await Refused(() => { box.Takes = false; return Task.CompletedTask; }, () => { box.Takes = true; return Sql($"delete from lead_messages"); });
        var config = app.Services.GetRequiredService<IConfiguration>();
        await Refused(() => { config["PublicUrl"] = "http://localhost"; return Task.CompletedTask; }, () => { config["PublicUrl"] = "https://seo.example.com"; return Task.CompletedTask; });
        // Friday is a day off in Bangladesh, and 20:00 is after office hours.
        var monday = now;
        await Refused(() => { now = monday.AddDays(4); return Task.CompletedTask; }, () => { now = monday; return Task.CompletedTask; });
        await Refused(() => { now = monday.AddHours(9); return Task.CompletedTask; }, () => { now = monday; return Task.CompletedTask; });
        await Turns(1);
        Assert.Single(box.Sent);

        // A country that needs their yes, an unknown one, and a person's own address.
        box.Sent.Clear();
        await Lead("Berlin Praxis", "DE");
        await Lead("Nowhere Shop", null);
        await Lead("Karim Clinic", "BD", "karim@karimclinic.example");
        var blocked = await Lead("Blocked Clinic");
        await book.Block(app.ProjectId, blocked, "asked", whole: true);
        await Turns(8);
        Assert.Empty(box.Sent);
        Assert.Equal("contacted", await StageOf(lead));
    }

    [Fact]
    public async Task Approval_is_asked_and_pause_wins_over_an_approved_message()
    {
        await Setup(app.ProjectId, ask: true);
        var lead = await Lead("Rahman Dental");
        await Turns(3);
        Assert.Empty(box.Sent);
        var draft = Assert.Single(await Out(lead.Id));
        Assert.Equal("waiting", draft.Status);
        Assert.Equal(1, await Needs("drafts"));
        await app.Call("messages/approve", new { messageId = draft.Id });
        await db.Database.ExecuteSqlAsync($"update autopilot set paused_at = now()");
        await Turns(2);
        Assert.Empty(box.Sent);
        Assert.NotNull(await outreach.Deliver(project, draft.Id));
        Assert.Empty(box.Sent);
        await db.Database.ExecuteSqlAsync($"update autopilot set paused_at = null");
        await Turns(2);
        Assert.Single(box.Sent);
        Assert.Equal(0, await Needs("drafts"));
    }

    [Fact]
    public async Task Pause_pressed_while_their_website_is_being_read_stops_the_message()
    {
        reader.During = () => db.Database.ExecuteSqlAsync($"update autopilot set paused_at = now()");
        await Lead("Rahman Dental");
        await Turns(1);
        Assert.Empty(box.Sent);
    }

    [Fact]
    public async Task A_website_that_gives_no_answer_delays_the_message_and_cancels_nothing()
    {
        await Setup(app.ProjectId, ask: true);
        var lead = await Lead("Rahman Dental");
        await Turns(1);
        var draft = Assert.Single(await Out(lead.Id));
        await app.Call("messages/approve", new { messageId = draft.Id });
        reader.Silent = true;
        await Turns(2);
        Assert.Empty(box.Sent);
        var waits = Assert.Single(await Out(lead.Id));
        Assert.Equal(("queued", draft.Body), (waits.Status, waits.Body));
        Assert.True(waits.SendAfter > now.AddHours(20));
        reader.Silent = false;
        now = now.AddDays(1);
        await Turns(1);
        Assert.Single(box.Sent);

        // A business whose website was silent is left alone for a day.
        var other = await Lead("Quiet Dental");
        await db.Database.ExecuteSqlAsync($"update leads set unreadable_at = now() where id = {other.Id}");
        Assert.DoesNotContain(await outreach.Candidates(project, 9), l => l.Id == other.Id);
        await db.Database.ExecuteSqlAsync($"update leads set unreadable_at = now() - interval '2 days' where id = {other.Id}");
        Assert.Contains(await outreach.Candidates(project, 9), l => l.Id == other.Id);
    }

    [Fact]
    public async Task Changed_facts_are_rewritten_and_asked_again()
    {
        await Setup(app.ProjectId, ask: true);
        var lead = await Lead("Rahman Dental");
        await Turns(1);
        var draft = Assert.Single(await Out(lead.Id));
        await app.Call("messages/approve", new { messageId = draft.Id });
        await db.Database.ExecuteSqlAsync($"update leads set signals = {Json.Write(new[] { new Signal("no-title", "Your home page has no title.", "https://rahmandental.example/", now) })}::jsonb where id = {lead.Id}");
        await Turns(2);
        Assert.Empty(box.Sent);
        var again = Assert.Single(await Out(lead.Id));
        Assert.Equal("waiting", again.Status);
        Assert.Contains("no title", again.Body);
    }

    [Fact]
    public async Task Never_twice_after_a_broken_line_a_crash_a_deleted_lead_or_a_second_website()
    {
        box.Result = _ => throw new IOException("line broke");
        var lead = await Lead("Rahman Dental");
        await Turns(4);
        Assert.Single(box.Sent);
        Assert.Equal("unknown", Assert.Single(await Out(lead.Id)).Status);
        Assert.Equal("contacted", await StageOf(lead));
        box.Result = _ => new("sent");

        // A crash left a row claimed.
        var other = await Lead("Karim Dental");
        var id = await outreach.Add(app.ProjectId, other.Id, 1, "sending", new("s", "b", [], false));
        await db.Database.ExecuteSqlAsync($"update lead_messages set claimed_at = {now.AddHours(-1)} where id = {id}");
        await Turns(3);
        Assert.Single(box.Sent);
        Assert.Equal("unknown", Assert.Single(await Out(other.Id)).Status);

        await db.Database.ExecuteSqlAsync($"delete from leads where id = {lead.Id}");
        await Lead("Rahman Dental");
        await Turns(3);
        Assert.Single(box.Sent);

        var second = (string)(await app.Call("projects/createProject", new { name = "Two", domain = "two.test", projectId = app.ProjectId }))["id"]!;
        await Setup(second);
        var copy = await Lead("Rahman Dental", projectId: second);
        var secondProject = await db.Projects.AsNoTracking().FirstAsync(p => p.Id == second);
        await outreach.Turn(secondProject);
        // Even a message somebody put there by hand does not leave.
        var forced = await outreach.Add(second, copy.Id, 1, "queued", new("s", "b", [], false));
        if (forced is not null) await outreach.Deliver(secondProject, forced);
        Assert.Single(box.Sent);
    }

    [Fact]
    public async Task Two_at_once_send_one()
    {
        var lead = await Lead("Rahman Dental");
        var id = (await outreach.Add(app.ProjectId, lead.Id, 1, "queued", new("s", "b", [], false)))!;
        Assert.Null(await outreach.Deliver(project, id));
        now = now.AddMinutes(30);
        Assert.NotNull(await outreach.Deliver(project, id));
        Assert.Single(box.Sent);
    }

    [Fact]
    public async Task A_new_sender_starts_slowly_and_the_owners_limit_counts()
    {
        for (var i = 0; i < 9; i++) await Lead($"Clinic {i}");
        await outreach.Turn(project);
        await outreach.Turn(project);
        Assert.Single(box.Sent); // the gap
        now = now.AddMinutes(11);
        await Turns(10);
        Assert.Equal(5, box.Sent.Count);
        // The next working day is sending day 2: five again, but the owner allows two.
        await state.SaveProfile(app.ProjectId, Owner with { MostNewPerDay = 2 });
        now = new(2026, 12, 29, 4, 0, 0, DateTimeKind.Utc);
        await Turns(10);
        Assert.Equal(7, box.Sent.Count);
    }

    [Fact]
    public async Task One_company_gets_at_most_three_a_day()
    {
        for (var i = 0; i < 5; i++)
        {
            var lead = await Lead($"Branch {i}", email: $"info@branch{i}.bigco.example");
            await db.Database.ExecuteSqlAsync($"update leads set domain = null where id = {lead.Id}");
        }
        await Turns(8);
        Assert.Equal(3, box.Sent.Count);
    }

    [Fact]
    public async Task Two_follow_ups_after_4_and_10_days_and_no_more()
    {
        var (lead, first) = await Written();
        now = now.AddDays(3);
        await Turns(2);
        Assert.Single(box.Sent);
        now = new(2027, 1, 3, 5, 0, 0, DateTimeKind.Utc); // Sunday, day 6
        await Turns(3);
        Assert.Equal(2, box.Sent.Count);
        Assert.Equal(first.MessageId, box.Sent[1].InReplyTo);
        Assert.StartsWith("Re: ", box.Sent[1].Subject);
        Assert.NotNull(box.Sent[1].Unsubscribe);
        now = new(2027, 1, 7, 5, 0, 0, DateTimeKind.Utc);
        await Turns(3);
        Assert.Equal(3, box.Sent.Count);
        now = now.AddDays(10);
        await Turns(3);
        Assert.Equal(3, box.Sent.Count);
        Assert.Equal("contacted", await StageOf(lead));
    }

    [Theory]
    [InlineData("Please stop.")]
    [InlineData("STOP")]
    [InlineData("আমাদের আর মেইল পাঠাবেন না")]
    [InlineData("বন্ধ করুন")]
    [InlineData("Not interested, thanks")]
    public async Task Stop_blocks_at_once_even_while_paused_and_nothing_follows(string words)
    {
        var (lead, sent) = await Written();
        var queued = await outreach.Add(app.ProjectId, lead.Id, 2, "queued", new("Re", "again", [], false));
        await db.Database.ExecuteSqlAsync($"update autopilot set paused_at = now()");
        box.Incoming.Add(Reply(sent, lead.Email!, words + "\n\n> old text"));
        await replies.Read(project);
        Assert.True(await Blocked(lead.Email!));
        Assert.Equal("lost", await StageOf(lead));
        Assert.Equal("cancelled", (await Out(lead.Id)).Single(m => m.Id == queued).Status);
        await db.Database.ExecuteSqlAsync($"update autopilot set paused_at = null");
        now = new(2027, 1, 3, 5, 0, 0, DateTimeKind.Utc);
        await Turns(3);
        Assert.Single(box.Sent);
    }

    [Fact]
    public async Task Our_own_quoted_footer_is_not_a_stop_and_any_answer_ends_follow_ups()
    {
        var (lead, sent) = await Written();
        await Receive(Reply(sent, lead.Email!, "Yes, tell me more.\n\nOn Mon, 28 Dec 2026 Rudra wrote:\n> Not interested? https://x/u/abc — or just answer STOP."));
        Assert.False(await Blocked(lead.Email!));
        Assert.Equal("replied", await StageOf(lead));
        now = new(2027, 1, 3, 5, 0, 0, DateTimeKind.Utc);
        await Turns(3);
        Assert.Single(box.Sent);
        // The sample model's answer means nothing: a person is asked.
        Assert.Equal(1, await Needs("reply"));
    }

    [Fact]
    public async Task A_returned_mail_blocks_and_three_of_them_stop_the_sending()
    {
        var sent = new List<(Lead, Msg)>();
        for (var i = 0; i < 3; i++) sent.Add(await Written($"Clinic {i}"));
        foreach (var (lead, message) in sent.Take(2))
            await Receive(new IncomingMail(Guid.NewGuid() + "@mx", null, [], "mailer-daemon@mx.example", null, "Undelivered", "5.1.1 unknown user", now, "bounce", lead.Email, message.MessageId, true));
        Assert.True(await Blocked(sent[0].Item1.Email!));
        Assert.False(await Paused());
        await Receive(new IncomingMail("third@mx", null, [], "mailer-daemon@mx.example", null, "Undelivered", "5.1.1 unknown user", now, "bounce", sent[2].Item1.Email, sent[2].Item2.MessageId, true));
        Assert.True(await Paused());
    }

    [Fact]
    public async Task A_legal_threat_or_a_refused_sender_stops_the_autopilot()
    {
        var (lead, sent) = await Written();
        await Receive(Reply(sent, lead.Email!, "This is spam. Our lawyer will hear about it."));
        Assert.True(await Blocked(lead.Email!));
        Assert.True(await Paused());
        Assert.Equal(1, await Needs("complaint"));

        await db.Database.ExecuteSqlAsync($"update autopilot set paused_at = null");
        box.Result = _ => new("failed", "550 5.7.1 rejected", true, Blocked: true);
        var next = await Lead("Karim Dental");
        await Turns(2);
        Assert.True(await Paused());
        Assert.False(await Blocked(next.Email!));
        Assert.Equal("queued", Assert.Single(await Out(next.Id)).Status);
    }

    [Fact]
    public async Task The_unsubscribe_link_shows_a_button_and_only_a_post_blocks_without_sign_in()
    {
        var (lead, _) = await Written();
        var path = new Uri(box.Sent[0].Unsubscribe!).PathAndQuery;
        var stranger = app.CreateClient(new() { AllowAutoRedirect = false });
        var page = await stranger.GetAsync(path);
        Assert.Equal(HttpStatusCode.OK, page.StatusCode);
        Assert.Contains("<form method=\"post\">", await page.Content.ReadAsStringAsync());
        Assert.False(await Blocked(lead.Email!));
        Assert.Equal(HttpStatusCode.NotFound, (await stranger.PostAsync(path[..^4] + "AAAA", null)).StatusCode);
        Assert.False(await Blocked(lead.Email!));
        var queued = await outreach.Add(app.ProjectId, lead.Id, 2, "queued", new("Re", "again", [], false));
        var done = await stranger.PostAsync(path, new FormUrlEncodedContent([new("List-Unsubscribe", "One-Click")]));
        Assert.Equal(HttpStatusCode.OK, done.StatusCode);
        Assert.True(await Blocked(lead.Email!));
        Assert.Equal("cancelled", (await Out(lead.Id)).Single(m => m.Id == queued).Status);
        Assert.Equal("lost", await StageOf(lead));
        // The link still works when the lead is gone.
        await db.Database.ExecuteSqlAsync($"delete from leads; delete from lead_suppressions");
        Assert.Equal(HttpStatusCode.OK, (await stranger.PostAsync(path, null)).StatusCode);
        Assert.True(await Blocked(lead.Email!));
    }

    [Fact]
    public async Task Interested_is_handed_over_and_gets_the_link()
    {
        var (lead, sent) = await Written();
        ai.Label = "interested";
        await Receive(Reply(sent, lead.Email!, "Sounds good, let us talk."));
        Assert.Equal("interested", await StageOf(lead));
        Assert.Equal(lead.Id, Assert.Single(handover.Given));
        Assert.Equal(1, await Needs("interested"));
        await SendDueAnswers();
        Assert.Equal(2, box.Sent.Count);
        Assert.Contains("https://wa.me/8801700000000", box.Sent[1].Text);
        Assert.True(box.Sent[1].Automatic);
    }

    [Fact]
    public async Task Paused_nothing_is_handed_over_and_no_model_is_asked()
    {
        var (lead, sent) = await Written();
        await db.Database.ExecuteSqlAsync($"update autopilot set paused_at = now()");
        ai.Label = "interested";
        var asked = ai.Calls;
        await Receive(Reply(sent, lead.Email!, "Sounds good."));
        await SendDueAnswers();
        Assert.Empty(handover.Given);
        Assert.Equal(asked, ai.Calls);
        Assert.Single(box.Sent);
        Assert.Equal(1, await Needs("reply"));
    }

    [Fact]
    public async Task Switching_to_ask_holds_what_was_queued_by_itself()
    {
        var lead = await Lead("Rahman Dental");
        await outreach.Add(app.ProjectId, lead.Id, 1, "queued", new("s", "b", [], false));
        await db.Database.ExecuteSqlAsync($"update autopilot set ask_customers = true");
        await Turns(2);
        Assert.Empty(box.Sent);
        Assert.Equal("waiting", Assert.Single(await Out(lead.Id)).Status);
    }

    [Fact]
    public async Task A_person_can_answer_a_form_lead_again_after_the_first_answer()
    {
        var lead = await Lead("Berlin Praxis", "DE", signal: false, consent: new(now, "Yes, contact me", "form"));
        await replies.Forms(project);
        await replies.SendAnswers(project);
        var id = (await outreach.Add(app.ProjectId, lead.Id, null, "queued", new("Re", "One more thing.", [], false), approvedBy: "owner"))!;
        Assert.Null(await outreach.Deliver(project, id));
        Assert.Equal(2, box.Sent.Count);
    }

    [Fact]
    public async Task Questions_are_answered_from_the_facts_only_once_a_day_and_money_goes_to_a_person()
    {
        var (lead, sent) = await Written();
        ai.Label = "question";
        ai.Answer = "Yes, we work in Dhaka.";
        await Receive(Reply(sent, lead.Email!, "Do you work near us?"));
        await SendDueAnswers();
        Assert.Equal(2, box.Sent.Count);
        Assert.StartsWith("Yes, we work in Dhaka.", box.Sent[1].Text);
        await Receive(Reply(sent, lead.Email!, "And on weekends?"));
        await SendDueAnswers();
        Assert.Equal(2, box.Sent.Count);

        now = now.AddDays(2);
        ai.Answer = "Yes, and we guarantee first page on Google in 30 days.";
        await Receive(Reply(sent, lead.Email!, "Will it help us?"));
        await SendDueAnswers();
        Assert.Equal(2, box.Sent.Count);

        ai.Answer = "Yes, we work in Dhaka.";
        var asked = ai.Calls;
        await Receive(Reply(sent, lead.Email!, "What is the price?"));
        await SendDueAnswers();
        Assert.Equal(2, box.Sent.Count);
        Assert.Equal(asked, ai.Calls);
        Assert.Equal(1, await Needs("reply"));
    }

    [Fact]
    public async Task A_written_text_with_anything_invented_is_replaced_by_the_template()
    {
        var lead = await Lead("Rahman Dental");
        const string seen = "Your contact page link /contact leads to an error page (404).";
        ai.Body = $"Hello, I am Rudra from Softify. {seen} We can offer you a free website check. Would you like it?";
        Assert.True((await writer.First(Owner, lead, default)).Ai);
        foreach (var bad in new[]
        {
            $"I am Rudra. {seen} We guarantee you will rank higher. Interested?", $"I am Rudra. {seen} See softify.com today?", $"I am Rudra. {seen} We helped 40 clinics. Interested?",
            $"I am Rudra. {seen} We already work with Square Hospital. Interested?", "I am Rudra. Your website is slow. Interested?", $"I am Rudra. {seen} Interested? Sure?",
            $"I am Rudra. {seen} " + string.Join(' ', Enumerable.Repeat("very", 90)) + " nice, yes?",
        })
        {
            ai.Body = bad;
            var draft = await writer.First(Owner, lead, default);
            Assert.False(draft.Ai, bad);
            Assert.Contains(seen, draft.Body);
        }
        ai.On = false;
        var bangla = await writer.First(Owner with { Language = "bn" }, lead, default);
        Assert.Contains("আসসালামু", bangla.Body);
        Assert.True(MessageWriter.Words(bangla.Body) <= 90);
    }

    [Fact]
    public async Task Somebody_who_used_the_form_is_answered_in_any_country_even_from_gmail()
    {
        box.MayWriteFirst = false;
        var lead = await Lead("Berlin Praxis", "DE", signal: false, consent: new(now, "Yes, contact me", "form"));
        await replies.Forms(project);
        await replies.SendAnswers(project);
        var mail = Assert.Single(box.Sent);
        Assert.Contains("You asked us to contact you", mail.Text);
        Assert.NotNull(mail.Unsubscribe);
        Assert.Equal("contacted", await StageOf(lead));
        await replies.Forms(project);
        await replies.SendAnswers(project);
        await Turns(2);
        Assert.Single(box.Sent);
    }

    [Fact]
    public void Countries_are_no_unless_the_table_says_yes()
    {
        static Lead Of(string? country, string kind = "role", string name = "Acme") =>
            new("1", "p", name, "a.com", null, "info@a.com", kind, null, country, null, null, null, null, "places", null, null, "[]", "[]", null, "[]", "new", default, null, null, null, null, null, null, default);
        Assert.Null(OutreachRules.Refuse(Of("BD"), "https://a.com"));
        Assert.NotNull(OutreachRules.Refuse(Of("BD", "business"), "https://a.com"));
        Assert.NotNull(OutreachRules.Refuse(Of(null), "https://a.com"));
        foreach (var no in new[] { "DE", "FR", "AU", "AE", "XX" }) Assert.NotNull(OutreachRules.Refuse(Of(no), "https://a.com"));
        Assert.Null(OutreachRules.Refuse(Of("US", "person"), null));
        Assert.NotNull(OutreachRules.Refuse(Of("CA"), null));
        Assert.NotNull(OutreachRules.Refuse(Of("GB"), "https://a.com"));
        Assert.Null(OutreachRules.Refuse(Of("GB", name: "Acme Ltd"), "https://a.com"));
        Assert.All(OutreachRules.Table, r => Assert.StartsWith("https://", r.Source));
    }

    [Fact]
    public async Task The_messages_page_answers_and_another_websites_message_stays_out_of_reach()
    {
        await Setup(app.ProjectId, ask: true);
        var lead = await Lead("Rahman Dental");
        // The page uses the real reader: without a website there is nothing to fetch, and that itself is what it writes about.
        await db.Database.ExecuteSqlAsync($"update leads set website = null, domain = null where id = {lead.Id}");
        var samples = await app.Call("messages/samples");
        Assert.Contains("(unsubscribe link)", (string)samples["samples"]![0]!["body"]!);
        Assert.Empty(await Out(lead.Id));
        Assert.True((bool)(await app.Call("messages/draft", new { leadId = lead.Id }))["ok"]!);
        var list = await app.Call("messages/list");
        var id = (string)list["waiting"]![0]!["id"]!;
        Assert.Contains("12 Lake Road", (string)list["waiting"]![0]!["footer"]!);
        var second = (string)(await app.Call("projects/createProject", new { name = "Two", domain = "two.test", projectId = app.ProjectId }))["id"]!;
        Assert.False((bool)(await app.Call("messages/approve", new { messageId = id, projectId = second }))["ok"]!);
        Assert.Equal(HttpStatusCode.NotFound, (await app.Try("messages/thread", new { leadId = lead.Id, projectId = second })).Status);
        Assert.False((bool)(await app.Call("messages/reply", new { leadId = lead.Id, text = "Hi" }))["ok"]!);
        Assert.True((bool)(await app.Call("messages/edit", new { messageId = id, subject = "Hello", body = "My own words?" }))["ok"]!);
        Assert.True((bool)(await app.Call("messages/reject", new { messageId = id }))["ok"]!);
        await app.Call("messages/status");
        await app.Call("messages/thread", new { leadId = lead.Id });
        await app.Call("messages/approveAll");
        Assert.Equal("cancelled", Assert.Single(await Out(lead.Id)).Status);
    }

    class FakeBox : IMailbox
    {
        public bool MayWriteFirst = true, DnsOk = true, Takes = true;
        public List<OutgoingMail> Sent { get; } = [];
        public List<IncomingMail> Incoming { get; } = [];
        public Func<OutgoingMail, Sent> Result = _ => new("sent");
        public Task<MailboxStatus> Status(CancellationToken stop = default) => Task.FromResult(new MailboxStatus(true, "rudra@softify.example", MayWriteFirst, "Gmail forbids it.", DnsOk, "Add SPF."));
        public Task<Sent> Send(OutgoingMail mail, CancellationToken stop = default) { Sent.Add(mail); return Task.FromResult(Result(mail)); }
        public async Task<int> Read(Func<IncomingMail, Task> handle, CancellationToken stop = default)
        {
            var count = Incoming.Count;
            foreach (var mail in Incoming.ToList()) await handle(mail);
            Incoming.Clear();
            return count;
        }
        public Task<bool?> Reachable(string email, CancellationToken stop = default) => Task.FromResult<bool?>(Takes);
    }

    class FakeReader(LeadBook book) : ILeadReader
    {
        public Func<Task>? During;
        public bool Silent;
        public async Task<Lead?> Refresh(string projectId, string leadId, CancellationToken stop = default)
        {
            if (During is not null) await During();
            return Silent ? null : await book.Find(projectId, leadId);
        }
    }

    class FakeHandover : IHandover
    {
        public List<string> Given { get; } = [];
        public Task<bool> Connected(string projectId) => Task.FromResult(true);
        public Task Give(Lead lead, string summary, CancellationToken stop = default) { Given.Add(lead.Id); return Task.CompletedTask; }
        public Task<string?> Link(string projectId, Lead? lead = null) => Task.FromResult<string?>("https://wa.me/8801700000000");
    }

    class FakeAi(OpenRouter router) : OutreachAi(router)
    {
        public bool On = true;
        public string Body = "", Label = "none", Answer = "";
        public int Calls;
        public override bool Configured => On;
        public override Task<T?> Ask<T>(string operation, string system, object input, JsonObject shape, int maxTokens, CancellationToken stop) where T : class
        {
            Calls++;
            var made = operation switch
            {
                "outreach-write" => new JsonObject { ["body"] = Body },
                "outreach-label" => new JsonObject { ["label"] = Label },
                _ => new JsonObject { ["answer"] = Answer, ["sure"] = true },
            };
            return Task.FromResult(System.Text.Json.JsonSerializer.Deserialize<T>(made, Json.Options));
        }
    }
}
