using System.ComponentModel.DataAnnotations;
using System.Globalization;
using System.Text.RegularExpressions;
using Hangfire;
using Microsoft.EntityFrameworkCore;
using Seo.Api.Core;
using Seo.Api.Data;
using Seo.Api.Data.Entities;
using Seo.Api.Jobs;
using Seo.Api.Providers;

namespace Seo.Api.Features;

public class AiVisibilityError(string reason, string message, string? runId = null) : AppError("AI_VISIBILITY_ERROR", message)
{
    public string Reason { get; } = reason;
    public string? RunId { get; } = runId;
}

/// <summary>What gets tracked across AI products: the prompts, engines, market, schedule, cost and starting a check.</summary>
public class AiVisibility(SeoDb db, DataForSeo api, IBackgroundJobClient jobs)
{
    public const string DefaultTopic = "General";
    public const int PromptLimit = 300, TopicLimit = 30;
    /// <summary>A run with no end by then was lost.</summary>
    static readonly TimeSpan Stuck = TimeSpan.FromHours(6);

    public record Brand(string Name, string Domain, bool Own);
    public record PromptEdit([Required, StringLength(2000)] string Text, string? Id = null, [StringLength(100)] string? Topic = null, bool? Paused = null);
    public record Patch([MinLength(1), MaxLength(6)] string[]? Engines = null, int? LocationCode = null, string? LanguageCode = null, [MaxLength(PromptLimit)] PromptEdit[]? Prompts = null, [MaxLength(PromptLimit)] string[]? ArchivePromptIds = null);
    public record EstimateInput([RegularExpression("daily|weekly|monthly")] string? ScheduleInterval = null, Patch? Patch = null, [MinLength(1), MaxLength(PromptLimit)] string[]? PromptIds = null);
    public record ScheduleInput(bool Enabled, [Range(0, 1e9)] double? MaxBaselineCostUsd = null, [RegularExpression("daily|weekly|monthly")] string? ScheduleInterval = null, ScheduleTime? ScheduleTime = null);
    public record RunInput([Range(0.0000001, 100)] double MaxCostUsd, [MinLength(1), MaxLength(PromptLimit)] string[]? PromptIds = null);
    public record RunIdInput([Required] string RunId);
    public record Notice(string Title, string Detail);
    public record Run(string Id, Notice? FailureNotice, string Status, string Trigger, int Expected, int Completed, int Failed, int Pending, string CreatedAt, string? CompletedAt, int PollAfterSeconds);
    public record PromptView(string Id, string Text, string Topic, bool Paused, bool Archived, bool Branded, bool HasResults);
    public record TrackerView(string Id, string ProjectId, bool Enabled, int LocationCode, string LanguageCode, string ScheduleInterval, string? NextCheckAt, string? LastSkipReason, string CreatedAt);
    public record Capability(string Engine, string Label, int[] UnsupportedLocationCodes, int MaxPromptLength, string Note, bool ModelApi);
    public record State(bool Configured, TrackerView? Tracker, string[] Topics, PromptView[] Prompts, List<Brand> Brands, string[] Engines, Capability[] Capabilities, Run[] RecentRuns, bool ProviderConfigured);
    public record Saved(State State, int Created, int Updated, int Skipped);

    /// <summary>A tracker with all its prompts.</summary>
    public record Config(AiTracker Tracker, List<AiPrompt> Prompts)
    {
        public List<AiPrompt> Active => Prompts.Where(p => !p.Paused && !p.Archived).ToList();
        public string[] Topics => Prompts.Where(p => !p.Archived).Select(p => p.Topic).Distinct().Order(StringComparer.CurrentCultureIgnoreCase).ToArray();
        public string[] Engines => EnginesOf(Tracker);
        public (List<AiPrompt> Prompts, string[] Engines) Chosen(string[]? ids)
        {
            var active = Active;
            if (ids?.Any(id => active.All(p => p.Id != id)) == true) throw new AiVisibilityError("INVALID_PROMPT_SELECTION", "Choose active prompt IDs from this tracker. Archived or paused prompts cannot be checked.");
            return (ids is null ? active : active.Where(p => ids.Contains(p.Id)).ToList(), Engines);
        }
    }

    public static string[] EnginesOf(AiTracker t) => new[] { (t.Chatgpt, "chatgpt"), (t.Gemini, "gemini"), (t.GoogleAiOverview, "google_ai_overview"), (t.GoogleAiMode, "google_ai_mode"), (t.Claude, "claude"), (t.Perplexity, "perplexity") }.Where(x => x.Item1).Select(x => x.Item2).ToArray();
    static void SetEngines(AiTracker t, string[] on)
    {
        if (on.Except(AiEngines.All).Any()) throw AppError.Invalid("Unknown AI engine");
        (t.Chatgpt, t.Gemini, t.GoogleAiOverview, t.GoogleAiMode, t.Claude, t.Perplexity) = (on.Contains("chatgpt"), on.Contains("gemini"), on.Contains("google_ai_overview"), on.Contains("google_ai_mode"), on.Contains("claude"), on.Contains("perplexity"));
    }

    // ---- brands ----

    public static bool IsDefaultName(string name) => name.Trim().Equals("default", StringComparison.OrdinalIgnoreCase);
    public static string OwnName(Project p) => string.IsNullOrEmpty(p.BrandName) ? p.Name : p.BrandName;
    public static string Label(string name, string domain, bool own) => own && IsDefaultName(name) ? domain : name;

    public static List<Brand> BrandsOf(Project project, IEnumerable<ProjectCompetitor> competitors) => string.IsNullOrEmpty(project.Domain) ? [] :
        [new(OwnName(project), project.Domain, true), .. competitors.Where(c => c.Domain != project.Domain).DistinctBy(c => c.Domain).Select(c => new Brand(string.IsNullOrEmpty(c.Name) ? c.Domain : c.Name, c.Domain, false))];

    /// <summary>How an answer may write a brand: its name, its domain and, for a name that is the domain, the part before the ending.</summary>
    public static string[] NamesOf(Brand brand)
    {
        var name = Label(brand.Name, brand.Domain, brand.Own);
        return Targets.Stem(name) is { } stem && stem == Targets.Stem(brand.Domain) ? [name, brand.Domain, stem] : [name, brand.Domain];
    }

    /// <summary>Whether a prompt itself names the brand; those answers say nothing about being found.</summary>
    public static bool IsBranded(string prompt, string name, string domain) =>
        !IsDefaultName(name) && AiAnswer.Mentions(prompt, [name]).Count > 0 ||
        domain != "" && Regex.IsMatch(prompt, $@"(?<![\p{{L}}\p{{M}}\p{{N}}_-]){Regex.Escape(Targets.WithoutWww(domain))}(?![\p{{L}}\p{{M}}\p{{N}}_.-])", RegexOptions.IgnoreCase | RegexOptions.CultureInvariant);

    public async Task<List<Brand>> Brands(Project project) => BrandsOf(project, await db.ProjectCompetitors.AsNoTracking().Where(c => c.ProjectId == project.Id).OrderBy(c => c.UpdatedAt).ToListAsync());

    // ---- reading ----

    public async Task<Config?> Load(string projectId, bool track = false)
    {
        var trackers = track ? db.AiTrackers : db.AiTrackers.AsNoTracking();
        if (await trackers.SingleOrDefaultAsync(t => t.ProjectId == projectId) is not { } tracker) return null;
        var prompts = track ? db.AiPrompts : db.AiPrompts.AsNoTracking();
        return new(tracker, await prompts.Where(p => p.TrackerId == tracker.Id).OrderBy(p => p.CreatedAt).ToListAsync());
    }
    async Task<Config> Need(string projectId) => await Load(projectId) ?? throw new AiVisibilityError("TRACKER_REQUIRED", "Save AI visibility tracking for this project first.");

    [Rpc("ai-visibility/getAiVisibilityTracker")]
    public async Task<State> Get(Ctx ctx)
    {
        var project = ctx.Project;
        var brands = await Brands(project);
        var capabilities = AiEngines.All.Select(e => new Capability(e, AiEngines.Label(e), AiEngines.Unsupported(e), 2000, AiEngines.Note(e), AiEngines.UsesApi(e))).ToArray();
        if (await Load(project.Id) is not { } config) return new(false, null, [], [], brands, [], capabilities, [], api.Configured);
        await FailLost(project.Id);
        var runs = await db.AiRuns.AsNoTracking().Where(r => r.ProjectId == project.Id).OrderByDescending(r => r.CreatedAt).ThenByDescending(r => r.Id).Take(10).ToListAsync();
        var answered = (await db.AiObservations.Where(o => o.Prompt.TrackerId == config.Tracker.Id && o.Status == "completed" && o.AnswerMarkdown != null && o.AnswerMarkdown != "").Select(o => o.PromptId).Distinct().ToListAsync()).ToHashSet();
        var t = config.Tracker;
        return new(true, new(t.Id, t.ProjectId, t.Enabled, t.LocationCode, t.LanguageCode, t.ScheduleInterval, t.NextCheckAt, t.LastSkipReason, t.CreatedAt), config.Topics,
            config.Prompts.Select(p => new PromptView(p.Id, p.Text, p.Topic, p.Paused, p.Archived, brands.Count > 0 && IsBranded(p.Text, brands[0].Name, brands[0].Domain), answered.Contains(p.Id))).ToArray(),
            brands, config.Engines, capabilities, await View(runs), api.Configured);
    }

    public async Task<Run[]> View(IReadOnlyList<AiRun> runs)
    {
        var ids = runs.Select(r => r.Id).ToArray();
        var rows = (await db.AiObservations.Where(o => ids.Contains(o.RunId)).Select(o => new { o.RunId, o.Status, o.Error }).ToListAsync()).ToLookup(o => o.RunId);
        return runs.Select(r => View(r, rows[r.Id].Select(o => (o.Status, o.Error)).ToList())).ToArray();
    }

    static Run View(AiRun run, List<(string Status, string? Error)> rows)
    {
        var (done, errors) = (rows.Count(r => r.Status == "completed"), rows.Where(r => r.Status == "failed").Select(r => r.Error).ToList());
        return new(run.Id, NoticeFor(run.Status, rows.Count, errors), run.Status, run.Trigger, rows.Count, done, errors.Count, rows.Count - done - errors.Count, run.CreatedAt, run.CompletedAt, run.Trigger == "scheduled" ? 20 : 5);
    }

    static string Answers(int n) => n == 1 ? "1 answer" : $"{n} answers";
    static Notice? NoticeFor(string status, int expected, List<string?> errors)
    {
        if (status is not ("partial" or "failed")) return null;
        var (failed, provider, late) = (errors.Count, errors.Count(e => e == "UPSTREAM_UNAVAILABLE"), errors.Count(e => e == AiVisibilityJob.NotArrived));
        var all = failed > 0 && failed == expected;
        if (late > 0 && late == failed) return new($"{Answers(late)} {(late == 1 ? "hasn't" : "haven't")} arrived yet.", "We'll show late answers here. Checks can cost money even if no answer arrives.");
        if (all && provider == failed) return new("We couldn't update your AI visibility.", "Our data provider couldn't return the answers. Please try again later.");
        var reasons = new List<string>();
        if (provider > 0) reasons.Add(provider == failed ? "Our data provider couldn't return all the answers." : $"Our data provider couldn't return {Answers(provider)}.");
        if (late > 0) reasons.Add($"{Answers(late)} may still arrive.");
        if (errors.Contains("RATE_LIMITED")) reasons.Add("We reached a request limit. Please try again later.");
        if (reasons.Count == 0 && (all || failed == 0)) reasons.Add("Please try again later.");
        if (!all && failed > 0) reasons.Add("We exclude missing answers from visibility rates.");
        return new(all || failed == 0 ? "We couldn't finish your last check." : $"We couldn't collect {failed} of {expected} answers.", string.Join(" ", reasons));
    }

    // ---- saving ----

    [Rpc("ai-visibility/saveAiVisibilityTracker")]
    public async Task<Saved> Save(Ctx ctx, Patch input)
    {
        var current = await Load(ctx.ProjectId, track: true);
        var (config, created, updated, skipped) = Apply(ctx.Project, input, current);
        if (current is null) db.AiTrackers.Add(config.Tracker);
        db.AiPrompts.AddRange(config.Prompts.Where(p => db.Entry(p).State == EntityState.Detached));
        await db.SaveChangesAsync();
        return new(await Get(ctx), created, updated, skipped);
    }

    /// <summary>The tracker as it would be after these changes. Works on the loaded rows; saving is up to the caller.</summary>
    public static (Config Config, int Created, int Updated, int Skipped) Apply(Project project, Patch patch, Config? previous)
    {
        if (string.IsNullOrEmpty(project.Domain)) throw new AiVisibilityError("WEBSITE_REQUIRED", "Set your project's website before tracking AI visibility.");
        var now = Clock.NowIso();
        var config = previous ?? new(new AiTracker
        {
            Id = Guid.NewGuid().ToString(), ProjectId = project.Id, Enabled = true, Chatgpt = true, Gemini = true, LocationCode = project.LocationCode, LanguageCode = project.LanguageCode,
            ScheduleInterval = "weekly", NextCheckAt = FirstWeekly(), CreatedAt = now,
        }, []);
        var tracker = config.Tracker;
        if (patch.Engines is { } engines) SetEngines(tracker, engines);
        SetMarket(tracker, patch, previous is null);
        var (created, updated, skipped, touched) = (0, 0, 0, new HashSet<string>());
        foreach (var edit in patch.Prompts ?? [])
        {
            var existing = edit.Id is null ? null : config.Prompts.Find(p => p.Id == edit.Id) ?? throw new AiVisibilityError("INVALID_PROMPT", "A supplied prompt ID is not part of this tracker. Read the tracker and retry with its IDs.");
            if (existing is not null && !touched.Add(existing.Id)) throw new AiVisibilityError("DUPLICATE_PROMPT_EDIT", "A prompt may be edited only once in a bulk patch.");
            var text = edit.Text.Trim();
            var topic = edit.Topic?.Trim() is { Length: > 0 } named ? named : existing?.Topic ?? DefaultTopic;
            var paused = edit.Paused ?? existing?.Paused ?? false;
            if (existing?.Text == text) { (existing.Topic, existing.Paused) = (topic, paused); updated++; continue; }
            if (config.Prompts.Any(p => p.Text == text && !p.Archived))
            {
                if (existing is not null) throw new AiVisibilityError("DUPLICATE_PROMPT", "This edit duplicates another active prompt's exact text.");
                skipped++;
                continue;
            }
            // Earlier answers belong to the exact wording, so new wording is a new prompt.
            if (existing is not null) { existing.Archived = true; updated++; }
            if (config.Prompts.Find(p => p.Archived && p.Text == text) is { } archived)
            {
                (archived.Archived, archived.Topic, archived.Paused) = (false, topic, paused);
                touched.Add(archived.Id);
            }
            else
            {
                var id = Guid.NewGuid().ToString();
                touched.Add(id);
                config.Prompts.Add(new() { Id = id, TrackerId = tracker.Id, Topic = topic, Text = text, Paused = paused, CreatedAt = now });
            }
            created++;
        }
        foreach (var id in patch.ArchivePromptIds ?? [])
        {
            var prompt = config.Prompts.Find(p => p.Id == id) ?? throw new AiVisibilityError("INVALID_PROMPT", "An archive ID does not belong to this tracker.");
            if (!prompt.Archived) { prompt.Archived = true; updated++; }
        }
        if (config.Prompts.Count(p => !p.Archived) > PromptLimit) throw new AiVisibilityError("PROMPT_LIMIT", $"Tracking supports up to {PromptLimit} unarchived prompts per project. Archive unused prompts first.");
        if (config.Topics.Length > TopicLimit) throw new AiVisibilityError("TOPIC_LIMIT", $"Tracking supports up to {TopicLimit} topics per project. Archive the prompts of an unused topic first.");
        return (config, created, updated, skipped);
    }

    // The first answers come from a check started by hand; the schedule begins a full week later.
    static string FirstWeekly()
    {
        var next = Schedule.Parse(Schedule.First("weekly", null)!);
        return Clock.Iso(next < DateTime.UtcNow.AddDays(7) ? next.AddDays(1) : next);
    }

    static void SetMarket(AiTracker tracker, Patch patch, bool created)
    {
        var (location, language) = Markets.Resolve(patch.LocationCode, patch.LanguageCode, tracker.LocationCode, tracker.LanguageCode);
        var problem = MarketProblem(EnginesOf(tracker), location, language);
        if (problem is not null && created && patch.LocationCode is null && patch.LanguageCode is null) (location, language, problem) = (2840, "en", null);
        if (problem is not null) throw new AiVisibilityError("UNSUPPORTED_MARKET", problem);
        (tracker.LocationCode, tracker.LanguageCode) = (location, language);
    }

    static string? MarketProblem(string[] engines, int location, string language)
    {
        if (!Markets.Locations.ContainsKey(location)) return "Choose a locationCode from the project market country list, such as 2840 for the United States.";
        var (country, languages) = (Markets.Country(location), Markets.LanguagesOf(location));
        if (!languages.Contains(language)) return $"{country} supports languageCode {string.Join(" or ", languages)}. Omit languageCode to use the country's default language.";
        var missing = AiEngines.NotIn(engines, location);
        return missing.Length == 0 ? null : $"{string.Join(" and ", missing.Select(AiEngines.Label))} cannot collect answers in {country}. Choose another country or remove the engine.";
    }

    // ---- cost ----

    static double Cost(IEnumerable<string> engines, int prompts, bool live) => Math.Round(engines.Sum(e => AiEngines.Price(e, live)) * prompts, 6);
    static string Money(double usd) => usd.ToString("$0.00####", CultureInfo.InvariantCulture);
    Task<bool> HasScheduledRun(string projectId) => db.AiRuns.AnyAsync(r => r.ProjectId == projectId && r.Trigger != "manual");

    [Rpc("ai-visibility/estimateAiVisibilityCost")]
    public async Task<object> Estimate(Ctx ctx, EstimateInput input)
    {
        var current = await Load(ctx.ProjectId);
        var config = input.Patch is { } patch ? Apply(ctx.Project, patch, await Load(ctx.ProjectId)).Config : current
            ?? throw new AiVisibilityError("TRACKER_REQUIRED", "Set your project's website and pass proposed prompts, or save tracking before estimating.");
        var (prompts, engines) = config.Chosen(input.PromptIds);
        var (queued, now) = (Cost(engines, prompts.Count, false), Cost(engines, prompts.Count, true));
        var interval = input.ScheduleInterval ?? current?.Tracker.ScheduleInterval ?? "weekly";
        var checks = Schedule.PerMonth(interval);
        var byApi = engines.Where(AiEngines.UsesApi).Select(AiEngines.Label).ToArray();
        var warnings = new List<string>
        {
            "Cost estimates what your own DataForSEO account charges.",
            $"One fresh answer per prompt and engine. The {interval} estimate assumes {checks} {(checks == 1 ? "check" : "checks")} per month.",
        };
        if (byApi.Length > 0) warnings.Add($"{string.Join(" and ", byApi)} {(byApi.Length == 1 ? "uses" : "use")} live API pricing, which costs more per answer.");
        if (!api.Configured) warnings.Add("DataForSEO is not connected, so no answers can be collected yet. You can set everything up now and connect it in Integrations.");
        return new
        {
            promptCount = prompts.Count, engineCount = engines.Length, observations = prompts.Count * engines.Length, providerCostUsd = queued, costUsd = queued, costCredits = 0,
            baselineCostUsd = current is not null && input.PromptIds is null && prompts.Count > 0 && !await HasScheduledRun(ctx.ProjectId) ? now : (double?)null,
            runNowCostUsd = now, runNowCostCredits = 0, scheduleInterval = interval, checksPerMonth = checks, monthlyCostUsd = Math.Round(queued * checks, 6), currency = "USD", warnings,
        };
    }

    // ---- schedule and runs ----

    [Rpc("ai-visibility/setAiVisibilitySchedule")]
    public async Task<object> SetSchedule(Ctx ctx, ScheduleInput input)
    {
        var config = await Need(ctx.ProjectId);
        var tracker = config.Tracker;
        if (!input.Enabled)
        {
            await db.AiTrackers.Where(t => t.Id == tracker.Id).ExecuteUpdateAsync(s => s.SetProperty(t => t.Enabled, false));
            return new { state = await Get(ctx), run = (Run?)null };
        }
        if (config.Active.Count == 0) throw new AiVisibilityError("NO_ACTIVE_PROMPTS", "Add active prompts before enabling scheduled tracking.");
        if (!api.Configured) throw new AiVisibilityError("PROVIDER_NOT_CONFIGURED", "Configure DataForSEO before enabling collection. Setup remains available.");
        var interval = input.ScheduleInterval ?? tracker.ScheduleInterval;
        var next = input.ScheduleTime is not null || interval != tracker.ScheduleInterval || tracker.NextCheckAt is null ? Schedule.First(interval, input.ScheduleTime) : tracker.NextCheckAt;
        async Task Turn()
        {
            // Someone may have changed the schedule in another tab since the cost was shown.
            var changed = await db.AiTrackers.Where(t => t.Id == tracker.Id && t.Enabled == tracker.Enabled && t.ScheduleInterval == tracker.ScheduleInterval && t.NextCheckAt == tracker.NextCheckAt)
                .ExecuteUpdateAsync(s => s.SetProperty(t => t.Enabled, true).SetProperty(t => t.ScheduleInterval, interval).SetProperty(t => t.NextCheckAt, next).SetProperty(t => t.LastSkipReason, (string?)null));
            if (changed == 0) throw new AppError("CONFLICT", "The AI tracker changed while scheduling checks. Refresh the tracker and try again.");
        }
        Run? run = null;
        if (await HasScheduledRun(ctx.ProjectId)) await Turn();
        else
        {
            try { run = await Start(ctx.Project, config, "baseline", null, input.MaxBaselineCostUsd ?? 0, Turn); }
            catch (AiVisibilityError e) when (e.Reason == "RUN_IN_PROGRESS") { }
        }
        return new { state = await Get(ctx), run };
    }

    [Rpc("ai-visibility/runAiVisibilityCheck")]
    public async Task<Run> RunNow(Ctx ctx, RunInput input) => await Start(ctx.Project, await Need(ctx.ProjectId), "manual", input.PromptIds, input.MaxCostUsd);

    [Rpc("ai-visibility/getAiVisibilityRun")]
    public async Task<Run> GetRun(Ctx ctx, RunIdInput input)
    {
        await FailLost(ctx.ProjectId);
        var run = await db.AiRuns.AsNoTracking().SingleOrDefaultAsync(r => r.Id == input.RunId && r.ProjectId == ctx.ProjectId) ?? throw new AiVisibilityError("RUN_NOT_FOUND", "This run is not available in the selected project.");
        return (await View([run]))[0];
    }

    /// <summary>Creates a run with one waiting answer per prompt and engine, and queues it. Trigger: baseline, manual or scheduled.</summary>
    public async Task<Run> Start(Project project, Config config, string trigger, string[]? promptIds = null, double? maxUsd = null, Func<Task>? approved = null)
    {
        if (!api.Configured) throw new AiVisibilityError("PROVIDER_NOT_CONFIGURED", "Add a DataForSEO API key before collection. Your saved tracker remains available.");
        if (string.IsNullOrEmpty(project.Domain) || project.ArchivedAt is not null) throw new AiVisibilityError("PROJECT_NOT_FOUND", "The selected project is not available for collection.");
        var (prompts, engines) = config.Chosen(promptIds);
        if (prompts.Count == 0 || engines.Length == 0) throw new AiVisibilityError("NO_ACTIVE_PROMPTS", "Add or unpause prompts before starting a check.");
        var cost = Cost(engines, prompts.Count, trigger != "scheduled");
        if (maxUsd is { } most && cost > most + 5e-7) throw new AiVisibilityError("COST_LIMIT_EXCEEDED", $"This check now costs {Money(cost)}, more than the approved maximum. Review the new estimate before running it.");
        if (approved is not null) await approved();
        await FailLost(project.Id);
        var (tracker, name) = (config.Tracker, OwnName(project));
        var run = new AiRun { Id = Guid.NewGuid().ToString(), TrackerId = tracker.Id, ProjectId = project.Id, Trigger = trigger, Status = "queued", LocationCode = tracker.LocationCode, LanguageCode = tracker.LanguageCode, CreatedAt = Clock.NowIso() };
        db.AiRuns.Add(run);
        db.AiObservations.AddRange(prompts.SelectMany(p => engines.Select(e => new AiObservation { Id = Guid.NewGuid().ToString(), RunId = run.Id, PromptId = p.Id, Engine = e, Branded = IsBranded(p.Text, name, project.Domain), Status = "pending" })));
        try { await db.SaveChangesAsync(); }
        // The unique index allows one active run per tracker.
        catch (DbUpdateException e) when (e.InnerException is Npgsql.PostgresException { SqlState: "23505" })
        {
            db.ChangeTracker.Clear();
            var blocker = await db.AiRuns.Where(r => r.TrackerId == tracker.Id && (r.Status == "queued" || r.Status == "running")).Select(r => r.Id).FirstOrDefaultAsync();
            throw new AiVisibilityError("RUN_IN_PROGRESS", "A check is already collecting answers. Read that run instead of starting another; this check was not started or charged.", blocker);
        }
        await db.AiTrackers.Where(t => t.Id == tracker.Id).ExecuteUpdateAsync(s => s.SetProperty(t => t.LastSkipReason, (string?)null));
        jobs.Enqueue<AiVisibilityJob>(j => j.Begin(run.Id));
        return (await View([run]))[0];
    }

    /// <summary>Closes runs the server lost, for instance when it was switched off for hours.</summary>
    public async Task FailLost(string projectId)
    {
        var old = Clock.Iso(DateTime.UtcNow - Stuck);
        foreach (var id in await db.AiRuns.Where(r => r.ProjectId == projectId && (r.Status == "queued" || r.Status == "running") && r.CreatedAt.CompareTo(old) < 0).Select(r => r.Id).ToListAsync())
        {
            await db.AiObservations.Where(o => o.RunId == id && o.Status == "pending").ExecuteUpdateAsync(s => s.SetProperty(o => o.Status, "failed").SetProperty(o => o.Error, "Collection stopped before it finished."));
            await db.AiRuns.Where(r => r.Id == id).ExecuteUpdateAsync(s => s.SetProperty(r => r.Status, "failed").SetProperty(r => r.CompletedAt, Clock.NowIso()));
        }
    }
}
