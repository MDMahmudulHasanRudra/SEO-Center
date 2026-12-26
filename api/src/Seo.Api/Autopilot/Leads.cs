using System.ComponentModel.DataAnnotations;
using System.Globalization;
using System.Text;
using System.Text.RegularExpressions;
using Microsoft.EntityFrameworkCore;
using Seo.Api.Auth;
using Seo.Api.Core;
using Seo.Api.Data;

namespace Seo.Api.Autopilot;

public record LeadFilter(string ProjectId, [MaxLength(100)] string? Search = null, string? Stage = null, [MaxLength(100)] string? Category = null, [MaxLength(100)] string? City = null,
    bool Email = false, bool Phone = false, bool Website = false, int? MinScore = null, string? Sort = null, bool Ascending = false, int Page = 1);
public record LeadId(string ProjectId, [Required, MaxLength(64)] string Id);
public record LeadMove(string ProjectId, [Required, MaxLength(64)] string Id, [Required, MaxLength(20)] string Stage, [MaxLength(300)] string? Reason = null);
public record LeadNote(string ProjectId, [Required, MaxLength(64)] string Id, [Required, MaxLength(2000)] string Text);
public record LeadValue(string ProjectId, [Required, MaxLength(64)] string Id, [Range(0, 1e12)] double? Value, [MaxLength(3)] string? Currency = null);
public record LeadDelete(string ProjectId, [Required, MaxLength(64)] string Id, bool NeverAgain = true);
/// <summary>One lead as typed or as a row of a file. Everything is cut to length, not refused: one long cell must not stop a whole file.</summary>
public record LeadRow(string? Name = null, string? Website = null, string? Email = null, string? Phone = null, string? City = null, string? Country = null, string? Address = null, string? Category = null, string? Note = null);
public record LeadAdd(string ProjectId, LeadRow Lead);
public record LeadImport(string ProjectId, [Required, MaxLength(5000, ErrorMessage = "A file may hold up to 5,000 rows.")] LeadRow[] Rows, [MaxLength(40)] string? Country = null, bool Preview = false);

/// <summary>The team's list of leads: everybody in the team sees it and works it; removing a lead for good is for admins.</summary>
public partial class Leads(SeoDb db, LeadBook book, AutopilotState state)
{
    public const int PageSize = 50;
    const int BoardSize = 30, MostExported = 20_000;
    public const string DontContact = "Don't contact again";

    // Written here, never from input: the order by clause cannot take a parameter.
    static readonly Dictionary<string, string> Sorts = new() { ["score"] = "l.score", ["name"] = "lower(l.name)", ["added"] = "l.created_at", ["changed"] = "l.stage_at", ["value"] = "l.value" };

    static (string Where, object[] Values) Condition(string projectId, LeadFilter f)
    {
        var values = new List<object> { projectId };
        var where = new StringBuilder("l.project_id = {0}");
        string Add(object value) { values.Add(value); return "{" + (values.Count - 1) + "}"; }
        if (f.Search?.Trim() is { Length: > 0 } search)
        {
            var p = Add("%" + search.Replace("\\", "\\\\").Replace("%", "\\%").Replace("_", "\\_") + "%");
            where.Append($" and (l.name ilike {p} or l.domain ilike {p} or l.email ilike {p} or l.phone ilike {p} or l.city ilike {p})");
        }
        if (!string.IsNullOrEmpty(f.Stage)) where.Append($" and l.stage = {Add(f.Stage)}");
        if (!string.IsNullOrEmpty(f.Category)) where.Append($" and l.category = {Add(f.Category)}");
        if (!string.IsNullOrEmpty(f.City)) where.Append($" and l.city = {Add(f.City)}");
        if (f.Email) where.Append(" and l.email is not null");
        if (f.Phone) where.Append(" and l.phone is not null");
        if (f.Website) where.Append(" and l.website is not null");
        if (f.MinScore is { } min) where.Append($" and l.score >= {Add(min)}");
        return (where.ToString(), [.. values]);
    }

    static string Order(LeadFilter f) => $" order by {Sorts.GetValueOrDefault(f.Sort ?? "score", "l.score")} {(f.Ascending ? "asc" : "desc")} nulls last, l.created_at desc, l.id";

#pragma warning disable EF1002
    Task<int> Count(string where, object[] values) => db.Database.SqlQueryRaw<int>($"select count(*)::int as \"Value\" from leads l where {where}", values).SingleAsync();
#pragma warning restore EF1002

    static object Short(Lead l) => new { l.Id, l.Name, l.Domain, l.Email, Phone = PhoneOf(l), l.Website, l.City, l.Category, l.Score, l.Stage, l.StageAt, l.Value, l.Currency, l.CreatedAt };
    static string? PhoneOf(Lead l) => l.Phone ?? l.Contacts.FirstOrDefault(c => c.Kind is "phone" or "whatsapp")?.Value;

    public record Numbers(int NewThisWeek, int WrittenTo, int Answered, int Interested, int Won, int All);

    [Rpc("leads/list")]
    public async Task<object> List(Ctx ctx, LeadFilter input, CancellationToken stop)
    {
        var (where, values) = Condition(ctx.ProjectId, input);
        var total = await Count(where, values);
        var page = Math.Clamp(input.Page, 1, Math.Max(1, (total + PageSize - 1) / PageSize));
        var rows = await book.Where($"{where}{Order(input)} limit {PageSize} offset {(page - 1) * PageSize}", values);
        var numbers = await db.Database.SqlQuery<Numbers>($"""
            select count(*) filter (where l.created_at > now() - interval '7 days')::int as "NewThisWeek",
              count(*) filter (where l.stage in ('contacted', 'replied', 'interested', 'won') or exists (select 1 from lead_messages m where m.lead_id = l.id and m.direction = 'out' and m.status = 'sent'))::int as "WrittenTo",
              count(*) filter (where l.stage in ('replied', 'interested', 'won') or exists (select 1 from lead_messages m where m.lead_id = l.id and m.direction = 'in'))::int as "Answered",
              count(*) filter (where l.stage in ('interested', 'won'))::int as "Interested",
              count(*) filter (where l.stage = 'won')::int as "Won", count(*)::int as "All"
            from leads l where l.project_id = {ctx.ProjectId}
            """).SingleAsync(stop);
        var categories = await db.Database.SqlQuery<string>($"select distinct category as \"Value\" from leads where project_id = {ctx.ProjectId} and category <> '' order by 1 limit 200").ToListAsync(stop);
        var cities = await db.Database.SqlQuery<string>($"select distinct city as \"Value\" from leads where project_id = {ctx.ProjectId} and city <> '' order by 1 limit 200").ToListAsync(stop);
        return new { rows = rows.Select(Short), total, page, pageSize = PageSize, numbers, categories, cities, canRemove = Permissions.Can(ctx.Role, Permissions.DeleteProject) };
    }

    [Rpc("leads/board")]
    public async Task<object> Board(Ctx ctx, LeadFilter input, CancellationToken stop)
    {
        var columns = new List<object>();
        foreach (var stage in Stage.All)
        {
            var (where, values) = Condition(ctx.ProjectId, input with { Stage = stage });
            columns.Add(new { stage, total = await Count(where, values), rows = (await book.Where($"{where}{Order(input)} limit {BoardSize}", values)).Select(Short) });
        }
        return new { columns };
    }

    async Task<Lead> Find(Ctx ctx, string id) => await book.Find(ctx.ProjectId, id) ?? throw AppError.NotFound();

    async Task<bool> IsBlocked(Ctx ctx, Lead lead) => await book.Blocked(ctx.OrganizationId, lead.Email, lead.Domain, lead.Phone);

    public record Event(DateTime At, string Kind, string Text, string? By);

    [Rpc("leads/get")]
    public async Task<object> Get(Ctx ctx, LeadId input, CancellationToken stop)
    {
        var lead = await Find(ctx, input.Id);
        var events = await db.Database.SqlQuery<Event>($"""
            select e.at as "At", e.kind as "Kind", e.text as "Text", e.by_user as "By" from lead_events e where e.lead_id = {lead.Id} order by e.id desc limit 200
            """).ToListAsync(stop);
        var blocked = await IsBlocked(ctx, lead);
        var phone = PhoneOf(lead);
        var profile = (await state.Read(ctx.ProjectId)).Profile;
        return new
        {
            lead = new
            {
                lead.Id, lead.Name, lead.Domain, lead.Email, lead.EmailKind, Phone = phone, lead.Website, lead.Country, lead.City, lead.Address, lead.Category, lead.Source, lead.SourceUrl, lead.Licence,
                lead.Score, lead.Reasons, lead.Contacts, lead.Signals, lead.Stage, lead.StageAt, lead.LostReason, lead.Value, lead.Currency, lead.Consent, lead.CheckedAt, lead.CreatedAt, lead.ChithiiId,
            },
            events, blocked,
            // A person who asked not to be contacted gets no button that contacts them.
            call = blocked || phone is null ? null : "tel:" + Regex.Replace(phone, @"[^\d+]", ""),
            whatsapp = blocked ? null : WhatsApp(lead, profile),
            canRemove = Permissions.Can(ctx.Role, Permissions.DeleteProject),
        };
    }

    /// <summary>A link that opens WhatsApp with a text ready; a person presses send. Null without a number in international form.</summary>
    public static string? WhatsApp(Lead lead, Profile profile)
    {
        var number = lead.Contacts.Where(c => c.Kind == "whatsapp").Select(c => International(c.Value, lead.Country)).FirstOrDefault(n => n is not null) ?? International(PhoneOf(lead), lead.Country);
        if (number is null) return null;
        var (name, business, offer) = (profile.Sender.Name.Trim(), (profile.Sender.Business.Trim() is { Length: > 0 } b ? b : profile.Business).Trim(), profile.Offer.Trim());
        var text = profile.Language == "bn"
            ? $"আসসালামু আলাইকুম। {(name.Length > 0 ? $"আমি {name}{(business.Length > 0 ? $", {business} থেকে" : "")}। " : "")}{(offer.Length > 0 ? $"আমরা দিচ্ছি: {offer}। " : "")}এখন কি একটু কথা বলা যাবে?"
            : $"Hello{(name.Length > 0 ? $", this is {name}{(business.Length > 0 ? $" from {business}" : "")}" : "")}. {(offer.Length > 0 ? $"We offer {offer.TrimEnd('.')}. " : "")}Is this a good time to talk?";
        return $"https://wa.me/{number}?text={Uri.EscapeDataString(text)}";
    }
    static string? International(string? value, string? country)
    {
        if (value is null) return null;
        var link = Regex.Match(value, @"(?:wa\.me/|[?&]phone=)\+?(\d{8,15})");
        return link.Success ? link.Groups[1].Value : LeadBook.Phone(value, country)?.TrimStart('+');
    }

    [Rpc("leads/move")]
    public async Task<object> Move(Ctx ctx, LeadMove input, CancellationToken stop)
    {
        if (!Stage.All.Contains(input.Stage)) throw AppError.Invalid("Unknown stage.");
        var lead = await Find(ctx, input.Id);
        var moved = await book.Move(ctx.ProjectId, lead.Id, input.Stage, input.Reason?.Trim() is { Length: > 0 } reason ? reason : null, ctx.UserEmail);
        // Somebody who has answered gets no more follow-ups of the plan.
        if (moved && input.Stage is Stage.Replied or Stage.Interested)
            await db.Database.ExecuteSqlAsync($"update lead_messages set status = 'cancelled' where lead_id = {lead.Id} and direction = 'out' and step is not null and status in ('waiting', 'queued')", stop);
        return new { moved };
    }

    [Rpc("leads/note")]
    public async Task<object> Note(Ctx ctx, LeadNote input)
    {
        var lead = await Find(ctx, input.Id);
        if (input.Text.Trim() is not { Length: > 0 } text) throw AppError.Invalid("Write something first.");
        await book.Event(lead.Id, "note", text, ctx.UserEmail);
        return new { ok = true };
    }

    [Rpc("leads/value")]
    public async Task<object> Value(Ctx ctx, LeadValue input, CancellationToken stop)
    {
        var lead = await Find(ctx, input.Id);
        var value = (decimal?)input.Value;
        var currency = input.Currency?.Trim().ToUpperInvariant() is { Length: > 0 } c ? c : lead.Currency;
        await db.Database.ExecuteSqlAsync($"update leads set value = {value}, currency = {currency}, updated_at = now() where id = {lead.Id}", stop);
        return new { ok = true };
    }

    /// <summary>Every address and number we know for them, their domain too.</summary>
    async Task BlockAll(Ctx ctx, Lead lead)
    {
        await book.Block(ctx.ProjectId, lead, "asked by the team", whole: true);
        foreach (var contact in lead.Contacts)
        {
            if (contact.Kind == "email") await book.Block(ctx.OrganizationId, "email", LeadBook.Email(contact.Value), "asked by the team");
            else if (contact.Kind is "phone" or "whatsapp") await book.Block(ctx.OrganizationId, "phone", LeadBook.Phone(contact.Value, lead.Country), "asked by the team");
        }
    }

    [Rpc("leads/block")]
    public async Task<object> Block(Ctx ctx, LeadId input)
    {
        var lead = await Find(ctx, input.Id);
        await BlockAll(ctx, lead);
        await book.Move(ctx.ProjectId, lead.Id, Stage.Lost, DontContact, ctx.UserEmail);
        await book.Event(lead.Id, "note", "We will not contact them again.", ctx.UserEmail);
        return new { ok = true };
    }

    [Rpc("leads/delete")]
    public async Task<object> Delete(Ctx ctx, LeadDelete input, CancellationToken stop)
    {
        ctx.Require(Permissions.DeleteProject);
        var lead = await Find(ctx, input.Id);
        // The block first: when something fails, the lead is still there and nothing is written to it.
        if (input.NeverAgain) await BlockAll(ctx, lead);
        var like = "%lead=" + lead.Id + "%";
        await db.Database.ExecuteSqlAsync($"delete from autopilot_log where project_id = {ctx.ProjectId} and (ref = {lead.Id} or link like {like})", stop);
        await db.Database.ExecuteSqlAsync($"delete from leads where project_id = {ctx.ProjectId} and id = {lead.Id}", stop);
        return new { ok = true };
    }

    static string? Cut(string? text, int most)
    {
        var t = text?.Trim();
        return string.IsNullOrEmpty(t) ? null : t.Length > most ? t[..most] : t;
    }

    static string? CountryCode(string? text)
    {
        var t = text?.Trim();
        if (string.IsNullOrEmpty(t)) return null;
        if (t.Length == 2 && t.All(char.IsAsciiLetter)) return t.ToUpperInvariant() == "UK" ? "GB" : t.ToUpperInvariant();
        return Countries.GetValueOrDefault(t);
    }
    static readonly Dictionary<string, string> Countries = new(StringComparer.OrdinalIgnoreCase)
    {
        ["Bangladesh"] = "BD", ["India"] = "IN", ["Pakistan"] = "PK", ["Nepal"] = "NP", ["Sri Lanka"] = "LK", ["United States"] = "US", ["USA"] = "US", ["Canada"] = "CA", ["United Kingdom"] = "GB",
        ["United Arab Emirates"] = "AE", ["Saudi Arabia"] = "SA", ["Qatar"] = "QA", ["Malaysia"] = "MY", ["Singapore"] = "SG", ["Australia"] = "AU", ["Germany"] = "DE", ["France"] = "FR", ["Italy"] = "IT", ["Spain"] = "ES",
    };

    static NewLead? Read(LeadRow row, string? country, string source)
    {
        var (name, website, email, phone) = (Cut(row.Name, 200), Cut(row.Website, 300), LeadBook.Email(Cut(row.Email, 260)), Cut(row.Phone, 40));
        if (phone is not null && phone.Count(char.IsDigit) < 6) phone = null;
        if (name is null && website is null && email is null && phone is null) return null;
        var land = CountryCode(row.Country) ?? country;
        var at = DateTime.UtcNow;
        Contact[] contacts = [.. new[] { email is null ? null : new Contact("email", email, "", at), phone is null ? null : new Contact("phone", phone, "", at), website is null ? null : new Contact("website", website, "", at) }.OfType<Contact>()];
        return new(name ?? "", source) { Website = website, Email = email, Phone = phone, Country = land, City = Cut(row.City, 100), Address = Cut(row.Address, 300), Category = Cut(row.Category, 100), Contacts = contacts };
    }

    [Rpc("leads/add")]
    public async Task<object> Add(Ctx ctx, LeadAdd input)
    {
        if (!string.IsNullOrWhiteSpace(input.Lead.Email) && LeadBook.Email(input.Lead.Email) is null) return new { ok = false, message = "That email address doesn't look right.", id = (string?)null };
        if (Read(input.Lead, null, "manual") is not { } lead) return new { ok = false, message = "Give at least a name, a website, an email or a phone number.", id = (string?)null };
        if (await book.Add(ctx.ProjectId, lead) is not { } added) return new { ok = false, message = "They asked not to be contacted, so they were not added.", id = (string?)null };
        if (Cut(input.Lead.Note, 2000) is { } note) await book.Event(added.Lead.Id, "note", note, ctx.UserEmail);
        return new { ok = true, message = added.Created ? "Added." : "This one was already on the list.", id = (string?)added.Lead.Id };
    }

    record Known(string? Domain, string? Email, string? Phone);

    /// <summary>With <c>Preview</c> nothing is saved: it counts what an import would do.</summary>
    [Rpc("leads/import")]
    public async Task<object> Import(Ctx ctx, LeadImport input, CancellationToken stop)
    {
        var known = await db.Database.SqlQuery<Known>($"select domain as \"Domain\", email as \"Email\", phone as \"Phone\" from leads where project_id = {ctx.ProjectId}").ToListAsync(stop);
        var seen = known.SelectMany(k => Keys(k.Domain, k.Email, k.Phone)).ToHashSet();
        var country = CountryCode(input.Country);
        int added = 0, duplicates = 0, blocked = 0, empty = 0;
        var blockedNames = new List<string>();
        foreach (var row in input.Rows)
        {
            stop.ThrowIfCancellationRequested();
            if (row is null || Read(row, country, "import") is not { } lead) { empty++; continue; }
            var (domain, email, phone) = (LeadBook.Domain(lead.Website), lead.Email, LeadBook.Phone(lead.Phone, lead.Country));
            if (await book.Blocked(ctx.OrganizationId, email, domain, phone))
            {
                blocked++;
                if (blockedNames.Count < 10) blockedNames.Add(lead.Name is { Length: > 0 } n ? n : email ?? domain ?? phone ?? "");
                continue;
            }
            var keys = Keys(domain, email, phone).ToList();
            var duplicate = keys.Any(seen.Contains);
            seen.UnionWith(keys);
            if (!input.Preview)
            {
                if (await book.Add(ctx.ProjectId, lead) is not { } result) { blocked++; continue; }
                duplicate = !result.Created;
                if (result.Created && Cut(row.Note, 2000) is { } note) await book.Event(result.Lead.Id, "note", note, ctx.UserEmail);
            }
            if (duplicate) duplicates++; else added++;
        }
        return new { added, duplicates, blocked, empty, blockedNames };
    }

    static IEnumerable<string> Keys(string? domain, string? email, string? phone) =>
        new[] { domain is null ? null : "d:" + domain, email is null ? null : "e:" + email, phone is null ? null : "p:" + phone }.OfType<string>();

    [GeneratedRegex(@"^\s*[=+\-@]")] private static partial Regex Formula();
    // A cell that starts like a formula would run in a spreadsheet, and lead names come from strangers.
    public static string Cell(object? value)
    {
        var text = value is IFormattable f ? f.ToString(null, CultureInfo.InvariantCulture) : value?.ToString() ?? "";
        return $"\"{(Formula().IsMatch(text) ? "'" + text : text).Replace("\"", "\"\"")}\"";
    }

    [Rpc("leads/export")]
    public async Task<object> Export(Ctx ctx, LeadFilter input, CancellationToken stop)
    {
        var (where, values) = Condition(ctx.ProjectId, input);
        var rows = await book.Where($"{where}{Order(input)} limit {MostExported}", values);
        var lines = rows.Select(l => string.Join(',', new object?[]
        {
            l.Name, l.Stage, l.Score, l.Email, PhoneOf(l), l.Website, l.City, l.Country, l.Category, l.Address, l.Value, l.Currency, l.Source, l.SourceUrl, l.CreatedAt.ToString("yyyy-MM-dd"),
        }.Select(Cell)));
        var csv = string.Join("\r\n", new[] { "name,stage,score,email,phone,website,city,country,kind,address,value,currency,source,found at,added" }.Concat(lines));
        return new { csv, count = rows.Count };
    }
}
