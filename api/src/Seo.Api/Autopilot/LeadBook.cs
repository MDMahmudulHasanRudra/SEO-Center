using System.Security.Cryptography;
using System.Text;
using System.Text.RegularExpressions;
using Microsoft.EntityFrameworkCore;
using Seo.Api.Core;
using Seo.Api.Data;
using Seo.Api.Features;

namespace Seo.Api.Autopilot;

/// <summary>The one place leads are added, moved and blocked, so every source follows the same rules.</summary>
[Service]
public partial class LeadBook(SeoDb db)
{
    // Free mail and page hosts: many businesses share them, so they say nothing about which business it is.
    public static readonly HashSet<string> SharedHosts = new(StringComparer.OrdinalIgnoreCase)
    {
        "gmail.com", "googlemail.com", "yahoo.com", "ymail.com", "rocketmail.com", "hotmail.com", "outlook.com", "live.com", "msn.com", "icloud.com", "me.com", "aol.com", "proton.me", "protonmail.com", "gmx.com", "mail.com", "yandex.com", "zoho.com",
        "facebook.com", "fb.com", "fb.me", "m.me", "instagram.com", "linkedin.com", "twitter.com", "x.com", "youtube.com", "tiktok.com", "wa.me", "whatsapp.com", "linktr.ee", "google.com", "goo.gl", "bit.ly", "business.site",
        "blogspot.com", "wordpress.com", "wixsite.com", "weebly.com", "webflow.io", "github.io", "myshopify.com", "sites.google.com",
    };
    static readonly string[] Roles = ["info", "contact", "contactus", "hello", "hi", "sales", "support", "office", "admin", "enquiry", "enquiries", "inquiry", "query", "mail", "email", "marketing", "business", "booking", "bookings", "reservation", "reservations", "care", "service", "services", "help", "team", "order", "orders", "shop", "store", "hr", "career", "careers", "accounts"];

    const string Columns = """
        l.id as "Id", l.project_id as "ProjectId", l.name as "Name", l.domain as "Domain", l.phone as "Phone", l.email as "Email", l.email_kind as "EmailKind", l.website as "Website", l.country as "Country", l.city as "City",
        l.address as "Address", l.category as "Category", l.language as "Language", l.source as "Source", l.source_url as "SourceUrl", l.licence as "Licence", l.contacts::text as "ContactsJson", l.signals::text as "SignalsJson",
        l.score as "Score", l.reasons::text as "ReasonsJson", l.stage as "Stage", l.stage_at as "StageAt", l.lost_reason as "LostReason", l.value as "Value", l.currency as "Currency", l.consent::text as "ConsentJson",
        l.checked_at as "CheckedAt", l.chithii_id as "ChithiiId", l.created_at as "CreatedAt"
        """;

    /// <summary>Leads by a condition on alias l that is written in code; everything from outside goes in as {0}, {1} …</summary>
#pragma warning disable EF1002
    public Task<List<Lead>> Where(string condition, params object[] values) => db.Database.SqlQueryRaw<Lead>($"select {Columns} from leads l where {condition}", values).ToListAsync();
#pragma warning restore EF1002
    public async Task<Lead?> Find(string projectId, string id) => (await Where("l.project_id = {0} and l.id = {1}", projectId, id)).FirstOrDefault();

    /// <summary>
    /// Adds a lead, or fills the gaps of the one that is already there. Null when they asked not to be contacted.
    /// The same business is recognized by its own domain, its phone, or its email.
    /// </summary>
    public async Task<(Lead Lead, bool Created)?> Add(string projectId, NewLead lead)
    {
        var name = lead.Name.Trim();
        if (name.Length == 0) name = Domain(lead.Website) ?? lead.Email ?? lead.Phone ?? throw AppError.Invalid("A lead needs a name, a website, an email or a phone number.");
        if (name.Length > 200) name = name[..200];
        var (domain, email, phone) = (Domain(lead.Website), Email(lead.Email), Phone(lead.Phone, lead.Country));
        var organization = await db.Projects.Where(p => p.Id == projectId).Select(p => p.OrganizationId).FirstOrDefaultAsync() ?? throw AppError.NotFound();
        // Somebody who writes to us themselves may do so even when we may not write first to them.
        if (lead.Consent is null && await Blocked(organization, email, domain, phone)) return null;
        var old = (await Where("l.project_id = {0} and ((l.domain is not null and l.domain = {1}) or (l.external_id is not null and l.external_id = {2}) or (l.email is not null and l.email = {3}) or (l.phone is not null and l.phone = {4})) order by l.created_at limit 1",
            projectId, domain ?? "", lead.ExternalId ?? "", email ?? "", phone ?? "")).FirstOrDefault();
        var (kind, contacts, consent) = (email is null ? null : lead.EmailKind ?? KindOf(email, name, domain), Json.Write(lead.Contacts), lead.Consent is null ? null : Json.Write(lead.Consent));
        if (old is not null)
        {
            // A form gives consent for what was typed into it, never for an address that was found elsewhere.
            await db.Database.ExecuteSqlAsync($"""
                update leads set phone = coalesce(phone, {phone}), email_kind = case when email is null then {kind} else email_kind end, email = coalesce(email, {email}), website = coalesce(website, {lead.Website}),
                  domain = coalesce(domain, case when exists (select 1 from leads o where o.project_id = {projectId} and o.domain = {domain}) then null else {domain} end),
                  country = coalesce(country, {lead.Country}), city = coalesce(city, {lead.City}), address = coalesce(address, {lead.Address}), category = coalesce(category, {lead.Category}), language = coalesce(language, {lead.Language}),
                  consent = coalesce(consent, case when email is null or email = {email} then {consent}::jsonb end), contacts = case when contacts = '[]'::jsonb then {contacts}::jsonb else contacts end, updated_at = now() where id = {old.Id}
                """);
            if (lead.Message is { Length: > 0 } again) await Event(old.Id, "form", again);
            return ((await Find(projectId, old.Id))!, false);
        }
        var id = Guid.NewGuid().ToString();
        // Two jobs may find the same business at once: the second one gets the first one's row.
        var added = await db.Database.ExecuteSqlAsync($"""
            insert into leads (id, project_id, name, domain, phone, email, email_kind, website, country, city, address, category, language, source, source_url, licence, external_id, contacts, consent)
            values ({id}, {projectId}, {name}, {domain}, {phone}, {email}, {kind}, {lead.Website}, {lead.Country}, {lead.City}, {lead.Address}, {lead.Category}, {lead.Language}, {lead.Source}, {lead.SourceUrl}, {lead.Licence}, {lead.ExternalId},
              {contacts}::jsonb, {consent}::jsonb) on conflict do nothing
            """);
        if (added == 0) return (await Where("l.project_id = {0} and (l.domain = {1} or l.external_id = {2}) limit 1", projectId, domain ?? "", lead.ExternalId ?? "")).FirstOrDefault() is { } other ? (other, false) : null;
        await Event(id, lead.Consent is null ? "found" : "form", lead.Message is { Length: > 0 } text ? text : lead.SourceUrl is { } from ? $"Found at {from}" : "Added");
        return ((await Find(projectId, id))!, true);
    }

    public Task Event(string leadId, string kind, string text, string? byUser = null) =>
        db.Database.ExecuteSqlAsync($"insert into lead_events (lead_id, kind, text, by_user) values ({leadId}, {kind}, {text}, {byUser})");

    /// <summary>Moves a lead. A move by the program never goes back a step and never touches won or lost.</summary>
    /// <param name="byUser">The person's name; null when the program does it.</param>
    public async Task<bool> Move(string projectId, string leadId, string stage, string? reason = null, string? byUser = null)
    {
        if (await Find(projectId, leadId) is not { } lead) throw AppError.NotFound();
        if (lead.Stage == stage || byUser is null && (lead.Stage is Stage.Won or Stage.Lost || Array.IndexOf(Stage.All, stage) < Array.IndexOf(Stage.All, lead.Stage))) return false;
        await db.Database.ExecuteSqlAsync($"update leads set stage = {stage}, stage_at = now(), lost_reason = {(stage == Stage.Lost ? reason : null)}, updated_at = now() where id = {leadId}");
        // A closed lead gets no more messages from the plan.
        if (stage is Stage.Won or Stage.Lost) await Cancel(leadId);
        await Event(leadId, "stage", $"{lead.Stage} → {stage}{(reason is null ? "" : ": " + reason)}", byUser);
        return true;
    }

    /// <summary>Takes back everything that has not left yet.</summary>
    public Task Cancel(string leadId) => db.Database.ExecuteSqlAsync($"update lead_messages set status = 'cancelled' where lead_id = {leadId} and direction = 'out' and status in ('waiting', 'queued')");

    /// <summary>Never write to them again: this email, and their own domain and phone when <paramref name="whole"/> is true. Works at once and outlives the lead.</summary>
    public async Task Block(string projectId, Lead lead, string reason, bool whole = false)
    {
        var organization = await db.Projects.Where(p => p.Id == projectId).Select(p => p.OrganizationId).FirstAsync();
        await Block(organization, "email", lead.Email, reason);
        if (whole) { await Block(organization, "domain", lead.Domain, reason); await Block(organization, "phone", lead.Phone, reason); }
        await Cancel(lead.Id);
    }
    public async Task Block(string organizationId, string kind, string? value, string reason)
    {
        if (string.IsNullOrEmpty(value)) return;
        var hint = value.Length < 6 ? "…" : value[..2] + "…" + value[^4..];
        await db.Database.ExecuteSqlAsync($"insert into lead_suppressions (organization_id, kind, hash, hint, reason) values ({organizationId}, {kind}, {Hash(value)}, {hint}, {reason}) on conflict do nothing");
    }

    public async Task<bool> Blocked(string organizationId, string? email, string? domain, string? phone)
    {
        var hashes = new[] { ("email", email), ("domain", domain ?? (email is null ? null : Domain(email[(email.IndexOf('@') + 1)..]))), ("phone", phone) }.Where(v => !string.IsNullOrEmpty(v.Item2)).Select(v => v.Item1 + ":" + Hash(v.Item2!)).ToArray();
        return hashes.Length > 0 && await db.Database.SqlQuery<bool>($"select exists (select 1 from lead_suppressions where organization_id = {organizationId} and kind || ':' || hash = any({hashes})) as \"Value\"").SingleAsync();
    }

    static string Hash(string value) => Convert.ToHexStringLower(SHA256.HashData(Encoding.UTF8.GetBytes(value.Trim().ToLowerInvariant())));

    /// <summary>The business's own domain, or null for a Facebook page, a free host and anything that is not an address.</summary>
    public static string? Domain(string? website)
    {
        if (string.IsNullOrWhiteSpace(website)) return null;
        if (!Uri.TryCreate(website.Contains("://") ? website.Trim() : "https://" + website.Trim(), UriKind.Absolute, out var url) || url.HostNameType != UriHostNameType.Dns || !url.Host.Contains('.')) return null;
        var host = url.IdnHost.ToLowerInvariant();
        var own = SiteMonitor.Registrable(host);
        return SharedHosts.Contains(own) || SharedHosts.Contains(host) ? null : own;
    }

    [GeneratedRegex(@"^[a-z0-9._%+'-]{1,64}@([a-z0-9](?:[a-z0-9-]*[a-z0-9])?\.)+[a-z]{2,24}$")] private static partial Regex Address();
    public static string? Email(string? text)
    {
        var email = text?.Trim().ToLowerInvariant();
        if (email?.StartsWith("mailto:") == true) email = email[7..].Split('?')[0];
        return email is { Length: <= 254 } && Address().IsMatch(email) && !email.Contains("..") ? email : null;
    }

    /// <summary>In the international form. Null when the country is not known well enough to be sure.</summary>
    // shortcut: rules for the countries in Dial, not a numbering-plan library.
    public static string? Phone(string? text, string? country)
    {
        if (string.IsNullOrWhiteSpace(text)) return null;
        var latin = string.Concat(text.Select(c => char.IsDigit(c) ? (char)('0' + (int)char.GetNumericValue(c)) : c));
        var digits = string.Concat(latin.Where(char.IsAsciiDigit));
        if (latin.TrimStart().StartsWith('+')) return digits.Length is >= 8 and <= 15 ? "+" + digits : null;
        if (digits.StartsWith("00")) return digits.Length is >= 10 and <= 17 ? "+" + digits[2..] : null;
        if (country is null || !Dial.TryGetValue(country, out var code)) return null;
        if (digits.StartsWith(code) && digits.Length >= code.Length + 8) return digits.Length <= 15 ? "+" + digits : null;
        digits = digits.TrimStart('0');
        return digits.Length is >= 7 and <= 12 ? "+" + code + digits : null;
    }
    static readonly Dictionary<string, string> Dial = new(StringComparer.OrdinalIgnoreCase)
    {
        ["BD"] = "880", ["IN"] = "91", ["PK"] = "92", ["NP"] = "977", ["LK"] = "94", ["US"] = "1", ["CA"] = "1", ["GB"] = "44", ["AE"] = "971", ["SA"] = "966", ["QA"] = "974", ["MY"] = "60", ["SG"] = "65", ["AU"] = "61", ["DE"] = "49", ["FR"] = "33", ["IT"] = "39", ["ES"] = "34",
    };

    /// <summary>role (info@), business (their name before a free mail host), person, or unknown.</summary>
    public static string KindOf(string email, string business, string? domain)
    {
        var (box, host) = (email[..email.IndexOf('@')], email[(email.IndexOf('@') + 1)..]);
        var plain = string.Concat(box.Where(char.IsLetter));
        if (Roles.Contains(plain)) return "role";
        // "Rahman Dental Care" and rahmandental@gmail.com: a word of five letters or two shorter ones in common.
        var words = Regex.Split(business.ToLowerInvariant(), "[^a-z0-9]+").Where(w => w.Length > 2 && plain.Contains(w)).ToList();
        if (words.Any(w => w.Length >= 5) || words.Count >= 2 || domain is not null && plain == domain.Split('.')[0].Replace("-", "")) return "business";
        return SharedHosts.Contains(host) ? "unknown" : "person";
    }
}
