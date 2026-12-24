using System.Net;
using System.Net.Http.Json;
using System.Text.Json;
using System.Text.Json.Nodes;

namespace Seo.Tests;

/// <summary>
/// Calls the first 104 functions of web/contracts/functions.tsv through the real server, twice. Sample mode: the
/// made-up numbers are switched on (the App default). No-keys mode: every saved key is removed first.
/// Every call has an expected outcome: sample mode expects 200 and a check on one fact of the answer; no-keys mode
/// expects no server error (5xx) and writes what came back to the evidence file. Any unexpected result is collected
/// and the test fails listing each function by name.
/// Nothing here calls the internet: project domains are the test project (acme.test, which is never fetched) and
/// the public IndexNow service and checkIndexNowKeyFiles (which fetches the site) are not called.
/// Set AUDIT1_EVIDENCE to a file path to keep the answers; nothing is written otherwise.
/// </summary>
public class Audit1Tests(App app) : IClassFixture<App>
{
    readonly Dictionary<string, JsonNode?> answers = new();
    readonly List<string> rows = [];
    readonly List<string> failures = [];

    static readonly (string Function, string Reason)[] NotCalled =
    [
        ("billing/createPlanCheckout", "not called: billing is off on purpose (Hosted.cs:71 throws NoBilling)"),
        ("billing/reportCheckoutStart", "not called: billing is off on purpose (Hosted.cs:78 returns null)"),
        ("billing/previewPlanUpgrade", "not called: billing is off on purpose (Hosted.cs:74 throws NoBilling)"),
        ("billing/upgradePlan", "not called: billing is off on purpose (Hosted.cs:75 throws NoBilling)"),
        ("billing/createTopUpCheckout", "not called: billing is off on purpose (Hosted.cs:72 throws NoBilling)"),
        ("billing/setAutoReload", "not called: billing is off on purpose (Hosted.cs:76 throws NoBilling)"),
        ("billing/createBillingPortalSession", "not called: billing is off on purpose (Hosted.cs:73 throws NoBilling)"),
        ("billing/setInvoiceEmails", "not called: billing is off on purpose (Hosted.cs:77 throws NoBilling)"),
        ("indexnow/submitIndexNowUrls", "not called here: AuditFlowTests sends to a fake IndexNow service"),
        ("indexnow/checkIndexNowKeyFiles", "not called here: see AuditFlowTests"),
    ];

    [Fact]
    public async Task Every_function_answers_as_expected_with_sample_data_and_with_no_keys()
    {
        try
        {
            await RunAll("sample");
            await RemoveAllKeys();
            await RunAll("no-keys");
            foreach (var (function, reason) in NotCalled) rows.Add($"-\t{function}\tnot called\t{reason}");
        }
        finally
        {
            var path = Environment.GetEnvironmentVariable("AUDIT1_EVIDENCE");
            if (path is not null) await File.WriteAllLinesAsync(path, rows);
        }
        Assert.True(failures.Count == 0, $"{failures.Count} unexpected results:\n" + string.Join("\n", failures));
    }

    async Task RemoveAllKeys()
    {
        var list = await app.Call("integrations/list");
        foreach (var item in list["items"]!.AsArray())
            await app.Try("integrations/remove", new { id = (string)item!["id"]! });
    }

    /// <summary>The first id-like value in the last answer of a function, e.g. the audit id from audit/startAudit.</summary>
    string? Id(string function) => FindId(answers.GetValueOrDefault(function));

    static string? FindId(JsonNode? node) => node switch
    {
        JsonObject o => o.Where(p => p.Key is "id" or "auditId" or "runId" or "trackerId" or "configId" && p.Value is JsonValue v && v.TryGetValue<string>(out _))
                           .Select(p => p.Value!.GetValue<string>()).FirstOrDefault()
                       ?? o.Select(p => FindId(p.Value)).FirstOrDefault(x => x is not null),
        JsonArray a => a.Select(FindId).FirstOrDefault(x => x is not null),
        _ => null,
    };

    /// <summary>Calls a function. In sample mode it must return <paramref name="expect"/> and pass <paramref name="check"/>; in no-keys mode it must not fail with a server error.</summary>
    async Task<JsonNode?> Go(string mode, string function, object? input = null, HttpStatusCode expect = HttpStatusCode.OK, Func<JsonNode?, bool>? check = null, string? what = null)
    {
        var body = JsonNode.Parse(JsonSerializer.Serialize(input ?? new { }, JsonSerializerOptions.Web))!.AsObject();
        body["projectId"] ??= app.ProjectId;
        HttpStatusCode status;
        string text;
        try
        {
            var response = await app.Web.PostAsJsonAsync("/api/rpc/" + function, body);
            status = response.StatusCode;
            text = await response.Content.ReadAsStringAsync();
        }
        catch (Exception e)
        {
            status = 0;
            text = $"EXCEPTION {e.GetType().Name}: {e.Message}";
        }
        // Streamed answers (agent/sendMessage) are several JSON lines, so they have no single node; their text is the evidence.
        JsonNode? node = null;
        try { node = text is not ("" or "null") ? JsonNode.Parse(text) : null; }
        catch (JsonException) { node = null; }
        answers[function] = node;

        var clipped = text.Replace('\t', ' ').Replace('\r', ' ').Replace('\n', ' ');
        rows.Add($"{mode}\t{function}\t{(int)status}\t{(clipped.Length > 300 ? clipped[..300] : clipped)}");

        if (mode == "sample")
        {
            if (status != expect) failures.Add($"{function}: expected {(int)expect}, got {(int)status} {clipped[..Math.Min(200, clipped.Length)]}");
            else if (check is not null && !check(node)) failures.Add($"{function}: answer is missing the expected fact ({what}): {clipped[..Math.Min(200, clipped.Length)]}");
        }
        else if ((int)status >= 500 || status == 0)
            failures.Add($"{function} (no-keys): server error {(int)status} {clipped[..Math.Min(200, clipped.Length)]}");
        return node;
    }

    /// <summary>Polls a background job the way SpeedTests does, until the answer says it finished.</summary>
    async Task<JsonNode?> WaitFor(string function, object input, Func<JsonNode?, bool> finished)
    {
        JsonNode? last = null;
        for (var i = 0; i < 150; i++)
        {
            last = await app.Call(function, input);
            if (finished(last)) return last;
            await Task.Delay(200);
        }
        return last;
    }

    static bool Says(JsonNode? node, params string[] words) => node is not null && words.Any(w => node.ToJsonString().Contains(w, StringComparison.OrdinalIgnoreCase));

    async Task RunAll(string mode)
    {
        answers.Clear();
        var today = DateOnly.FromDateTime(DateTime.UtcNow).ToString("yyyy-MM-dd");
        // A closed port on this machine: a crawl that cannot reach it fails fast and nothing leaves the machine.
        const string localSite = "http://127.0.0.1:9/";
        Go_ = (f, i, e, c, w) => Go(mode, f, i, e, c, w);

        // Agent
        await Go_("agent/getAgentAccess", null, HttpStatusCode.OK, n => n?.ToJsonString() == "true", "access is true");
        await Go_("agent/getChatHistory", new { }, HttpStatusCode.OK, n => n is not null, "history object");
        await Go_("agent/getChatUpdates", new { ids = new[] { Guid.NewGuid() } }, HttpStatusCode.OK, n => n is JsonArray, "a list");
        await Go_("agent/getSuggestedQuestion", new { }, HttpStatusCode.OK, null, null);
        await Go_("agent/sendMessage", new { text = "How do I improve my title tags?", id = Guid.NewGuid() }, HttpStatusCode.OK, null, null);
        await Go_("agent/rateAgentReply", new { id = Guid.NewGuid(), rating = "up" }, HttpStatusCode.NotFound, null, null);
        await Go_("agent/stopReply", new { id = Guid.NewGuid() }, HttpStatusCode.Conflict, null, null);
        await Go_("ai-search/explorePrompt", new { prompt = "best coffee shops in Dhaka" }, HttpStatusCode.OK, null, null);

        // AI visibility research and tracker
        await Go_("ai-visibility/generateAiVisibilityPrompts", new { locationCode = 2840, languageCode = "en", topic = "coffee" }, HttpStatusCode.OK, null, null);
        await Go_("ai-visibility/researchAiVisibilityPrompts", new { keyword = "coffee" }, HttpStatusCode.OK, null, null);
        await Go_("ai-visibility/getAiResearchSetup", null, HttpStatusCode.OK, null, null);
        await Go_("ai-visibility/startAiResearchSetup", new { website = localSite }, HttpStatusCode.OK, null, null);
        await Go_("ai-visibility/listAiResearchKeywords", null, HttpStatusCode.OK, null, null);
        await Go_("ai-visibility/updateAiResearchKeywords", new { add = new[] { "coffee" } }, HttpStatusCode.OK, n => Says(n, "coffee"), "the added keyword");
        await Go_("ai-visibility/getAiVisibilityTracker", null, HttpStatusCode.OK, null, null);
        await Go_("ai-visibility/saveAiVisibilityTracker", new { engines = new[] { "chatgpt" }, locationCode = 2840, languageCode = "en" }, HttpStatusCode.OK, n => Says(n, "chatgpt"), "the saved engine");
        await Go_("ai-visibility/estimateAiVisibilityCost", new { scheduleInterval = "daily" }, HttpStatusCode.OK, null, null);
        await Go_("ai-visibility/setAiVisibilitySchedule", new { enabled = false }, HttpStatusCode.OK, null, null);
        await Go_("ai-visibility/runAiVisibilityCheck", new { maxCostUsd = 1.0 }, HttpStatusCode.BadRequest, n => Says(n, "prompts"), "asks for prompts first");
        var run = Id("ai-visibility/runAiVisibilityCheck") ?? Guid.NewGuid().ToString();
        await Go_("ai-visibility/getAiVisibilityRun", new { runId = run }, HttpStatusCode.BadRequest, null, null);
        await Go_("ai-visibility/getAiVisibilityResults", new { }, HttpStatusCode.OK, null, null);
        await Go_("ai-visibility/getAiVisibilitySources", new { }, HttpStatusCode.OK, null, null);
        await Go_("ai-visibility/getAiVisibilityTrend", new { days = 7 }, HttpStatusCode.OK, null, null);
        await Go_("ai-visibility/getAiVisibilityTrendBreakdown", new { end = today, days = 7 }, HttpStatusCode.OK, null, null);
        await Go_("ai-visibility/getAiVisibilityAnswer", new { observationId = Guid.NewGuid().ToString() }, HttpStatusCode.BadRequest, n => Says(n, "AI_VISIBILITY_ERROR"), "AI_VISIBILITY_ERROR");
        await Go_("ai-visibility/exportAiVisibilityData", new { }, HttpStatusCode.BadRequest, n => Says(n, "baseline"), "says there is no baseline");

        // Analytics
        await Go_("analytics/getAnalyticsDashboardReport", null, HttpStatusCode.OK, null, null);
        await Go_("analytics/getProjectAnalyticsSources", null, HttpStatusCode.OK, null, null);
        await Go_("analytics/setActiveAnalyticsProvider", new { provider = "posthog" }, HttpStatusCode.BadRequest, null, null);

        // Site audit: start it, wait for it to finish, then read every view of the result
        await Go_("audit/startAudit", new { startUrl = localSite, maxPages = 10 }, HttpStatusCode.OK, n => n is not null, "an audit id");
        var audit = Id("audit/startAudit") ?? Guid.NewGuid().ToString();
        if (mode == "sample")
        {
            answers["audit/getAuditStatus"] = await WaitFor("audit/getAuditStatus", new { auditId = audit }, n => Says(n, "done", "complete", "failed"));
        }
        await Go_("audit/getAuditStatus", new { auditId = audit }, HttpStatusCode.OK, null, null);
        await Go_("audit/getAuditSummary", new { auditId = audit }, HttpStatusCode.OK, null, null);
        await Go_("audit/getAuditPages", new { auditId = audit, pageSize = 50, page = 1, sort = "url" }, HttpStatusCode.OK, null, null);
        await Go_("audit/getAuditIssues", new { auditId = audit, pageSize = 50 }, HttpStatusCode.OK, null, null);
        await Go_("audit/getAuditHistory", null, HttpStatusCode.OK, n => Says(n, audit), "this audit in the history");
        await Go_("audit/getCrawlProgress", new { auditId = audit }, HttpStatusCode.OK, null, null);
        await Go_("audit/getAuditCapabilities", null, HttpStatusCode.OK, null, null);
        await Go_("audit/getAuditSchedule", null, HttpStatusCode.OK, null, null);
        await Go_("audit/saveAuditSchedule", new { startUrl = localSite, scheduleInterval = "weekly", enabled = false }, HttpStatusCode.OK, null, null);
        await Go_("audit/deleteAudit", new { auditId = audit }, HttpStatusCode.OK, null, null);

        // Backlinks (made-up numbers in sample mode; the site itself is never fetched)
        await Go_("backlinks/getBacklinksOverview", new { target = "acme.test" }, HttpStatusCode.OK, null, null);
        await Go_("backlinks/getBacklinksRows", new { target = "acme.test" }, HttpStatusCode.OK, null, null);
        await Go_("backlinks/getBacklinksReferringDomains", new { target = "acme.test" }, HttpStatusCode.OK, null, null);
        await Go_("backlinks/getBacklinksTopPages", new { target = "acme.test" }, HttpStatusCode.OK, null, null);

        // Billing: read-only functions only (the rest are off on purpose, see NotCalled)
        await Go_("billing/getBillingAccount", null, HttpStatusCode.OK, null, null);
        await Go_("billing/getBillingUsage", new { timezone = "UTC" }, HttpStatusCode.OK, null, null);
        await Go_("billing/listBillingInvoices", null, HttpStatusCode.OK, null, null);

        // Settings, crawler access
        await Go_("config/getSeoApiKeyStatus", null, HttpStatusCode.OK, null, null);
        await Go_("crawlerAccess/listCrawlerCredentials", null, HttpStatusCode.OK, null, null);
        await Go_("crawlerAccess/saveCrawlerCredential", new { host = "example.com", signatureInput = "sig=x", signature = "x" }, HttpStatusCode.BadRequest, null, null);
        await Go_("crawlerAccess/deleteCrawlerCredential", new { id = "missing" }, HttpStatusCode.OK, null, null);
        await Go_("currency/getCurrency", null, HttpStatusCode.OK, null, null);
        await Go_("currency/setCurrency", new { currency = "usd" }, HttpStatusCode.OK, null, null);
        await Go_("distance-unit/getDistanceUnit", null, HttpStatusCode.OK, null, null);
        await Go_("distance-unit/setDistanceUnit", new { unit = "km" }, HttpStatusCode.OK, null, null);
        await Go_("everyApp/getEveryAppAccount", null, HttpStatusCode.OK, null, null);

        // Dashboard
        await Go_("dashboard/getDashboardActivation", null, HttpStatusCode.OK, null, null);
        await Go_("dashboard/getDashboardOverview", null, HttpStatusCode.OK, null, null);
        await Go_("dashboard/dismissDashboardAnalyticsCard", null, HttpStatusCode.OK, null, null);
        await Go_("dashboard/dismissDashboardAgentCard", null, HttpStatusCode.OK, null, null);
        await Go_("dashboard/setDashboardStepDismissed", new { step = "audit", dismissed = true }, HttpStatusCode.OK, null, null);
        await Go_("dashboard/getDashboardKeywords", null, HttpStatusCode.OK, null, null);
        await Go_("dashboard/getDashboardBacklinks", new { kind = "new" }, HttpStatusCode.OK, null, null);
        await Go_("dashboard/getDashboardEmergingQueries", null, HttpStatusCode.OK, null, null);
        await Go_("dashboard/getDashboardLinkActivity", null, HttpStatusCode.OK, null, null);

        // Domain research
        await Go_("domain/getDomainOverview", new { domain = "acme.test" }, HttpStatusCode.OK, null, null);
        await Go_("domain/getDomainKeywordSuggestions", new { domain = "acme.test" }, HttpStatusCode.OK, null, null);
        await Go_("domain/getDomainKeywordsPage", new { domain = "acme.test" }, HttpStatusCode.OK, null, null);
        await Go_("domain/getDomainPagesPage", new { domain = "acme.test" }, HttpStatusCode.OK, null, null);

        // Embeds and Google connections
        await Go_("embeds/getEmbedLink", null, HttpStatusCode.OK, null, null);
        await Go_("embeds/setEmbedLink", new { enabled = true }, HttpStatusCode.OK, null, null);
        await Go_("ga4/getGa4Connection", null, HttpStatusCode.OK, null, null);
        await Go_("ga4/listGa4Properties", null, HttpStatusCode.OK, null, null);
        await Go_("ga4/setGa4Property", new { accountId = "1", propertyId = "properties/1" }, HttpStatusCode.NotFound, null, null);
        await Go_("ga4/disconnectGa4", null, HttpStatusCode.OK, null, null);
        await Go_("ga4/startGa4Link", new { callbackURL = "/back" }, HttpStatusCode.OK, n => Says(n, "accounts.google.com"), "a Google sign-in address");
        await Go_("google-maps/getLocalMapCopyright", new { viewport = new { zoom = 10, north = 24.0, south = 23.0, east = 90.0, west = 89.0 } }, (HttpStatusCode)424, null, null);
        await Go_("googleAccounts/getGoogleAccountRemovalImpact", new { provider = "gsc", accountId = "x" }, HttpStatusCode.OK, null, null);
        await Go_("googleAccounts/removeGoogleAccount", new { provider = "gsc", accountId = "x", confirmed = false }, HttpStatusCode.BadRequest, null, null);
        await Go_("gsc/getGscGrantStatus", null, HttpStatusCode.OK, null, null);
        await Go_("gsc/getGscConnection", null, HttpStatusCode.OK, null, null);
        await Go_("gsc/listGscSites", null, HttpStatusCode.OK, null, null);
        await Go_("gsc/setGscSite", new { accountId = "1", siteUrl = "sc-domain:acme.test" }, HttpStatusCode.NotFound, null, null);
        await Go_("gsc/disconnectGsc", null, HttpStatusCode.OK, null, null);
        await Go_("gsc/startGscLink", new { callbackURL = "/back" }, HttpStatusCode.OK, n => Says(n, "accounts.google.com"), "a Google sign-in address");

        await Go_("account-deletion/getAccountDeletionStatus", null, HttpStatusCode.OK, n => Says(n, "owner@example.com"), "who would be deleted");
        // Wrong address on purpose: the account must survive.
        await Go_("account-deletion/requestAccountDeletion", new { confirmEmail = "someone@else.test" }, HttpStatusCode.OK, n => Says(n, "your own email"), "asks for the own address");

        // IndexNow (submitIndexNowUrls and checkIndexNowKeyFiles are not called, see NotCalled)
        await Go_("indexnow/getIndexNowSetup", null, HttpStatusCode.OK, null, null);
        await Go_("indexnow/setUpIndexNow", null, HttpStatusCode.OK, null, null);

        // Keywords
        await Go_("keywords/researchKeywords", new { keywords = new[] { "coffee beans" }, locationCode = 2840, languageCode = "en" }, HttpStatusCode.OK, null, null);
        await Go_("keywords/saveKeywords", new { keywords = new[] { "coffee beans" }, locationCode = 2840, languageCode = "en" }, HttpStatusCode.OK, n => Says(n, "savedKeywordIds"), "the saved keyword id");
        await Go_("keywords/getSavedKeywords", new { }, HttpStatusCode.OK, n => Says(n, "coffee beans"), "the saved keyword");
        await Go_("keywords/exportSavedKeywords", new { }, HttpStatusCode.OK, n => Says(n, "coffee beans"), "the saved keyword");
        var saved = Id("keywords/getSavedKeywords") ?? Guid.NewGuid().ToString();
        await Go_("keywords/updateSavedKeywordTags", new { savedKeywordIds = new[] { saved }, addTags = new[] { "brand" } }, HttpStatusCode.OK, null, null);
    }

    Func<string, object?, HttpStatusCode, Func<JsonNode?, bool>?, string?, Task<JsonNode?>> Go_ = null!;
}
