using System.ComponentModel.DataAnnotations;
using System.Security.Cryptography;
using System.Text.RegularExpressions;
using Hangfire;
using Microsoft.EntityFrameworkCore;
using Seo.Api.Alerts;
using Seo.Api.Auth;
using Seo.Api.Core;
using Seo.Api.Crawl;
using Seo.Api.Data;
using Seo.Api.Data.Entities;

namespace Seo.Api.Autopilot;

/// <summary>Sliding limits for the public addresses. In memory: a restart forgets them, the daily limit in the database does not.</summary>
[Service(ServiceLifetime.Singleton)]
public class InboundLimit
{
    readonly Dictionary<string, Queue<DateTime>> used = [];

    public bool Take(string key, int most, TimeSpan within)
    {
        lock (used)
        {
            var now = DateTime.UtcNow;
            // Addresses cost nothing to change, so the list itself is kept small.
            if (used.Count > 20_000) foreach (var old in used.Where(u => u.Value.Count == 0 || now - u.Value.Last() > TimeSpan.FromDays(1)).Select(u => u.Key).ToList()) used.Remove(old);
            if (used.Count > 100_000) used.Clear();
            if (!used.TryGetValue(key, out var mine)) used[key] = mine = new();
            while (mine.Count > 0 && now - mine.Peek() >= within) mine.Dequeue();
            if (mine.Count >= most) return false;
            mine.Enqueue(now);
            return true;
        }
    }

    public void Clear() { lock (used) used.Clear(); }
}

/// <summary>What a visitor's browser sends. CompanyUrl is the hidden trap field; Ts says when the form was shown.</summary>
public record FormPost(string? Form, string? Name, string? Contact, string? Message, string? Website, bool Consent, string? V, string? Ts, string? CompanyUrl);
public record FormAnswer(bool Ok, string Message, int? Score = null, string[]? Problems = null);

/// <summary>The forms on the owner's website: settings for the owner, and what happens when somebody sends one.</summary>
public partial class Forms(SeoDb db, AutopilotState state, LeadBook leads, AlertSender alerts, Secrets secrets, PublicWeb web, InboundLimit limit,
    IMailbox mailbox, IBackgroundJobClient jobs, AppAddress address)
{
    public record SaveInput(bool Enabled, [Required] FormSettings Settings);
    public record EntryRow(string Id, string Kind, string Name, string Contact, string? Message, string? Website, string? LeadId, DateTime At);
    public record Form(string ProjectId, string Key, bool Enabled, FormSettings Settings, Project Project, Profile Profile)
    {
        public string Business => SiteReportMail.Business(Profile, Project.Name);
    }
    record Row(string ProjectId, string Key, bool Enabled, string SettingsJson);

    const string TooFast = "Please wait a moment and send again.";
    const string Slow = "That is a lot of messages. Please try again later.";

    [GeneratedRegex(@"^#[0-9a-fA-F]{6}$")] private static partial Regex Colour();
    [GeneratedRegex(@"[\p{Cc}\p{Cf}-[\u200c\u200d]]")] private static partial Regex Control();
    [GeneratedRegex(@"[^\p{L}\p{M}\p{N} .,'&()\-\u200c\u200d]")] private static partial Regex NotName();

    async Task<Row?> Stored(string column, string value) => column == "key"
        ? (await db.Database.SqlQuery<Row>($"select project_id as \"ProjectId\", key as \"Key\", enabled as \"Enabled\", settings::text as \"SettingsJson\" from inbound_forms where key = {value}").ToListAsync()).FirstOrDefault()
        : (await db.Database.SqlQuery<Row>($"select project_id as \"ProjectId\", key as \"Key\", enabled as \"Enabled\", settings::text as \"SettingsJson\" from inbound_forms where project_id = {value}").ToListAsync()).FirstOrDefault();

    /// <summary>A form that is switched on, by its public key.</summary>
    public async Task<Form?> Open(string key)
    {
        if (key.Length is < 16 or > 40 || await Stored("key", key) is not { Enabled: true } row) return null;
        var project = await db.Projects.AsNoTracking().FirstOrDefaultAsync(p => p.Id == row.ProjectId && p.ArchivedAt == null);
        if (project is null) return null;
        return new(row.ProjectId, row.Key, true, Json.Read<FormSettings>(row.SettingsJson) ?? new(), project, (await state.Read(row.ProjectId)).Profile);
    }

    /// <summary>The time the form was shown, sealed so a program cannot make one up.</summary>
    public string Ticket(string key, DateTimeOffset at) => secrets.Seal($"{key}|{at.ToUnixTimeSeconds()}");
    long? Age(string key, string? ticket) => secrets.Open(ticket)?.Split('|') is [var k, var at] && k == key && long.TryParse(at, out var shown) ? DateTimeOffset.UtcNow.ToUnixTimeSeconds() - shown : null;

    public async Task<(int Status, FormAnswer Answer)> Receive(Form form, FormPost post, string from, CancellationToken stop)
    {
        var words = form.Settings.Texts(form.Business);
        var check = post.Form == "check";
        var thanks = new FormAnswer(true, words["thanks"]);
        (int, FormAnswer) No(string why, int status = 200) => (status, new(false, why));
        if (check ? !form.Settings.Check : !form.Settings.Contact) return No("This form is not open.", 404);
        if (!limit.Take($"ip:{form.ProjectId}:{from}", 5, TimeSpan.FromMinutes(10)) || !limit.Take($"day:{from}", 30, TimeSpan.FromDays(1))) return No(Slow, 429);
        // A person never sees this field. The program that filled it learns nothing.
        if (!string.IsNullOrEmpty(post.CompanyUrl)) return (200, thanks);
        switch (Age(form.Key, post.Ts))
        {
            case null or > 86_400: return No("This page is old. Reload it and send again.");
            case < 3: return No(TooFast);
        }
        if (!post.Consent) return No("Tick the box to agree first.");
        if (post.V != FormSettings.Mark(words["consent"])) return No("The text next to the box has changed. Reload the page and send again.");

        static string Clean(string? text, int max) { var t = Control().Replace((text ?? "").ReplaceLineEndings("\n").Replace('\n', '\u0001'), m => m.Value == "\u0001" ? "\n" : " ").Trim(); return t.Length > max ? t[..max] : t; }
        var contact = Clean(post.Contact, 254);
        var email = LeadBook.Email(contact);
        var country = form.Profile.Areas.FirstOrDefault()?.Country;
        var digits = contact.Count(char.IsDigit);
        var isPhone = email is null && !check && digits is >= 7 and <= 15 && contact.All(c => char.IsDigit(c) || c is ' ' or '+' or '-' or '(' or ')' or '.');
        if (email is null && !isPhone) return No(check ? "Enter a working email address." : "Enter an email address or a phone number.");
        var name = NotName().Replace(Clean(post.Name, 100).Replace('\n', ' '), "").Trim();
        if (!check && name.Length == 0) return No("Enter your name.");
        var message = check ? "" : Clean(post.Message, 2000);
        var website = Clean(post.Website, 200).Replace('\n', ' ');
        var host = FormSettings.Host(website);
        if (check && host is null) return No("Enter your website address, like example.com.");

        var kind = check ? "check" : "contact";
        var today = await db.Database.SqlQuery<int>($"select count(*)::int as \"Value\" from inbound_entries where project_id = {form.ProjectId} and kind <> 'test' and at > now() - interval '1 day'").SingleAsync();
        if (today >= 200) return No(Slow, 429);

        SiteCheck.Result? result = null;
        var answer = thanks;
        if (check)
        {
            // So the check cannot be used to hammer one website.
            if (!limit.Take($"check:{from}", 3, TimeSpan.FromMinutes(10)) || !limit.Take($"target:{host}", 3, TimeSpan.FromMinutes(10))) return No(Slow, 429);
            (result, var why) = await SiteCheck.Run(web, website, stop);
            if (result is null) return No(why!);
            var later = (await state.Read(form.ProjectId)).PausedAt is null;
            if (later) { Providers.CostScope.Current = AutopilotState.Scope(form.Project); later = (await mailbox.Status(stop)).Connected; }
            var bn = form.Settings.Language == "bn";
            answer = new(true, later ? (bn ? "পুরো তালিকা আমরা আপনার ইমেইলে পাঠাব।" : "We will email you the full list.") : (bn ? "পুরো তালিকা নিয়ে আমরা আপনার সাথে যোগাযোগ করব।" : "We will get back to you with the full list."),
                result.Score, [.. result.Problems.Take(3).Select(p => SiteCheck.Title(p, form.Settings.Language))]);
        }

        // Pressing send twice makes one entry. The answer is the same either way.
        if (await db.Database.SqlQuery<bool>($"""
            select exists (select 1 from inbound_entries where project_id = {form.ProjectId} and kind = {kind} and lower(contact) = lower({contact}) and coalesce(message, '') = {message} and coalesce(website, '') = {website}
              and at > now() - interval '10 minutes') as "Value"
            """).SingleAsync()) return (200, answer);

        // A stranger can type any website. It is tied to a business we already know only when the email is that business's own.
        string? site = null;
        if (LeadBook.Domain(website) is { } domain)
        {
            var known = (await leads.Where("l.project_id = {0} and l.domain = {1}", form.ProjectId, domain)).FirstOrDefault();
            if (known is null || email is not null && (known.Email == email || known.Email is null && email.EndsWith("@" + domain))) site = website;
        }
        var about = message.Length > 0 ? message : check ? "Asked for a free website check" : "Sent the contact form";
        if (website.Length > 0 && site is null) about += $"\nWebsite they gave: {website}";
        var added = await leads.Add(form.ProjectId, new NewLead(name.Length > 0 ? name : host ?? email!, check ? "website-check" : "website-form")
        {
            Website = site, Email = email, Phone = isPhone ? contact : null, Country = country, Language = form.Settings.Language, Message = about,
            Contacts = [new(email is null ? "phone" : "email", email ?? contact, "your form", DateTime.UtcNow)],
            Consent = new(DateTime.UtcNow, words["consent"], check ? "website check form" : "contact form"),
        });
        var leadId = added?.Lead.Id;
        var id = Guid.NewGuid().ToString();
        await db.Database.ExecuteSqlAsync($"""
            insert into inbound_entries (id, project_id, lead_id, kind, name, contact, message, website, words, result)
            values ({id}, {form.ProjectId}, {leadId}, {kind}, {name}, {contact}, {(message == "" ? null : message)}, {(website == "" ? null : website)}, {words["consent"]}, {(result is null ? null : Json.Write(result))}::jsonb)
            """);
        var who = name.Length > 0 ? name : host ?? "Somebody";
        var said = check ? $"{who} asked for a free website check on your website." : $"{who} wrote to you with the form on your website.";
        var link = $"/p/{form.ProjectId}/customers{(leadId is null ? "" : $"?lead={leadId}")}";
        await state.Log(form.ProjectId, Half.Customers, "form", said, link, leadId);
        // The first twenty of a day alert the owner; a flood must not fill their phone.
        if (today < 20) await alerts.Raise(form.ProjectId, new("autopilot", "New enquiry", said, alerts.Link(link)));
        if (result is not null) jobs.Enqueue<SiteReportMail>(m => m.Send(id));
        return (200, answer);
    }

    // ---- The owner's page ----

    [Rpc("forms/get")]
    public async Task<object> Get(Ctx ctx)
    {
        var row = await Stored("project", ctx.ProjectId);
        var profile = (await state.Read(ctx.ProjectId)).Profile;
        var settings = row is null ? new FormSettings { Language = profile.Language == "bn" ? "bn" : "en", Phone = profile.Sender.Phone ?? "", Whatsapp = profile.Goal is { Kind: "whatsapp", Value: { } w } ? w : "" }
            : Json.Read<FormSettings>(row.SettingsJson) ?? new();
        var business = SiteReportMail.Business(profile, ctx.Project.Name);
        return new
        {
            Enabled = row?.Enabled ?? false, row?.Key, Settings = settings, Domain = ctx.Project.Domain,
            Defaults = new Dictionary<string, Dictionary<string, string>> { ["en"] = new FormSettings().Texts(business), ["bn"] = new FormSettings { Language = "bn" }.Texts(business) },
            Address = await address.For(ctx.UserId), CanEdit = Permissions.Can(ctx.Role, Permissions.ManageIntegrations),
            Entries = await db.Database.SqlQuery<EntryRow>($"""
                select id as "Id", kind as "Kind", name as "Name", contact as "Contact", message as "Message", website as "Website", lead_id as "LeadId", at as "At"
                from inbound_entries where project_id = {ctx.ProjectId} order by at desc limit 20
                """).ToListAsync(),
        };
    }

    [Rpc("forms/save")]
    public async Task<object> Save(Ctx ctx, SaveInput input)
    {
        ctx.Require(Permissions.ManageIntegrations);
        object No(string why) => new { Ok = false, Message = why };
        var s = input.Settings;
        static string Cut(string? t, int max) { var v = Control().Replace(t ?? "", " ").Trim(); return v.Length > max ? v[..max] : v; }
        var country = (await state.Read(ctx.ProjectId)).Profile.Areas.FirstOrDefault()?.Country;
        string? whatsapp = "", phone = "";
        if (!string.IsNullOrWhiteSpace(s.Whatsapp) && (whatsapp = LeadBook.Phone(s.Whatsapp, country)) is null) return No("Write the WhatsApp number with the country code, like +8801712345678.");
        if (!string.IsNullOrWhiteSpace(s.Phone) && (phone = LeadBook.Phone(s.Phone, country)) is null) return No("Write the phone number with the country code, like +8801712345678.");
        var domains = (s.Domains ?? []).Where(d => !string.IsNullOrWhiteSpace(d)).ToArray();
        if (domains.Length > 20) return No("Add at most 20 websites.");
        if (domains.FirstOrDefault(d => FormSettings.Host(d) is null) is { } bad) return No($"\"{Cut(bad, 60)}\" is not a website address.");
        var clean = new FormSettings
        {
            Language = s.Language == "bn" ? "bn" : "en", Color = Colour().IsMatch(s.Color ?? "") ? s.Color! : "#2563eb",
            Title = Cut(s.Title, 80), Intro = Cut(s.Intro, 200), Button = Cut(s.Button, 40), Consent = Cut(s.Consent, 300), Thanks = Cut(s.Thanks, 200),
            Contact = s.Contact, Check = s.Check, Whatsapp = whatsapp!, Phone = phone!, Domains = [.. domains.Select(d => FormSettings.Host(d)!).Distinct()],
        };
        if (input.Enabled && !clean.Contact && !clean.Check) return No("Keep at least one of the two forms on.");
        var key = Convert.ToHexStringLower(RandomNumberGenerator.GetBytes(12));
        await db.Database.ExecuteSqlAsync($"""
            insert into inbound_forms (project_id, key, enabled, settings) values ({ctx.ProjectId}, {key}, {input.Enabled}, {Json.Write(clean)}::jsonb)
            on conflict (project_id) do update set enabled = excluded.enabled, settings = excluded.settings, updated_at = now()
            """);
        return new { Ok = true, Message = input.Enabled ? "Saved. Your form is on." : "Saved. Your form is off." };
    }

    /// <summary>A made-up enquiry: shows in the list and sends the alert, but adds no lead.</summary>
    [Rpc("forms/test")]
    public async Task<object> Test(Ctx ctx)
    {
        if (!limit.Take($"test:{ctx.UserId}", 3, TimeSpan.FromMinutes(10))) return new { Ok = false, Message = "Wait a few minutes before the next test." };
        await db.Database.ExecuteSqlAsync($"insert into inbound_entries (id, project_id, kind, name, contact, message) values ({Guid.NewGuid().ToString()}, {ctx.ProjectId}, 'test', 'Test visitor', {ctx.UserEmail}, 'This is a test from your Forms page.')");
        var alert = new Alert("autopilot", $"{ctx.Project.Name}: test enquiry", "This is how you hear about a new enquiry from your website.", alerts.Link($"/p/{ctx.ProjectId}/customers/forms"));
        var email = alerts.Channels.First(c => c.Channel == "email");
        if (email.Connected)
        {
            var error = await alerts.Try(email, alert, ctx.UserEmail);
            return new { Ok = error is null, Message = error ?? $"Sent a test to {ctx.UserEmail}. It is also in the list below." };
        }
        return new { Ok = false, Message = "The test is in the list below. To get new enquiries by email, connect email on the Integrations page." };
    }
}
