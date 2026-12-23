using System.Text.Json;
using System.Text.Json.Nodes;
using Microsoft.EntityFrameworkCore;
using Seo.Api.Auth;
using Seo.Api.Core;
using Seo.Api.Data;
using Seo.Api.Features;

namespace Seo.Api.Mcp;

public class AuditTools(SeoDb db, SiteAudit audits, Lighthouse lighthouse)
{
    public record IssueText(string Severity, string Title, string Explanation, string HowToFix);
    static readonly Dictionary<string, IssueText> Issues = Json.Read<Dictionary<string, IssueText>>(File.ReadAllText(Path.Combine(AppContext.BaseDirectory, "Resources", "audit-issues.json")))!;
    static readonly string[] StoppedEarly = ["crawl-rate-limited", "crawl-time-limit", "crawl-credits-exhausted", "crawl-page-limit"];

    async Task<Data.Entities.Audit> Pick(Call call) => call.Text("auditId") is { } id ? await audits.Find(call.Ctx, id)
        : await db.Audits.AsNoTracking().Where(a => a.ProjectId == call.ProjectId).OrderByDescending(a => a.StartedAt).FirstOrDefaultAsync() ?? throw new AppError("NOT_FOUND", "This project has no site audits yet. Start one with run_site_audit.");

    [Tool("run_site_audit")]
    public async Task<object> Run(Call call)
    {
        var input = new SiteAudit.StartInput(call.Need("url"), call.Text("scope"), Math.Clamp(call.Int("maxPages") ?? 50, 10, 10_000), call.Flag("runLighthouse") == true ? "auto" : "none", call.Flag("renderJavaScript") ?? false, call.List("excludePaths"));
        Guard.Validate(input);
        var started = await audits.Start(call.Ctx, input);
        return new Answer(started, "/audit", "The audit runs in the background. Check it with get_audit_status.");
    }

    [Tool("list_site_audits")]
    public async Task<object> List(Call call) => new Answer(new { audits = await audits.History(call.Ctx) }, "/audit");

    [Tool("delete_site_audit")]
    public async Task<object> Delete(Call call)
    {
        call.Ctx.Require(Permissions.DeleteProject);
        var id = call.Need("auditId");
        await audits.Delete(call.Ctx, new(id));
        return new Answer(new { auditId = id, deleted = true }, "/audit", "Saved reports and project context are kept.");
    }

    [Tool("get_audit_status")]
    public async Task<object> Status(Call call)
    {
        var a = await Pick(call);
        var status = JsonSerializer.SerializeToNode(await audits.Status(call.Ctx, new(a.Id)), Json.Options)!.AsObject();
        var stop = await db.AuditIssues.Where(i => i.AuditId == a.Id && StoppedEarly.Contains(i.IssueType)).Select(i => i.IssueType).FirstOrDefaultAsync();
        status["crawlStop"] = stop is null ? null : new JsonObject { ["reason"] = stop, ["title"] = Issues[stop].Title, ["howToFix"] = Issues[stop].HowToFix };
        return new Answer(new { status }, $"/audit?auditId={a.Id}");
    }

    [Tool("get_audit_issues")]
    public async Task<object> ListIssues(Call call)
    {
        var a = await Pick(call);
        var (page, limit) = (call.Int("page") ?? 1, call.Int("limit") ?? 200);
        var groups = await audits.IssueGroups(a.Id);
        if (call.Text("issueType") is { } type && !Issues.ContainsKey(type)) throw AppError.Invalid($"Unknown issueType {type}. This audit has: {string.Join(", ", groups.Select(g => g.IssueType))}.");
        var (severity, wanted) = (call.Text("severity"), call.Text("issueType"));
        var rows = db.AuditIssues.AsNoTracking().Where(i => i.AuditId == a.Id && (severity == null || i.Severity == severity) && (wanted == null || i.IssueType == wanted));
        var total = await rows.CountAsync();
        var found = await rows.OrderBy(i => i.Severity == "critical" ? 0 : i.Severity == "warning" ? 1 : 2).ThenBy(i => i.IssueType).ThenBy(i => i.PageUrl).ThenBy(i => i.Id).Skip((page - 1) * limit).Take(limit).Select(i => new { i.Severity, i.IssueType, i.PageUrl, i.DetailsJson }).ToListAsync();
        return new Answer(new
        {
            auditId = a.Id, auditStatus = a.Status, total, page,
            summary = groups.Select(g => new { g.IssueType, g.Severity, title = Issues.GetValueOrDefault(g.IssueType)?.Title ?? g.IssueType, g.Count }),
            // Said once per type, not on every row.
            howToFix = found.Select(i => i.IssueType).Distinct().ToDictionary(t => t, t => Issues.GetValueOrDefault(t)?.HowToFix),
            issues = found.Select(i => new { i.Severity, i.IssueType, url = i.PageUrl, details = i.DetailsJson is { Length: > 0 } d ? JsonNode.Parse(d) : null }),
        }, $"/audit?auditId={a.Id}", page * limit < total ? $"Showing {found.Count} of {total}. Ask for page {page + 1} for more, or narrow by severity or issueType." : null);
    }

    [Tool("get_audit_pages")]
    public async Task<object> Pages(Call call)
    {
        var a = await Pick(call);
        var (page, limit) = (call.Int("page") ?? 1, call.Int("limit") ?? 100);
        var found = JsonSerializer.SerializeToNode(await audits.Pages(call.Ctx, new(a.Id, limit, page, call.Text("sort") ?? "url", call.Text("order") ?? "asc", FetchClass: call.Text("fetchClass") ?? "all", MinWords: call.Int("minWords"), MaxWords: call.Int("maxWords"), MinResponseMs: call.Int("minResponseMs"), MaxResponseMs: call.Int("maxResponseMs"),
            MissingAlt: call.Flag("missingAlt") switch { null => "all", true => "yes", _ => "no" }) { StatusCode = call.Int("statusCode"), UrlContains = call.Text("urlContains") }), Json.Options)!;
        var (rows, total) = (found["rows"]!.DeepClone().AsArray(), (int)found["totalCount"]!);
        return new Answer(new { auditId = a.Id, pages = rows, total, page }, $"/audit?auditId={a.Id}", rows.Count == 0 ? total > 0 ? $"Page {page} is past the last page." : "No crawled pages match these filters." : page * limit < total ? $"Showing {rows.Count} of {total}. Ask for page {page + 1} for more." : null);
    }

    [Tool("get_audit_lighthouse")]
    public async Task<object> Speed(Call call)
    {
        var a = await Pick(call);
        var path = $"/audit?auditId={a.Id}";
        var tested = await db.AuditLighthouseResults.AsNoTracking().Where(r => r.AuditId == a.Id).OrderBy(r => r.Page.Url).ThenBy(r => r.Strategy)
            .Select(r => new { r.Id, url = r.Page.Url, device = r.Strategy, r.PerformanceScore, r.AccessibilityScore, r.BestPracticesScore, r.SeoScore, r.LcpMs, r.Cls, r.InpMs, r.TtfbMs, error = r.ErrorMessage, r.R2Key }).ToListAsync();
        object Row(dynamic r) => new { r.url, r.device, r.PerformanceScore, r.AccessibilityScore, r.BestPracticesScore, r.SeoScore, r.LcpMs, r.Cls, r.InpMs, r.TtfbMs, r.error };
        if (tested.Count == 0) return new Answer(new { auditId = a.Id, results = Array.Empty<object>() }, path, a.LighthouseTotal == 0 ? "This audit ran without Lighthouse. Start one with run_site_audit and runLighthouse: true." : "No Lighthouse results yet. get_audit_status shows the progress.");
        var device = call.Text("device");
        if (call.Text("url") is not { } url) return new Answer(new { auditId = a.Id, results = tested.Where(r => device is null || r.device == device).Select(r => Row(r)) }, path, "Pass url to list the issues Lighthouse found on a page.");
        var one = tested.FirstOrDefault(r => r.url == url && r.device == (device ?? "mobile")) ?? throw new AppError("NOT_FOUND", $"That page has no {device ?? "mobile"} result in this audit. Tested pages: {string.Join(", ", tested.Select(r => r.url).Distinct().Take(20))}");
        var issues = one.R2Key is null ? null : JsonSerializer.SerializeToNode(await lighthouse.Get(call.Ctx, new(one.Id)), Json.Options)!["issues"]!.DeepClone().AsArray();
        foreach (var issue in issues?.OfType<JsonObject>() ?? [])
            if (issue["items"] is JsonArray items) { issue["itemCount"] = items.Count; issue["items"] = new JsonArray(items.Take(3).Select(i => i?.DeepClone()).ToArray()); }
        return new Answer(new { auditId = a.Id, results = new[] { Row(one) }, issues }, path);
    }
}

public class RankTools(SeoDb db, RankTracking ranks)
{
    const string Path = "/rank-tracking";
    static string At(string id) => $"{Path}/{id}";
    Task<List<string>> Words(string id) => db.RankTrackingKeywords.Where(k => k.ConfigId == id).Select(k => k.Keyword).ToListAsync();
    static JsonObject Node(object value) => JsonSerializer.SerializeToNode(value, Json.Options)!.AsObject();

    [Tool("create_rank_tracker")]
    public async Task<object> Create(Call call)
    {
        var domain = call.Text("domain") ?? call.Ctx.Project.Domain ?? throw AppError.Invalid("Pass a domain; this project has none of its own.");
        var input = new RankTracking.CreateInput(domain, call.Int("locationCode"), call.Text("languageCode"), call.Text("locationName"), call.Text("devices") ?? "mobile", call.Int("serpDepth") ?? 20, call.Text("scheduleInterval") ?? "manual", call.As<ScheduleTime?>("scheduleTime"), null);
        Guard.Validate(input);
        var made = Node(await ranks.Create(call.Ctx, input, false));
        foreach (var key in new[] { "copiedKeywords", "overLimit", "checkScheduledSoon" }) made.Remove(key);
        var id = (string)made["id"]!;
        return new Answer(new { trackerId = id, config = made }, At(id), "No check has started. Add keywords with add_rank_tracking_keywords, then start one with run_rank_tracker.");
    }

    [Tool("get_rank_tracker")]
    public async Task<object> Get(Call call)
    {
        if (call.Text("trackerId") is not { } id) return new Answer(new { configs = (await ranks.List(call.Ctx)).Where(c => c.IsActive) }, Path);
        var tracker = await ranks.Find(call.Ctx, id);
        var latest = await ranks.Latest(call.Ctx, new(id));
        var (offset, limit) = (call.Int("offset") ?? 0, call.Int("limit") ?? 100);
        var rows = latest.Rows.OrderByDescending(r => r.Pinned).ThenBy(r => r.Keyword, StringComparer.Ordinal).Skip(offset).Take(limit).Select(r =>
        {
            var row = Node(r);
            row["googleSerpUrl"] = $"https://www.google.com/search?q={Uri.EscapeDataString(r.Keyword)}&hl={tracker.LanguageCode}&gl={Markets.Iso(tracker.LocationCode).ToLowerInvariant()}";
            if (tracker.Devices != "both") row.Remove(tracker.Devices == "mobile" ? "desktop" : "mobile");
            return row;
        }).ToList();
        var config = Node((await ranks.List(call.Ctx)).First(c => c.Id == id));
        config["scheduledCheckQueued"] = tracker.NextCheckAt is { } at && Schedule.Parse(at) <= DateTime.UtcNow;
        return new Answer(new { config, results = new { rows, latest.Run, totalCount = latest.Rows.Count, offset, limit, nextOffset = offset + rows.Count < latest.Rows.Count ? offset + rows.Count : (int?)null } }, At(id), latest.Run is null ? "No check has run yet. Start one with run_rank_tracker." : null);
    }

    record Cell(string RunId, string CheckedAt, string TrackingKeywordId, int? Position, bool Checked);

    [Tool("get_rank_history")]
    public async Task<object> History(Call call)
    {
        var tracker = await ranks.Find(call.Ctx, call.Need("trackerId"));
        var device = call.Text("device") ?? (tracker.Devices == "desktop" ? "desktop" : "mobile");
        if (tracker.Devices != "both" && tracker.Devices != device) throw AppError.Invalid($"This tracker only checks {tracker.Devices}.");
        var cells = JsonSerializer.SerializeToNode(await ranks.Matrix(call.Ctx, new(tracker.Id, device, call.Int("runs") ?? 12)), Json.Options).Deserialize<List<Cell>>(Json.Options)!;
        var one = call.Text("trackingKeywordId");
        var words = await db.RankTrackingKeywords.AsNoTracking().Where(k => k.ConfigId == tracker.Id && (one == null || k.Id == one)).ToListAsync();
        if (one is not null && words.Count == 0) throw new AppError("NOT_FOUND", "That keyword isn't in this tracker. get_rank_tracker lists the ids.");
        var (offset, limit) = (call.Int("offset") ?? 0, call.Int("limit") ?? 100);
        var by = cells.ToLookup(c => c.TrackingKeywordId);
        var rows = words.OrderByDescending(k => k.PinnedAt != null).ThenBy(k => k.Keyword, StringComparer.Ordinal).Skip(offset).Take(limit).Select(k => new { trackingKeywordId = k.Id, k.Keyword, pinned = k.PinnedAt != null, history = by[k.Id].Select(c => new { c.RunId, c.CheckedAt, c.Position, c.Checked }) }).ToList();
        return new Answer(new { trackerId = tracker.Id, tracker.Domain, device, runs = cells.Select(c => new { c.RunId, c.CheckedAt }).Distinct(), rows, totalCount = words.Count, offset, limit, nextOffset = offset + rows.Count < words.Count ? offset + rows.Count : (int?)null }, At(tracker.Id));
    }

    static int Ceiling(Call call, int credits, string what)
    {
        var max = call.Int("maxEstimatedScheduledCheckCredits");
        if (max is null) throw AppError.Invalid($"{what} makes each scheduled check cost up to {credits} credits. Get the user's approval, then pass maxEstimatedScheduledCheckCredits.");
        if (credits > max) throw AppError.Invalid($"{what} makes each scheduled check cost up to {credits} credits, above the approved maximum of {max}. Ask the user again before raising it.");
        return credits;
    }

    [Tool("add_rank_tracking_keywords")]
    public async Task<object> Add(Call call)
    {
        var tracker = await ranks.Find(call.Ctx, call.Need("trackerId"));
        var asked = call.List("keywords")!;
        if (tracker.ScheduleInterval != "manual") Ceiling(call, RankTracking.Cost((await Words(tracker.Id)).Concat(asked).Distinct().ToList(), tracker.Devices, tracker.SerpDepth).Credits, "Adding these keywords");
        var input = new RankTracking.AddInput(tracker.Id, asked, call.Flag("matchCase") ?? false);
        Guard.Validate(input);
        var added = Node(await ranks.Add(call.Ctx, input, false));
        added.Remove("checkTriggered"); added.Remove("checkScheduledSoon");
        added["trackerId"] = tracker.Id;
        return new Answer(added, At(tracker.Id), "No check has started. Start one with run_rank_tracker.");
    }

    [Tool("remove_rank_tracking_keywords")]
    public async Task<object> Remove(Call call) { var id = call.Need("trackerId"); return new Answer(await ranks.Remove(call.Ctx, new(id, call.List("keywordIds")!)), At(id)); }

    [Tool("pin_rank_tracking_keywords")]
    public async Task<object> Pin(Call call) { var id = call.Need("trackerId"); return new Answer(await ranks.Pin(call.Ctx, new(id, call.List("keywordIds")!, call.Flag("pinned")!.Value)), At(id)); }

    [Tool("estimate_rank_tracker_cost")]
    public async Task<object> Estimate(Call call)
    {
        var tracker = await ranks.Find(call.Ctx, call.Need("trackerId"));
        if (call.Has("additionalKeywords") && call.Has("additionalKeywordCount")) throw AppError.Invalid("Pass additionalKeywords or additionalKeywordCount, not both.");
        var now = await Words(tracker.Id);
        var extra = call.List("additionalKeywords")?.Distinct().Except(now).ToArray() ?? Enumerable.Repeat("keyword", call.Int("additionalKeywordCount") ?? 0).ToArray();
        var all = now.Concat(extra).ToList();
        var ((usd, credits), devices) = (RankTracking.Cost(all, tracker.Devices, tracker.SerpDepth), tracker.Devices == "both" ? 2 : 1);
        return new Answer(new
        {
            costUsd = usd, costCredits = credits, keywordCount = all.Count, devicesCount = devices, totalChecks = all.Count * devices, existingKeywordCount = now.Count, additionalKeywordCount = extra.Length,
            scheduledEstimate = tracker.ScheduleInterval == "manual" ? null : RankTracking.Scheduled(all, tracker.Devices, tracker.SerpDepth, tracker.ScheduleInterval),
        }, At(tracker.Id));
    }

    [Tool("run_rank_tracker")]
    public async Task<object> Run(Call call)
    {
        var id = call.Need("trackerId");
        var r = Node(await ranks.Trigger(call.Ctx, new(id, call.Int("maxCostCredits"), null)));
        var started = (bool)r["ok"]!;
        return new Answer(new { trackerId = id, started, runId = (string?)r["runId"], blockingRunId = (string?)r["blockingRunId"] }, At(id), started ? "The check runs in the background. Read it with get_rank_tracker in a few minutes." : "A check is already running for this tracker.");
    }

    [Tool("set_rank_tracker_schedule")]
    public async Task<object> SetSchedule(Call call)
    {
        var tracker = await ranks.Find(call.Ctx, call.Need("trackerId"));
        var (interval, words) = (call.Need("scheduleInterval"), await Words(tracker.Id));
        if (interval != "manual" && words.Count > 0) Ceiling(call, RankTracking.Cost(words, tracker.Devices, tracker.SerpDepth).Credits, "This schedule");
        await ranks.Update(call.Ctx, new(tracker.Id, null, null, null, null, null, null, interval, call.As<ScheduleTime?>("scheduleTime"), null));
        var saved = (await ranks.List(call.Ctx)).First(c => c.Id == tracker.Id);
        return new Answer(new { trackerId = tracker.Id, saved.ScheduleInterval, saved.NextCheckAt, estimate = interval == "manual" ? null : RankTracking.Scheduled(words, tracker.Devices, tracker.SerpDepth, interval) }, At(tracker.Id));
    }

    [Tool("archive_rank_tracker")]
    public async Task<object> Archive(Call call)
    {
        var id = call.Need("trackerId");
        await ranks.Update(call.Ctx, new(id, null, null, null, null, null, null, null, null, false));
        return new Answer(new { trackerId = id, archived = true }, Path, "Its history is kept. Creating a tracker for the same domain and market brings it back.");
    }
}

public class AiVisibilityTools(AiVisibility tracking, AiVisibilityResults results, AiResearch research, PromptExplorer explorer)
{
    const string Path = "/ai-visibility";

    /// <summary>These tools answer {status, data}, and explain what to do when the tracker isn't ready.</summary>
    static async Task<object> Tell<T>(Task<T> work, string? say = null, bool whole = false)
    {
        try { return new Answer(new { status = "success", data = (object?)await work }, Path, say, Whole: whole); }
        catch (AiVisibilityError e)
        {
            var recovery = e.Reason switch
            {
                "TRACKER_REQUIRED" => "Set it up with save_ai_visibility_tracker first.",
                "COST_LIMIT_EXCEEDED" => "Call estimate_ai_visibility_cost, show the user the new price, and pass the amount they approve.",
                "RUN_IN_PROGRESS" => "Wait for the running check; get_ai_visibility_run shows its progress.",
                "WEBSITE_REQUIRED" => "Set the project's website with save_project_website_setup.",
                "PROVIDER_NOT_CONFIGURED" => "The person running this server needs to add the provider key.",
                _ => "Read the message, change the request and try again.",
            };
            return new Answer(new { status = "error", code = e.Reason, message = e.Message, recovery, runId = e.RunId }, Path, e.Message, true);
        }
    }

    [Tool("get_ai_visibility_tracker")] public Task<object> Get(Call call) => Tell(tracking.Get(call.Ctx));
    [Tool("save_ai_visibility_tracker")] public Task<object> Save(Call call) => Tell(tracking.Save(call.Ctx, call.Checked<AiVisibility.Patch>()));
    [Tool("estimate_ai_visibility_cost")] public Task<object> Estimate(Call call) => Tell(tracking.Estimate(call.Ctx, call.Checked<AiVisibility.EstimateInput>()));
    [Tool("set_ai_visibility_schedule")] public Task<object> SetSchedule(Call call) => Tell(tracking.SetSchedule(call.Ctx, call.Checked<AiVisibility.ScheduleInput>()));
    [Tool("run_ai_visibility_check")] public Task<object> Run(Call call) => Tell(tracking.RunNow(call.Ctx, call.Checked<AiVisibility.RunInput>()), "The check runs in the background. Follow it with get_ai_visibility_run.");
    [Tool("get_ai_visibility_run")] public Task<object> GetRun(Call call) => Tell(tracking.GetRun(call.Ctx, new(call.Need("runId"))));
    [Tool("get_ai_visibility_results")] public Task<object> Results(Call call) => Tell(results.Paged(call.Ctx, call.Checked<AiVisibilityResults.Filter>()));
    [Tool("get_ai_visibility_answer")] public Task<object> Answer(Call call) => Tell(results.Answer(call.Ctx, new(call.Need("observationId"))));
    [Tool("get_ai_visibility_sources")] public Task<object> Sources(Call call) => Tell(results.Sources(call.Ctx, call.Checked<AiVisibilityResults.SourcesInput>()));
    [Tool("get_ai_visibility_trend")] public Task<object> Trend(Call call) => Tell(results.Trend(call.Ctx, call.Checked<AiVisibilityResults.TrendInput>()));
    [Tool("export_ai_visibility_data")] public Task<object> Export(Call call) => Tell(results.Export(call.Ctx, call.Checked<AiVisibilityResults.ExportInput>()));

    [Tool("generate_ai_visibility_prompts")] public Task<object> Prompts(Call call) => Tell(research.GeneratePrompts(call.Ctx, call.Checked<AiResearch.PromptsInput>(), call.Stop));
    [Tool("research_ai_visibility_prompts")] public Task<object> Research(Call call) => Tell(research.Research(call.Ctx, call.Checked<AiResearch.KeywordInput>()));
    [Tool("update_ai_research_keywords")] public Task<object> Keywords(Call call) => Tell(research.UpdateKeywords(call.Ctx, call.Checked<AiResearch.KeywordsInput>()));

    [Tool("complete_ai_research_setup")]
    public async Task<object> Setup(Call call)
    {
        // Starting twice is harmless: a run in progress is returned as it is.
        var setup = await research.GetSetup(call.Ctx);
        if (setup.Status is "none" or "failed") setup = await research.StartSetup(call.Ctx, new());
        for (var i = 0; i < 20 && setup.Status == "running"; i++) { await Task.Delay(2000, call.Stop); setup = await research.GetSetup(call.Ctx); }
        return new Answer(new { status = "success", data = setup }, Path, setup.Status switch { "running" => "Still reading the website. Call this again in about 20 seconds.", "review" => "Show the review to the user, then save it with save_project_website_setup once they confirm.", _ => null });
    }

    [Tool("explore_prompt")]
    public async Task<object> Explore(Call call)
    {
        var input = call.Checked<PromptExplorer.Input>();
        return new Answer(await explorer.Explore(call.Ctx, input with { WebSearchCountryCode = input.WebSearchCountryCode ?? (input.WebSearch ? Markets.Iso(call.Ctx.Project.LocationCode) : null) }), $"/prompt-explorer?q={Uri.EscapeDataString(input.Prompt)}");
    }
}
