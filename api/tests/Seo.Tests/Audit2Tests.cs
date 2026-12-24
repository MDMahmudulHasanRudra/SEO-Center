using System.Net;
using System.Net.Http.Json;
using System.Text.Json.Nodes;
using Microsoft.AspNetCore.Hosting;
using Microsoft.EntityFrameworkCore;
using Seo.Api.Core;
using Seo.Api.Data;
using Seo.Api.Features;
using Seo.Api.Jobs;

namespace Seo.Tests;

/// <summary>Calls every function in functions.tsv lines 105-208 with sample data on, and checks each answer.</summary>
public class Audit2Tests(App app) : IClassFixture<App>
{
    [Fact]
    public async Task Sample_data_on() => await Audit2Walk.Run(app, sample: true);
}

/// <summary>The same calls with the DataForSEO and AI keys left empty; each call must give its expected refusal.</summary>
public class Audit2EmptyKeysTests(EmptyKeysApp app) : IClassFixture<EmptyKeysApp>
{
    [Fact]
    public async Task Keys_empty() => await Audit2Walk.Run(app, sample: false);
}

public class EmptyKeysApp : App
{
    protected override void ConfigureWebHost(IWebHostBuilder builder)
    {
        base.ConfigureWebHost(builder);
        builder.UseSetting("DataForSeo:ApiKey", "").UseSetting("OpenRouter:ApiKey", "");
    }
}

/// <summary>The status and the fact a call must give. Fact checks one thing the answer must contain.</summary>
public sealed record Want(int Status, string? Code = null, Func<JsonNode?, bool>? Fact = null);

public static class Audit2Walk
{
    static Want Ok(Func<JsonNode?, bool>? fact = null) => new(200, null, fact);
    static Want Err(int status, string code) => new(status, code);
    static readonly Want DataForSeo = new(502, "DATAFORSEO_AUTH_FAILED");
    static readonly Want NoAi = new(424, "AUTH_CONFIG_MISSING");

    static JsonNode? G(JsonNode? node, string key) => node is JsonObject o ? o[key] : null;
    static string? S(JsonNode? node, string key) => G(node, key) is { } n ? (n is JsonValue v && v.TryGetValue<string>(out var text) ? text : n.ToJsonString()) : null;
    static JsonArray? Arr(JsonNode? node, string? key = null) => (key is null ? node : G(node, key)) as JsonArray;
    static bool Has(JsonNode? node, string? key, string value) => Arr(node, key)?.Any(x => S(x, "id") == value || S(x, "name") == value) == true;
    static bool Empty(JsonNode? node) => Arr(node)?.Count == 0;
    static bool NotNull(JsonNode? node) => node is not null;

    public static async Task Run(App app, bool sample)
    {
        var mode = sample ? "sample" : "empty";
        var rows = new List<string>();
        var failures = new List<string>();
        var db = app.Get<SeoDb>();

        async Task<JsonNode?> Hit(string fn, object? input, Want want, Want? emptyWant = null)
        {
            var expect = sample || emptyWant is null ? want : emptyWant;
            try
            {
                var (status, body) = await app.Try(fn, input);
                var text = body.ToJsonString().Replace('\t', ' ').Replace('\n', ' ');
                rows.Add($"{mode}\t{fn}\t{(int)status}\t{(text.Length > 300 ? text[..300] : text)}");
                var code = S(body, "code");
                var good = (int)status == expect.Status && (expect.Code is null || code == expect.Code) && (expect.Fact is null || expect.Fact(body));
                if (!good) failures.Add($"{fn}: expected {expect.Status} {expect.Code} got {(int)status} {code} {text[..Math.Min(200, text.Length)]}");
                return status == HttpStatusCode.OK ? body : null;
            }
            catch (Exception e)
            {
                failures.Add($"{fn}: {e.GetType().Name} {e.Message}");
                return null;
            }
        }

        var project = await db.Projects.AsNoTracking().SingleAsync(p => p.Id == app.ProjectId);
        var status0 = await Hit("notifications/getNotificationStatus", null, Ok(b => S(b, "unread") is not null));
        var userId = S(status0, "userId") ?? "";
        var org = await Hit("organization/getOrganizationContext", null, Ok(b => S(b, "role") == "owner"));
        var orgId = S(org, "organizationId") ?? "";

        // Projects
        await Hit("projects/getProjects", null, Ok(b => Has(b, null, "Acme")));
        var spare = S(await Hit("projects/createProject", new { name = "Spare", domain = "spare.test" }, Ok(b => S(b, "name") == "Spare")), "id");
        await Hit("projects/updateProject", new { name = "Acme Ltd", domain = "acme.test" }, Ok(b => S(b, "name") == "Acme Ltd"));
        await Hit("projects/saveOnboardingWebsite", new { domain = "acme.test", locationCode = 2840, languageCode = "en" }, Ok(b => S(b, "domain") == "acme.test"));
        await Hit("projects/getArchivedProjects", null, Ok(Empty));
        await Hit("projects/archiveProject", new { projectId = spare }, Ok(b => S(b, "success") == "true"));
        await Hit("projects/getArchivedProjects", null, Ok(b => Has(b, null, "Spare")));
        await Hit("projects/restoreProject", new { archivedProjectId = spare }, Ok(b => S(b, "success") == "true"));
        await Hit("projects/archiveProject", new { projectId = spare }, Ok(b => S(b, "success") == "true"));
        await Hit("projects/deleteArchivedProject", new { archivedProjectId = spare }, Ok(b => S(b, "success") == "true"));
        await Hit("projects/getArchivedProjects", null, Ok(Empty));
        await Hit("projects/getProjectAccess", new { projectId = app.ProjectId }, Ok(b => S(b, "id") == app.ProjectId));
        await Hit("projects/rememberLastProject", null, Ok());

        // Project context and website
        await Hit("projectContext/getProjectContext", null, Ok(b => G(b, "missingSections") is not null));
        await Hit("projectContext/saveProjectGoal", new { goal = "Grow organic sign-ups" }, Ok());
        await Hit("projectContext/updateProjectContext", new { updates = new[] { new { brandName = "Acme" } } }, Ok(b => S(b, "brandName") == "Acme"));
        await Hit("projectWebsite/saveProjectWebsiteSetup", new { name = "Acme", domain = "acme.test", overview = "We sell shoes online.", competitors = Array.Empty<object>() }, Ok(b => S(b, "brandName") == "Acme"));

        // Settings, onboarding, terms, workspace
        await Hit("product-updates/setProductUpdatesOptIn", new { optIn = true }, Ok());
        await Hit("onboarding/saveOnboardingAnswers", new { workFor = "myself", foundVia = "search", completed = true }, Ok(b => S(b, "ok") == "true"));
        await Hit("onboarding/getOnboardingAnswers", null, Ok(b => S(G(b, "answers"), "workFor") == "myself"));
        await Hit("onboarding/dismissGscNudge", null, Ok(b => S(b, "ok") == "true"));
        await Hit("onboarding/dismissSidebarNotice", null, Ok(NotNull));
        await Hit("onboarding/getOnboardingAgent", null, Ok());
        await Hit("terms/acceptTermsUpdate", null, Ok());
        await Hit("workspace/getWorkspaceMergeStatus", null, Ok(b => S(b, "legacyWorkspaceCount") == "0"));
        await Hit("workspace/mergeLegacyWorkspaces", null, Ok(b => S(b, "mergedWorkspaceCount") == "0"));

        // Notifications: a notification only exists after a background job writes one, so no id is sent here.
        await Hit("notifications/getNotifications", new { }, Ok(b => Arr(b, "items") is not null));
        await Hit("notifications/markNotificationsRead", new { }, Err(400, "VALIDATION_ERROR"));

        // Team: a second person joins through an invitation, then access and ownership are changed.
        await Hit("organization/getOrganizationContext", null, Ok(b => S(b, "role") == "owner"));
        await Hit("organization/getTeam", null, Ok(b => Arr(b, "members") is { Count: 1 }));
        await Hit("organization/switchOrganization", new { organizationId = orgId }, Ok(b => S(b, "organizationId") == orgId));
        await Hit("organization/switchToProjectOrganization", new { projectId = app.ProjectId }, Ok(b => S(b, "organizationId") == orgId));
        var invitation = S(await Hit("organization/sendTeamInvitation", new { email = "member@example.com", projectIds = new[] { app.ProjectId } }, Ok(b => S(b, "invitationId") is { Length: > 0 })), "invitationId");
        var invitee = app.CreateClient(new() { AllowAutoRedirect = false });
        var joined = false;
        if (invitation is not null)
        {
            var signUp = await invitee.PostAsJsonAsync("/api/auth/sign-up/email", new { email = "member@example.com", password = "correct horse battery", name = "Member" });
            var signIn = await invitee.PostAsJsonAsync("/api/auth/sign-in/email", new { email = "member@example.com", password = "correct horse battery" });
            var accept = await invitee.PostAsJsonAsync("/api/auth/organization/accept-invitation", new { invitationId = invitation });
            joined = signUp.IsSuccessStatusCode && signIn.IsSuccessStatusCode && accept.IsSuccessStatusCode;
            if (!joined) failures.Add($"accept-invitation: sign-up {(int)signUp.StatusCode}, sign-in {(int)signIn.StatusCode}, accept {(int)accept.StatusCode}");
        }
        var teamAfter = await Hit("organization/getTeam", null, Ok(b => Arr(b, "members") is { Count: 2 }));
        var memberId = Arr(teamAfter, "members")?.Select(m => S(m, "role") == "member" ? S(m, "id") : null).FirstOrDefault(id => id is not null);
        await Hit("organization/setMemberAccess", new { memberId, projectIds = new[] { app.ProjectId } }, Ok());

        // MCP connections and Stripe
        await Hit("mcp-connections/getMcpConsentRequest", new { query = "client_id=x" }, Err(400, "VALIDATION_ERROR"));
        await Hit("mcp-connections/getMcpConsentPrompt", null, Ok());
        await Hit("mcp-connections/listMcpConnections", null, Ok(Empty));
        await Hit("mcp-connections/revokeMcpConnection", new { kind = "mcp", grantId = (string?)null }, Err(404, "NOT_FOUND"));
        await Hit("stripe-projects/getStripeProjectsLoginAccount", null, Ok());

        // Places
        await Hit("serp-locations/searchSerpLocations", new { query = "london", countryCode = "GB" }, Ok(b => b is JsonArray), DataForSeo);
        await Hit("serp-locations/prewarmSerpLocations", new { countryCode = "GB" }, Ok(b => S(b, "warmed") == "true"), DataForSeo);

        // Keywords: research, saved keywords, tags
        await Hit("keywords/getSerpAnalysis", new { keyword = "running shoes", locationCode = 2840, languageCode = "en", depth = 10 }, Ok(b => S(b, "requestedKeyword") == "running shoes" && Arr(b, "items") is { Count: > 0 }), DataForSeo);
        await Hit("keywords/getKeywordSuggestions", null, Ok(b => Arr(b, "suggestions") is not null));
        await Hit("keywords/generateKeywordSuggestions", null, Ok(), NoAi);
        await Hit("keywords/getKeywordSuggestions", null, Ok(b => sample ? Arr(b, "suggestions") is { Count: > 0 } : Arr(b, "suggestions") is { Count: 0 }));
        await Hit("keywords/saveKeywords", new { keywords = new[] { "running shoes", "trail shoes" }, locationCode = 2840, languageCode = "en", tags = new[] { "shoes" } }, Ok(b => Arr(b, "savedKeywordIds") is { Count: 2 }));
        var savedRows = await Hit("keywords/getSavedKeywords", null, Ok(b => Arr(b, "rows") is { Count: > 0 }));
        var savedId = Arr(savedRows, "rows")?.Select(r => S(r, "id")).FirstOrDefault();
        var tagId = Arr(savedRows, "rows")?.Select(r => Arr(r, "tags")?.Select(t => S(t, "id")).FirstOrDefault()).FirstOrDefault(id => id is not null);
        await Hit("keywords/refreshSavedKeywordMetrics", new { savedKeywordIds = new[] { savedId } }, Ok(b => S(b, "updated") == "1"), DataForSeo);
        var tag = await Hit("keywords/updateSavedKeywordTag", new { tagId, name = "footwear", color = "sky" }, Ok(b => S(G(b, "tag"), "name") == "footwear"));
        var newTagId = S(G(tag, "tag"), "id") ?? tagId;
        await Hit("keywords/deleteSavedKeywordTag", new { tagId = newTagId }, Err(409, "CONFLICT"));
        await Hit("keywords/removeSavedKeywords", new { savedKeywordIds = new[] { savedId } }, Ok(b => S(b, "deletedCount") == "1"));

        // Lighthouse: a real result needs a finished site audit, which this test does not run (see the doc)
        await Hit("lighthouse/getAuditLighthouseIssues", new { resultId = "no-such-result" }, Err(404, "NOT_FOUND"));
        await Hit("lighthouse/exportAuditLighthouseIssues", new { resultId = "no-such-result", mode = "full" }, Err(404, "NOT_FOUND"));

        // Local SEO
        var lookup = await Hit("local-seo/lookupLocalBusiness", new { query = "Acme Coffee", locationName = "London, United Kingdom" }, Ok(b => G(Arr(b)?.FirstOrDefault(), "business") is not null), DataForSeo);
        var listing = G(Arr(lookup)?.FirstOrDefault(), "business");
        var trackerId = S(await Hit("local-seo/createLocalTracker", new { business = new { title = "Acme Coffee", cid = S(listing, "cid"), placeId = S(listing, "placeId"), latitude = 51.5, longitude = -0.12 }, keywords = new[] { "coffee" }, gridSize = 3, spacingKm = 1.0, scheduleInterval = "manual" }, Ok(b => S(b, "title") == "Acme Coffee"), Err(400, "VALIDATION_ERROR")), "id") ?? Guid.NewGuid().ToString();
        var localMissing = sample ? null : Err(400, "VALIDATION_ERROR");
        await Hit("local-seo/listLocalTrackers", null, Ok(b => sample ? Has(b, null, trackerId) : Arr(b) is not null));
        await Hit("local-seo/getLocalTracker", new { trackerId }, Ok(b => S(G(b, "tracker"), "title") == "Acme Coffee"), localMissing);
        await Hit("local-seo/updateLocalKeywords", new { trackerId, keywords = new[] { "coffee shop" } }, Ok(), localMissing);
        await Hit("local-seo/updateLocalSettings", new { trackerId, area = new { gridSize = 3, spacingKm = 1.0, latitude = 51.5, longitude = -0.12 }, schedule = new { interval = "weekly" } }, Ok(), localMissing);
        await Hit("local-seo/getScheduledLocalChecksPaused", null, Ok(b => b?.ToJsonString() == "false"));
        var check = await Hit("local-seo/startLocalCheck", new { trackerId, requestId = Guid.NewGuid(), maxCostCredits = 100 }, Ok(b => S(b, "trackerId") == trackerId), localMissing);
        var checkId = S(check, "id");
        // While the check is still queued, deleting must say why it did not happen.
        await Hit("local-seo/deleteLocalTracker", new { trackerId }, Ok(b => S(b, "deleted") == "false" && (S(b, "reason") ?? "").Contains("still running")), localMissing);
        if (sample && checkId is not null)
        {
            try
            {
                await app.Get<LocalRankJob>().RunNow(checkId);
                var scanId = await db.LocalRankScans.AsNoTracking().Where(s => s.CheckId == checkId).Select(s => s.Id).FirstOrDefaultAsync();
                await Hit("local-seo/getLocalScan", new { scanId }, Ok(b => S(G(b, "scan"), "trackerId") == trackerId));
            }
            catch (Exception e) { failures.Add($"local check run: {e.Message}"); }
        }
        else await Hit("local-seo/getLocalScan", new { scanId = Guid.NewGuid() }, Err(400, "VALIDATION_ERROR"));
        await Hit("local-seo/deleteLocalTracker", new { trackerId }, Ok(b => S(b, "deleted") == "true"), localMissing);
        await Hit("local-seo/listLocalTrackers", null, Ok(b => !Has(b, null, trackerId)));

        // Rank tracking
        var config = await Hit("rank-tracking/createRankTrackingConfig", new { domain = "acme.test", locationCode = 2840, languageCode = "en", locationName = "United States", devices = "both", serpDepth = 10 }, Ok(b => S(b, "domain") == "acme.test"));
        var configId = S(config, "id");
        await Hit("rank-tracking/getRankTrackingConfigs", null, Ok(b => Has(b, null, configId ?? "")));
        await Hit("rank-tracking/getRankTrackingConfigSummaries", null, Ok(b => Has(b, null, configId ?? "")));
        await Hit("rank-tracking/getScheduledRankChecksPaused", null, Ok(b => b?.ToJsonString() == "false"));
        await Hit("rank-tracking/updateRankTrackingConfig", new { configId, domain = "acme.test", serpDepth = 20 }, Ok(b => S(b, "success") == "true"));
        var added = await Hit("rank-tracking/addTrackingKeywords", new { configId, keywords = new[] { "running shoes", "trail shoes", "delete me" } }, Ok(b => S(b, "added") == "3"));
        var addedIds = Arr(added, "addedIds")?.Select(x => x?.ToString()).ToList() ?? [];
        await Hit("rank-tracking/setTrackingKeywordsPinned", new { configId, keywordIds = new[] { addedIds.FirstOrDefault() }, pinned = true }, Ok(b => S(b, "updated") == "1"));
        await Hit("rank-tracking/removeTrackingKeywords", new { configId, keywordIds = new[] { addedIds.ElementAtOrDefault(2) } }, Ok(b => S(b, "removed") == "1"));
        await Hit("rank-tracking/refreshTrackingKeywordMetrics", new { configId }, Ok(b => S(b, "updated") is not null), DataForSeo);
        await Hit("rank-tracking/estimateRankCheckCost", new { configId }, Ok(b => S(b, "keywordCount") == "2"));
        await Hit("rank-tracking/previewRankCheckCost", new { configId, locationCode = 2840, devices = "both", serpDepth = 10 }, Ok(b => S(b, "keywordCount") == "2"));
        await Hit("rank-tracking/triggerRankCheck", new { configId, maxCostCredits = 100 }, Ok(b => G(b, "ok") is not null));
        var run = await Hit("rank-tracking/getLatestRankRun", new { configId }, Ok(b => S(b, "status") is not null));
        var runId = S(run, "id");
        if (sample && runId is not null)
        {
            // Run the queued check to the end, the same way the background job does.
            try
            {
                await app.Get<RankCheckJob>().Start(runId, null);
                await app.Get<RankCheckJob>().Collect(runId);
            }
            catch (Exception e) { failures.Add($"rank check run: {e.Message}"); }
        }
        await Hit("rank-tracking/getLatestRankRun", new { configId }, Ok(b => S(b, "status") is not null));
        await Hit("rank-tracking/getLatestRankResults", new { configId, comparePeriod = "7d" }, sample ? Ok(b => Arr(b, "rows") is { Count: 2 }) : Ok(b => Arr(b, "rows") is not null));
        var keywordId = addedIds.FirstOrDefault();
        await Hit("rank-tracking/getRankKeywordHistory", new { configId, trackingKeywordId = keywordId, sinceDays = 365 }, sample ? Ok(b => Arr(b) is { Count: > 0 }) : Ok(b => Arr(b) is not null));
        await Hit("rank-tracking/getRankConfigTrend", new { configId, device = "desktop", sinceDays = 365 }, Ok(b => Arr(b) is not null));
        await Hit("rank-tracking/getRankPositionMatrix", new { configId, device = "desktop", runLimit = 12 }, Ok());

        // Reports: created the way the assistant saves one, then shared, unshared and deleted here
        var user = await db.Users.AsNoTracking().SingleAsync(u => u.Id == userId);
        var reportId = "";
        try
        {
            var ctx = new Ctx(userId, user.Email, orgId, "owner", project);
            reportId = (await app.Get<Reports>().Save(ctx, new Reports.Draft(null, "Monthly report", "Summary", "<html><body><h1>Report</h1></body></html>", null, null), "Owner")).ReportId;
        }
        catch (Exception e) { failures.Add($"create report: {e.Message}"); }
        await Hit("reports/listReports", new { limit = 20, offset = 0 }, Ok(b => Arr(b, "reports") is not null && Has(G(b, "reports"), null, reportId)));
        await Hit("reports/getReport", new { reportId }, Ok(b => S(b, "title") == "Monthly report" && S(b, "shareToken") is null));
        await Hit("reports/shareReport", new { reportId }, Ok());
        await Hit("reports/getReport", new { reportId }, Ok(b => S(b, "shareToken") is not null));
        await Hit("reports/unshareReport", new { reportId }, Ok());
        await Hit("reports/getReport", new { reportId }, Ok(b => S(b, "shareToken") is null));
        await Hit("reports/deleteReport", new { reportId }, Ok());
        await Hit("reports/getReport", new { reportId }, Err(404, "NOT_FOUND"));

        var template = await Hit("reportTemplates/saveReportTemplate", new { name = "Monthly", description = "Summary", instructions = "Keep it short" }, Ok(b => S(b, "templateId") is { Length: > 0 }));
        var templateId = S(template, "templateId") ?? "";
        await Hit("reportTemplates/listReportTemplates", null, Ok(b => Arr(b, "templates") is not null && Has(G(b, "templates"), null, templateId)));
        await Hit("reportTemplates/deleteReportTemplate", new { templateId }, Ok(b => S(b, "templateId") == templateId));
        await Hit("reportTemplates/listReportTemplates", null, Ok(b => !Has(G(b, "templates"), null, templateId)));

        // Search performance: Search Console is not connected in this test (ConnectionTests covers the connected answers)
        var ask = new { dateRange = "last_28_days", searchType = "web", searchScope = "overall", dimension = "query", page = 1, pageSize = 25 };
        await Hit("searchPerformance/getSearchPerformanceReport", ask, Ok(b => S(b, "connected") == "false"));
        await Hit("searchPerformance/getSearchPerformanceOpportunities", ask, Ok(b => S(b, "connected") == "false"));
        await Hit("searchPerformance/getSearchPerformanceTable", ask, Ok(b => S(b, "connected") == "false"));
        await Hit("searchPerformance/exportSearchPerformanceTable", ask, Err(424, "gsc_not_connected"));
        await Hit("searchPerformance/getSearchPerformanceChanges", ask, Ok(b => S(b, "connected") == "false"));
        await Hit("searchPerformance/getSearchPerformanceDetail", new { dateRange = "last_28_days", key = "running shoes" }, Ok(b => S(b, "connected") == "false"));

        // Wrapped: an empty answer for a new project is correct; the pages show a connect card or nothing
        await Hit("wrapped/getSeoWrapped", null, Ok());
        await Hit("wrapped/getSeoWrappedPopup", null, Ok());
        await Hit("wrapped/markSeoWrappedSeen", null, Ok(b => S(b, "ok") == "true"));

        // PostHog, Umami, Plausible: a fake server answers the analytics calls
        var host = app.ToolsUrl;
        const string key = "phx_goodkey12345";
        await Hit("posthog/listPosthogProjects", new { host, apiKey = key }, Ok());
        await Hit("posthog/connectPosthog", new { host, apiKey = key, posthogProjectId = "5" }, Ok());
        await Hit("posthog/getPosthogConnection", null, Ok());
        await Hit("posthog/disconnectPosthog", null, Ok());
        await Hit("umami/listUmamiWebsites", new { host, apiKey = key }, Ok());
        await Hit("umami/connectUmami", new { host, apiKey = key, websiteId = Guid.NewGuid(), timeZone = "UTC" }, Ok());
        await Hit("umami/getUmamiConnection", null, Ok());
        await Hit("umami/disconnectUmami", null, Ok());
        await Hit("plausible/connectPlausible", new { host, apiKey = key, siteDomain = "acme.test", timeZone = "UTC" }, Ok());
        await Hit("plausible/getPlausibleConnection", null, Ok());
        await Hit("plausible/disconnectPlausible", null, Ok());

        // Last: ownership moves to the invited member, so nothing owner-only runs after this
        if (joined && memberId is not null)
            await Hit("organization/transferOwnership", new { memberId }, Ok());
        else failures.Add("transferOwnership: no second member was made, so the call was not made");

        var file = Path.Combine(AppContext.BaseDirectory, $"audit2-{mode}.tsv");
        File.WriteAllLines(file, rows);
        Assert.True(failures.Count == 0, string.Join("\n", failures));
    }
}
