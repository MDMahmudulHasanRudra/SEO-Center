using System.ComponentModel.DataAnnotations;
using System.Text.Json.Nodes;
using Hangfire;
using Microsoft.EntityFrameworkCore;
using Seo.Api.Core;
using Seo.Api.Data;
using Seo.Api.Features;
using Seo.Api.Providers;

namespace Seo.Api.Autopilot.Finder;

/// <summary>Keeps enough good leads ready for each website, best first.</summary>
[Service]
public class LeadFinder(SeoDb db, AutopilotState state, LeadBook book, ILeadReader reader, PlacesImport import, NearbyBusinesses names, Cache cache, IBackgroundJobClient jobs, ILogger<LeadFinder> log)
{
    /// <summary>How many unwritten leads with an email and a fair score are kept ready.</summary>
    public const int Ready = 60;
    const int MostPerRun = 60, FairScore = 40;
    // The widest side of an area, in degrees: about 130 km, a large city with what is around it.
    const double Widest = 1.2, Narrowest = 0.03;

    public record AreaInput([Required, MaxLength(150)] string Query);
    public record Status(string State, string Message, int Found, DateTime? LastRunAt);
    record Run(string State, string Message, int Found, DateTime StartedAt, DateTime? LastRunAt);
    record Place(string Id, string Name, string WordsJson, string? Website, string? Email, string? Phone, string SocialsJson, string? Country, string? City, string? Address, string? Licence, string? Dataset);

    [Rpc("finder/kinds")]
    public object Kinds(Ctx ctx) => new { Groups = PlaceKinds.All.GroupBy(k => k.Group).Select(g => new { Label = g.Key, Kinds = g.Select(k => new { k.Id, k.Label }) }) };

    [Rpc("finder/area")]
    public async Task<object> Areas(Ctx ctx, AreaInput input, CancellationToken stop)
    {
        var query = input.Query.Trim();
        try
        {
            var found = await cache.GetOrSet(Cache.Public("finder-area", query.ToLowerInvariant()), TimeSpan.FromDays(30), async () => (await names.Name("limit=5&addressdetails=1&accept-language=en", query)).AsArray());
            var all = found.Select(Read).OfType<Area>().ToList();
            var fits = all.Where(a => a.East - a.West <= Widest && a.North - a.South <= Widest).DistinctBy(a => a.Label).ToList();
            var message = fits.Count > 0 ? "" : all.Count > 0 ? "That is too large. Type a city or a district, such as \"Gulshan, Dhaka\"." : "No place with that name was found. Check the spelling.";
            return new { Ok = fits.Count > 0, Message = message, Areas = fits };
        }
        catch (AppError e) { return new { Ok = false, e.Message, Areas = new List<Area>() }; }
    }

    static Area? Read(JsonNode? place)
    {
        var box = place?["boundingbox"].List().Select(v => double.TryParse(v.Text(), System.Globalization.CultureInfo.InvariantCulture, out var n) ? n : double.NaN).ToArray();
        if (box is not [var south, var north, var west, var east] || box.Any(double.IsNaN)) return null;
        var parts = (place!["display_name"].Text() ?? "").Split(", ");
        var label = parts.Length > 1 ? $"{parts[0]}, {parts[^1]}" : parts[0];
        // A single point or street is widened to the neighbourhood around it.
        var (x, y) = (Math.Max(0, Narrowest - (east - west)) / 2, Math.Max(0, Narrowest - (north - south)) / 2);
        return label == "" ? null : new(label, place["address"]?["country_code"].Text()?.ToUpperInvariant() ?? "", west - x, south - y, east + x, north + y);
    }

    [Rpc("finder/status")]
    public async Task<Status> State(Ctx ctx, CancellationToken stop) => await Current(ctx.ProjectId) is not { } run
        ? new("idle", "No businesses have been looked for yet.", 0, null)
        : Working(run) || run.State != "working" ? new(run.State, run.Message, run.Found, run.LastRunAt)
        : new("failed", "The search stopped before it finished. Start it again.", run.Found, run.LastRunAt);

    /// <summary>Also works before the autopilot is switched on, so setup can show real leads. Sends nothing.</summary>
    [Rpc("finder/run")]
    public async Task<Status> Start(Ctx ctx, CancellationToken stop)
    {
        var row = await state.Read(ctx.ProjectId);
        if (row.PausedAt is not null) return new("idle", "The autopilot is paused. Press resume, then look again.", 0, null);
        if (row.Profile.Kinds.Length == 0 || row.Profile.Areas.Length == 0) return new("idle", "First choose what kind of businesses you want and where.", 0, null);
        if (await Current(ctx.ProjectId) is { } run && Working(run)) return new(run.State, run.Message, run.Found, run.LastRunAt);
        await Set(ctx.ProjectId, "working", "Starting to look for businesses.", 0);
        jobs.Enqueue<LeadFinder>(f => f.RunNow(ctx.ProjectId));
        return await State(ctx, stop);
    }

    [AutomaticRetry(Attempts = 0)]
    public async Task RunNow(string projectId)
    {
        if (await db.Projects.AsNoTracking().FirstOrDefaultAsync(p => p.Id == projectId && p.ArchivedAt == null) is not { } project) return;
        CostScope.Current = AutopilotState.Scope(project);
        try { await Find(projectId, switchedOn: false); }
        catch (Exception e) { await Failed(projectId, e); }
    }

    [Every("17 * * * *"), AutomaticRetry(Attempts = 0), DisableConcurrentExecution(10)]
    public async Task Hourly()
    {
        foreach (var project in await state.Projects(Half.Customers))
        {
            CostScope.Current = AutopilotState.Scope(project);
            try { await Find(project.Id, switchedOn: true); }
            catch (Exception e) { await Failed(project.Id, e); }
        }
    }

    Task Failed(string projectId, Exception e)
    {
        log.LogError(e, "Looking for leads failed");
        return Set(projectId, "failed", "Looking for businesses failed. It will be tried again.", 0);
    }

    /// <summary>The pause button wins; a scheduled run also stops when the half is switched off.</summary>
    async Task<bool> MayGo(string projectId, bool switchedOn) => switchedOn ? await state.Runs(projectId, Half.Customers) : (await state.Read(projectId)).PausedAt is null;

    public async Task Find(string projectId, bool switchedOn, CancellationToken stop = default)
    {
        if (!await MayGo(projectId, switchedOn)) { await Stopped(projectId, 0); return; }
        var profile = (await state.Read(projectId)).Profile;
        var link = $"/p/{projectId}/autopilot";
        if (profile.Kinds.Length == 0 || profile.Areas.Length == 0)
        {
            await state.Need(projectId, Half.Customers, "finder-setup", "Say what kind of businesses you want and where, so the autopilot can look for them.", link);
            await Set(projectId, "failed", "First choose what kind of businesses you want and where.", 0);
            return;
        }
        await state.Answered(projectId, "finder-setup");

        // Leads that came another way (by hand, a file, a form) get read and scored too.
        var unread = await db.Database.SqlQuery<string>($"select id as \"Value\" from leads where project_id = {projectId} and checked_at is null and stage = 'new' order by created_at limit 20").ToListAsync(stop);
        foreach (var id in unread)
        {
            if (!await MayGo(projectId, switchedOn)) { await Stopped(projectId, 0); return; }
            await Refresh(projectId, id, stop);
        }

        var ready = await ReadyCount(projectId);
        var (added, mailable, tried) = (0, 0, 0);
        string? trouble = null;
        foreach (var area in profile.Areas)
        {
            if (ready >= Ready || tried >= MostPerRun) break;
            if (!await import.Covered(area)) await Set(projectId, "working", $"Getting the list of businesses in {area.Label}. The first time takes a few minutes.", added);
            var result = await import.Ensure(area, stop);
            if (result.ToolMissing) await state.Need(projectId, Half.Customers, "places-tool", PlacesTool.Missing, link);
            else if (result.State == "ready") await state.Answered(projectId, "places-tool");
            // An older copy of the area is still good to read from.
            if (result.State != "ready") trouble = result.Message;

            var words = PlaceKinds.WordsOf(profile.Kinds);
            var places = await db.Database.SqlQuery<Place>($"""
                select p.id as "Id", p.name as "Name", array_to_json(p.words)::text as "WordsJson", p.website as "Website", p.email as "Email", p.phone as "Phone", p.socials::text as "SocialsJson",
                  p.country as "Country", p.city as "City", p.address as "Address", p.licence as "Licence", p.dataset as "Dataset"
                from places p where p.lon between {area.West} and {area.East} and p.lat between {area.South} and {area.North} and p.words && {words}
                  and (p.email is not null or p.website is not null) and not exists (select 1 from finder_seen s where s.project_id = {projectId} and s.place_id = p.id)
                order by (p.email is not null) desc, p.confidence desc, p.id limit {MostPerRun}
                """).ToListAsync(stop);
            foreach (var place in places)
            {
                if (ready >= Ready || tried >= MostPerRun) break;
                if (!await MayGo(projectId, switchedOn)) { await Stopped(projectId, added); return; }
                // Claimed first: two runs at once never add the same business twice.
                if (await db.Database.ExecuteSqlAsync($"insert into finder_seen (project_id, place_id) values ({projectId}, {place.Id}) on conflict do nothing", stop) == 0) continue;
                tried++;
                if (await Add(projectId, profile, area, place) is not { Created: true } made) continue;
                added++;
                var lead = await Refresh(projectId, made.Lead.Id, stop) ?? await book.Find(projectId, made.Lead.Id) ?? made.Lead;
                if (lead.Email is not null) { mailable++; if (lead.Score >= FairScore) ready++; }
                await Set(projectId, "working", $"Reading their websites. Found {added} so far.", added);
            }
        }

        var where = string.Join(" and ", profile.Areas.Take(3).Select(a => a.Label.Split(',')[0]));
        var what = profile.Kinds.Length == 1 && PlaceKinds.Find(profile.Kinds[0]) is { } only ? only.Label.ToLowerInvariant() : "businesses";
        if (added > 0) await state.Log(projectId, Half.Customers, "found", $"Found {added} {what} in {where}, {mailable} with an email address", $"/p/{projectId}/customers");
        if (trouble is not null && added == 0) await Set(projectId, "failed", trouble, 0);
        else await Set(projectId, "ready", added > 0 ? $"Found {added} {what} in {where}, {mailable} with an email address."
            : ready >= Ready ? "Enough businesses are waiting to be written to." : $"No new {what} in {where}. Add another kind or area to find more.", added);
    }

    Task Stopped(string projectId, int found) => db.Database.ExecuteSqlAsync($"update finder_runs set state = 'ready', message = 'Stopped because the autopilot is paused or switched off.', found = {found}, last_run_at = now() where project_id = {projectId} and state = 'working'");

    Task<int> ReadyCount(string projectId) => db.Database.SqlQuery<int>($"select count(*)::int as \"Value\" from leads where project_id = {projectId} and stage = 'new' and email is not null and coalesce(score, 0) >= {FairScore}").SingleAsync();

    /// <summary>One website that cannot be read must not stop the rest.</summary>
    async Task<Lead?> Refresh(string projectId, string leadId, CancellationToken stop)
    {
        try { return await reader.Refresh(projectId, leadId, stop); }
        catch (Exception e) when (!stop.IsCancellationRequested)
        {
            log.LogWarning(e, "Reading a lead's website failed");
            await db.Database.ExecuteSqlAsync($"update leads set checked_at = now() where id = {leadId}");
            return null;
        }
    }

    async Task<(Lead Lead, bool Created)?> Add(string projectId, Profile profile, Area area, Place place)
    {
        const string source = "https://overturemaps.org";
        var now = DateTime.UtcNow;
        var contacts = new List<Contact>();
        if (LeadBook.Email(place.Email) is { } email) contacts.Add(new("email", email, source, now, LeadBook.KindOf(email, place.Name, LeadBook.Domain(place.Website))));
        var country = place.Country ?? area.Country;
        if (LeadBook.Phone(place.Phone, country) is { } phone) contacts.Add(new("phone", phone, source, now));
        foreach (var social in Json.Read<string[]>(place.SocialsJson) ?? [])
            if (Uri.TryCreate(social, UriKind.Absolute, out var u) && u.Scheme is "http" or "https")
                contacts.Add(new(u.Host.Contains("facebook") ? "facebook" : u.Host.Contains("instagram") ? "instagram" : u.Host.Contains("linkedin") ? "linkedin" : "other", social, source, now));
        try
        {
            return await book.Add(projectId, new NewLead(place.Name, "places")
            {
                SourceUrl = source, Licence = string.Join(", ", new[] { place.Licence, place.Dataset }.Where(t => !string.IsNullOrEmpty(t))), ExternalId = "overture:" + place.Id,
                Website = place.Website, Email = place.Email, Phone = place.Phone, Country = country, City = place.City ?? area.Label.Split(',')[0], Address = place.Address,
                Category = PlaceKinds.Of(Json.Read<string[]>(place.WordsJson) ?? [], profile.Kinds)?.Label, Contacts = [.. contacts],
            });
        }
        catch (AppError) { return null; }
    }

    async Task<Run?> Current(string projectId) => (await db.Database.SqlQuery<Run>($"""
        select state as "State", message as "Message", found as "Found", started_at as "StartedAt", last_run_at as "LastRunAt" from finder_runs where project_id = {projectId}
        """).ToListAsync()).FirstOrDefault();

    // A job that stopped writing for a while died with the server.
    static bool Working(Run run) => run.State == "working" && DateTime.UtcNow - run.StartedAt < TimeSpan.FromMinutes(20);

    /// <summary>While working, started_at is the last sign of life.</summary>
    Task Set(string projectId, string status, string message, int found) => db.Database.ExecuteSqlAsync($"""
        insert into finder_runs (project_id, state, message, found, last_run_at) values ({projectId}, {status}, {message}, {found}, case when {status} = 'working' then null else now() end)
        on conflict (project_id) do update set state = excluded.state, message = excluded.message, found = excluded.found, started_at = now(), last_run_at = coalesce(excluded.last_run_at, finder_runs.last_run_at)
        """);
}
