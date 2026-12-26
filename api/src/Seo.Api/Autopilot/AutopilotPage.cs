using System.ComponentModel.DataAnnotations;
using Microsoft.EntityFrameworkCore;
using Seo.Api.Auth;
using Seo.Api.Core;
using Seo.Api.Data;
using Seo.Api.Features;
using Seo.Api.Providers;

namespace Seo.Api.Autopilot;

// Owned by the package "overview".

/// <summary>What the autopilot got done in a stretch of time, for its page and for Monday's report.</summary>
[Service]
public class AutopilotNumbers(SeoDb db)
{
    public record Week(int Found, int Written, int Answered, int Interested, int Won, int Pages, int Articles);

    public Task<Week> Count(string projectId, DateTime from, DateTime to) => db.Database.SqlQuery<Week>($"""
        select
          (select count(*) from leads where project_id = {projectId} and created_at >= {from} and created_at < {to})::int as "Found",
          (select count(distinct lead_id) from lead_messages where project_id = {projectId} and direction = 'out' and step = 1 and status = 'sent' and sent_at >= {from} and sent_at < {to})::int as "Written",
          (select count(distinct lead_id) from lead_messages where project_id = {projectId} and direction = 'in' and coalesce(label, '') <> 'out-of-office' and created_at >= {from} and created_at < {to})::int as "Answered",
          (select count(distinct e.lead_id) from lead_events e join leads l on l.id = e.lead_id where l.project_id = {projectId} and e.kind = 'stage' and e.text like '%→ interested%' and e.at >= {from} and e.at < {to})::int as "Interested",
          (select count(distinct e.lead_id) from lead_events e join leads l on l.id = e.lead_id where l.project_id = {projectId} and e.kind = 'stage' and e.text like '%→ won%' and e.at >= {from} and e.at < {to})::int as "Won",
          (select count(*) from site_changes where project_id = {projectId} and recipe <> 'article' and status = 'applied' and applied_at >= {from} and applied_at < {to})::int as "Pages",
          (select count(*) from site_changes where project_id = {projectId} and recipe = 'article' and status = 'applied' and applied_at >= {from} and applied_at < {to})::int as "Articles"
        """).SingleAsync();

    /// <summary>Two lines for the Monday report. Nothing for a website where the autopilot was never switched on.</summary>
    public async Task<string[]> WeekLines(string projectId, DateTime until)
    {
        if (!await db.Database.SqlQuery<bool>($"select exists (select 1 from autopilot where project_id = {projectId} and (customers_on or seo_on)) as \"Value\"").SingleAsync()) return [];
        var w = await Count(projectId, until.AddDays(-7), until);
        return
        [
            $"Autopilot found {w.Found} businesses and wrote to {w.Written}; {w.Answered} answered and {w.Interested} were interested.",
            $"On your website it improved {w.Pages} {(w.Pages == 1 ? "page" : "pages")} and added {w.Articles} {(w.Articles == 1 ? "article" : "articles")}.",
        ];
    }
}

/// <summary>The autopilot page and its setup.</summary>
public class AutopilotPage(SeoDb db, AutopilotState state, AutopilotNumbers numbers, IMailbox mailbox, ISiteWriter website, IHandover handover, OpenRouter ai, SearchConsole console, ILogger<AutopilotPage> log)
{
    public record AreaInput([Required, StringLength(120)] string Label, [StringLength(2)] string? Country, [Range(-180, 180)] double West, [Range(-90, 90)] double South, [Range(-180, 180)] double East, [Range(-90, 90)] double North);
    public record GoalInput([Required, RegularExpression("reply|whatsapp|chithii|call|link")] string Kind, [StringLength(500)] string? Value = null);
    public record SenderInput([StringLength(100)] string? Name = null, [StringLength(120)] string? Business = null, [StringLength(300)] string? PostalAddress = null, [StringLength(40)] string? Phone = null);
    public record ProfileInput([StringLength(120)] string? Business = null, [StringLength(600)] string? Sells = null, [StringLength(600)] string? IdealCustomer = null, [StringLength(200)] string? Offer = null,
        [MaxLength(60)] string[]? Kinds = null, [MaxLength(10)] AreaInput[]? Areas = null, GoalInput? Goal = null, SenderInput? Sender = null, [RegularExpression("en|bn")] string? Language = null,
        [MaxLength(20)] string[]? Facts = null, [StringLength(600)] string? Never = null, [StringLength(60)] string? TimeZone = null, [Range(1, 50)] int? MostNewPerDay = null, [Range(1, 2)] int? MostArticlesPerWeek = null);
    public record SaveInput([Required] ProfileInput Profile);
    public record StartInput(bool Customers = false, bool Seo = false, bool AskCustomers = true, bool AskSeo = true, bool AskArticles = true, bool SamplesRead = false);
    public record SwitchInput(bool? CustomersOn = null, bool? SeoOn = null, bool? AskCustomers = null, bool? AskSeo = null, bool? AskArticles = null);
    public record FeedInput([RegularExpression("customers|seo|system")] string? Half = null, long? Before = null);
    public record Empty;

    public record Need(long Id, string Half, string Text, string? Link, DateTime At);
    public record Item(long Id, DateTime At, string Half, string Kind, string Text, string? Link, bool Needs, bool Done);
    /// <param name="Connect">The integration whose connect dialog fixes it.</param>
    /// <param name="To">Otherwise the page that does: setup, website, google or alerts.</param>
    public record Gap(string Title, string Text, string? Connect = null, string? To = null);

    [Rpc("autopilot/get")]
    public async Task<object> Get(Ctx ctx, Empty _, CancellationToken stop)
    {
        var id = ctx.ProjectId;
        var row = await state.Read(id);
        var profile = row.Profile;
        var on = row.CustomersOn || row.SeoOn;
        var needs = await db.Database.SqlQuery<Need>($"""
            select id as "Id", half as "Half", text as "Text", link as "Link", at as "At" from autopilot_log where project_id = {id} and needs and answered_at is null order by id desc limit 20
            """).ToListAsync(stop);
        var now = DateTime.UtcNow;
        var week = await numbers.Count(id, now.AddDays(-7), now.AddMinutes(1));
        var last = await numbers.Count(id, now.AddDays(-14), now.AddDays(-7));

        var mail = await mailbox.Status(stop);
        var site = await website.Kind(id);
        var google = await console.Connection(id) is not null;
        var chithii = await handover.Connected(id);
        var alerts = await db.Database.SqlQuery<bool>($"select exists (select 1 from alert_routes where project_id = {id}) as \"Value\"").SingleAsync(stop);
        var (waiting, queued, changes) = await Waiting(id, stop);

        var missing = new List<Gap>();
        if (Incomplete(profile) is { Length: > 0 } gaps) missing.Add(new("Finish the setup", $"Still needed to write to people: {string.Join(", ", gaps)}.", To: "setup"));
        if (!mail.Connected) missing.Add(new("Connect your mailbox", "Messages go out from your own address, and answers are read there.", "mailbox"));
        else if (!mail.MayWriteFirst) missing.Add(new("This mailbox can't write first", mail.WhyNot ?? "It can only answer.", "mailbox"));
        else if (!mail.DnsOk && mail.DnsProblem is { } dns) missing.Add(new("Your email domain needs a setting", dns, "mailbox"));
        if (!ai.Configured) missing.Add(new("Connect an AI helper", "It writes better messages and articles, and answers simple questions.", "ai"));
        if (site is null) missing.Add(new("Connect your website", "So pages can be improved for you. Without it you only get the text to paste.", To: "website"));
        if (!google) missing.Add(new("Connect Google Search Console", "Shows which searches bring people, so the right pages get improved.", To: "google"));
        if (!alerts) missing.Add(new("Choose where alerts go", "So you hear when something waits for you.", To: "alerts"));
        if (!chithii && profile.Goal.Kind == "chithii") missing.Add(new("Connect Chithii", "Interested people can't go on to your chat until then.", "chithii"));

        var next = new List<string>();
        if (row.PausedAt is not null) next.Add("Nothing, until you start it again.");
        else
        {
            if (row.CustomersOn)
            {
                next.Add("Looks for new businesses every hour.");
                next.Add(!mail.Connected || !mail.MayWriteFirst ? "Writing waits for a mailbox that may write first."
                    : row.AskCustomers ? "Prepares messages and waits for your yes." : "Writes to new people between 9 and 5, their time.");
                if (queued > 0) next.Add($"{queued} {(queued == 1 ? "message is" : "messages are")} planned to go out.");
                if (mail.Connected) next.Add("Reads answers every 5 minutes.");
            }
            if (row.SeoOn)
            {
                next.Add("Looks for pages to improve every day.");
                next.Add($"Writes at most {profile.MostArticlesPerWeek} {(profile.MostArticlesPerWeek == 1 ? "article" : "articles")} a week.");
            }
            if (!on) next.Add("Nothing yet. Finish the setup and press Start.");
        }

        return new
        {
            State = row.PausedAt is not null ? "paused" : on ? "working" : "off",
            row.PausedAt,
            row.PauseReason,
            PausedBy = row.PausedBy == "autopilot" ? null : row.PausedBy,
            row.CustomersOn,
            row.SeoOn,
            row.AskCustomers,
            row.AskSeo,
            row.AskArticles,
            row.ApprovedAt,
            Profile = profile,
            CanManage = Permissions.Can(ctx.Role, Permissions.ManageIntegrations),
            Needs = needs,
            WaitingMessages = waiting,
            WaitingChanges = changes,
            Week = week,
            LastWeek = last,
            Next = next,
            Missing = missing,
            Connections = new { Mailbox = mail.Connected, Ai = ai.Configured, Website = site is not null, Google = google, Alerts = alerts, Chithii = chithii },
        };
    }

    async Task<(int Messages, int Queued, int Changes)> Waiting(string id, CancellationToken stop)
    {
        var row = await db.Database.SqlQuery<Counts>($"""
            select (select count(*) from lead_messages where project_id = {id} and status = 'waiting')::int as "Messages",
              (select count(*) from lead_messages where project_id = {id} and status = 'queued')::int as "Queued",
              (select count(*) from site_changes where project_id = {id} and status in ('waiting', 'byhand'))::int as "Changes"
            """).SingleAsync(stop);
        return (row.Messages, row.Queued, row.Changes);
    }
    record Counts(int Messages, int Queued, int Changes);

    /// <summary>Kept apart from get: it asks Google, which the page need not do every few seconds.</summary>
    [Rpc("autopilot/clicks")]
    public async Task<object> Clicks(Ctx ctx, Empty _, CancellationToken stop)
    {
        try
        {
            var site = await console.Open(ctx.ProjectId);
            var week = SearchConsole.Range("last_7_days");
            var before = SearchConsole.Before(week.Start, week.End);
            async Task<double> Sum((string Start, string End) days) => SearchPerformance.Sum(await console.Query(site, new(days.Start, days.End, ["date"]))).Clicks;
            return new { Connected = true, Now = (int)await Sum(week), Before = (int)await Sum(before) };
        }
        catch (Exception e) when (e is AppError or HttpRequestException or OperationCanceledException && !stop.IsCancellationRequested)
        {
            log.LogInformation("Clicks for the autopilot page: {Problem}", e.Message);
            return new { Connected = false, Now = 0, Before = 0 };
        }
    }

    [Rpc("autopilot/feed")]
    public async Task<object> Feed(Ctx ctx, FeedInput input, CancellationToken stop)
    {
        var (id, half, before) = (ctx.ProjectId, input.Half, input.Before ?? long.MaxValue);
        var items = await db.Database.SqlQuery<Item>($"""
            select id as "Id", at as "At", half as "Half", kind as "Kind", text as "Text", link as "Link", needs as "Needs", answered_at is not null as "Done"
            from autopilot_log where project_id = {id} and id < {before} and ({half}::text is null or half = {half}) order by id desc limit 31
            """).ToListAsync(stop);
        return new { Items = items.Take(30), More = items.Count > 30 };
    }

    [Rpc("autopilot/save")]
    public async Task<object> Save(Ctx ctx, SaveInput input, CancellationToken stop)
    {
        ctx.Require(Permissions.ManageIntegrations);
        var old = (await state.Read(ctx.ProjectId)).Profile;
        var (p, problem) = Merge(old, input.Profile);
        if (problem is not null) return new { Ok = false, Message = problem };
        await state.SaveProfile(ctx.ProjectId, p);
        return new { Ok = true, Message = "Saved." };
    }

    /// <summary>What was sent replaces what was kept; a part left out stays. Returns a sentence when a value makes no sense.</summary>
    public static (Profile, string?) Merge(Profile old, ProfileInput input)
    {
        static string T(string? value, string kept) => value is null ? kept : value.Trim();
        static string[] List(string[]? values, string[] kept, int most) => values is null ? kept : values.Select(v => v.Trim()).Where(v => v.Length > 0).Select(v => v.Length > most ? v[..most] : v).Distinct().ToArray();
        var goal = input.Goal is null ? old.Goal : new Goal(input.Goal.Kind, string.IsNullOrWhiteSpace(input.Goal.Value) ? null : input.Goal.Value.Trim());
        if (goal.Value is { } value)
        {
            if (goal.Kind is "whatsapp" or "call" && (value.Count(char.IsDigit) is < 8 or > 15 || value.Any(c => !char.IsDigit(c) && !"+ -()".Contains(c))))
                return (old, "That doesn't look like a phone number. Write it with the country code, such as +880 1712 345678.");
            if (goal.Kind == "link" && !(Uri.TryCreate(value, UriKind.Absolute, out var url) && url.Scheme is "http" or "https"))
                return (old, "The page address must start with https://");
        }
        var zone = T(input.TimeZone, old.TimeZone);
        if (zone != old.TimeZone && !TimeZoneInfo.TryFindSystemTimeZoneById(zone, out _)) return (old, "That time zone isn't known.");
        var areas = input.Areas is null ? old.Areas : input.Areas.Select(a => new Area(a.Label.Trim(), a.Country?.ToUpperInvariant() ?? "", a.West, a.South, a.East, a.North)).ToArray();
        if (areas.Any(a => a.West >= a.East || a.South >= a.North)) return (old, "One of the places isn't a proper area. Search for it again.");
        var sender = input.Sender is null ? old.Sender : new Sender(T(input.Sender.Name, old.Sender.Name), T(input.Sender.Business, old.Sender.Business), T(input.Sender.PostalAddress, old.Sender.PostalAddress),
            input.Sender.Phone is null ? old.Sender.Phone : input.Sender.Phone.Trim());
        return (old with
        {
            Business = T(input.Business, old.Business), Sells = T(input.Sells, old.Sells), IdealCustomer = T(input.IdealCustomer, old.IdealCustomer), Offer = T(input.Offer, old.Offer),
            Kinds = List(input.Kinds, old.Kinds, 60), Areas = areas, Goal = goal, Sender = sender, Language = input.Language ?? old.Language, Facts = List(input.Facts, old.Facts, 300),
            Never = T(input.Never, old.Never), TimeZone = zone, MostNewPerDay = input.MostNewPerDay ?? old.MostNewPerDay, MostArticlesPerWeek = input.MostArticlesPerWeek ?? old.MostArticlesPerWeek,
        }, null);
    }

    /// <summary>What is still missing before anybody may be written to, in words.</summary>
    public static string[] Incomplete(Profile p)
    {
        var gaps = new List<string>();
        if (p.Sells == "") gaps.Add("what you sell");
        if (p.Kinds.Length == 0) gaps.Add("who buys it");
        if (p.Areas.Length == 0) gaps.Add("where they are");
        if (p.Sender.Name == "") gaps.Add("your name");
        if (p.Sender.Business == "") gaps.Add("your business name");
        if (p.Sender.PostalAddress == "") gaps.Add("your postal address");
        if (p.Goal.Kind is "whatsapp" or "call" or "link" && p.Goal.Value is null) gaps.Add(p.Goal.Kind == "link" ? "the page interested people go to" : "your phone number for interested people");
        return [.. gaps];
    }

    [Rpc("autopilot/start")]
    public async Task<object> Start(Ctx ctx, StartInput input, CancellationToken stop)
    {
        ctx.Require(Permissions.ManageIntegrations);
        var id = ctx.ProjectId;
        var row = await state.Read(id);
        if (!input.Customers && !input.Seo) return No("Choose at least one: finding customers, or improving your website.");
        if (input.Customers && Incomplete(row.Profile) is { Length: > 0 } gaps) return No($"Still needed before writing to people: {string.Join(", ", gaps)}.");
        if (input.Customers && row.ApprovedAt is null && !input.SamplesRead) return No("Read the sample messages first, then press Start.");
        if (input.Seo && string.IsNullOrEmpty(ctx.Project.Domain)) return No("Add your website's address to the project first.");

        var first = !await db.Database.SqlQuery<bool>($"select exists (select 1 from autopilot_log where project_id = {id} and kind = 'started') as \"Value\"").SingleAsync(stop);
        var approve = input.Customers && input.SamplesRead;
        await state.SaveProfile(id, row.Profile);
        // Pause is not lifted here: only its own button does that.
        await db.Database.ExecuteSqlAsync($"""
            update autopilot set customers_on = {input.Customers}, seo_on = {input.Seo}, ask_customers = {input.AskCustomers}, ask_seo = {input.AskSeo}, ask_articles = {input.AskArticles},
              approved_at = case when {approve} then coalesce(approved_at, now()) else approved_at end, approved_by = case when {approve} then coalesce(approved_by, {ctx.UserEmail}) else approved_by end, updated_at = now()
            where project_id = {id}
            """, stop);
        if (first) await db.Database.ExecuteSqlAsync($"update alert_routes set kinds = kinds || ',autopilot' where project_id = {id} and not ('autopilot' = any(string_to_array(kinds, ',')))", stop);
        await state.Log(id, Half.System, "started", input.Customers && input.Seo ? "Started finding customers and improving your website." : input.Customers ? "Started finding customers." : "Started improving your website.");
        return new { Ok = true, Message = row.PausedAt is null ? "Started. You can watch it work here." : "Saved. It is still paused: press Start again on the autopilot page." };
    }

    static object No(string message) => new { Ok = false, Message = message };

    [Rpc("autopilot/switch")]
    public async Task<object> Switch(Ctx ctx, SwitchInput input, CancellationToken stop)
    {
        ctx.Require(Permissions.ManageIntegrations);
        var id = ctx.ProjectId;
        var row = await state.Read(id);
        if (input.CustomersOn == true && !row.CustomersOn)
        {
            if (row.ApprovedAt is null) return No("Read the sample messages in the setup first.");
            if (Incomplete(row.Profile) is { Length: > 0 } gaps) return No($"Still needed before writing to people: {string.Join(", ", gaps)}.");
        }
        if (input.SeoOn == true && string.IsNullOrEmpty(ctx.Project.Domain)) return No("Add your website's address to the project first.");
        await state.SaveProfile(id, row.Profile);
        await db.Database.ExecuteSqlAsync($"""
            update autopilot set customers_on = coalesce({input.CustomersOn}::boolean, customers_on), seo_on = coalesce({input.SeoOn}::boolean, seo_on), ask_customers = coalesce({input.AskCustomers}::boolean, ask_customers),
              ask_seo = coalesce({input.AskSeo}::boolean, ask_seo), ask_articles = coalesce({input.AskArticles}::boolean, ask_articles), updated_at = now() where project_id = {id}
            """, stop);
        return new { Ok = true, Message = "Saved." };
    }

    // Pause and resume need no extra right: whoever can open the project may stop it.
    [Rpc("autopilot/pause")]
    public async Task<object> Pause(Ctx ctx, Empty _, CancellationToken stop)
    {
        // A row first, so pausing before the first start holds too.
        await state.SaveProfile(ctx.ProjectId, (await state.Read(ctx.ProjectId)).Profile);
        await state.Pause(ctx.ProjectId, $"Paused by {ctx.UserEmail}", ctx.UserEmail);
        return new { Ok = true, Message = "Paused. Nothing is sent or changed until you start it again." };
    }

    [Rpc("autopilot/resume")]
    public async Task<object> Resume(Ctx ctx, Empty _, CancellationToken stop)
    {
        var id = ctx.ProjectId;
        if (await db.Database.ExecuteSqlAsync($"update autopilot set paused_at = null, paused_by = null, pause_reason = null, updated_at = now() where project_id = {id} and paused_at is not null", stop) > 0)
        {
            await state.Answered(id, "paused");
            await state.Log(id, Half.System, "resumed", "The autopilot was started again.");
        }
        return new { Ok = true, Message = "Working again." };
    }
}
