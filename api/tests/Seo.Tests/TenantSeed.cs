using System.Net;
using System.Net.Http.Json;
using System.Text.Json.Nodes;
using Microsoft.AspNetCore.Hosting;
using Microsoft.AspNetCore.TestHost;
using Microsoft.EntityFrameworkCore;
using Microsoft.Extensions.DependencyInjection;
using Npgsql;
using Seo.Api.Core;
using Seo.Api.Data;
using Seo.Api.Data.Entities;
using Seo.Api.Features;

namespace Seo.Tests;

/// <summary>
/// Organization A (the installer) with a project "victim" holding one row of everything. Every victim text holds "zzsecret"
/// and every victim id starts with "aaaaaaaa-" or "22222222-", so a leak shows in an answer and a change shows in the rows.
/// Two attackers: B, the owner of another organization, and a member of A who was given a different project.
/// </summary>
public class TenantApp : App, IAsyncLifetime
{
    public const string Victim = "aaaaaaaa-aaaa-4aaa-8aaa-000000000001", Archived = "aaaaaaaa-aaaa-4aaa-8aaa-000000000002", Share = "zzsecretzzsecretzzsecretzzsecret";
    public const string Guid1 = "22222222-2222-4222-8222-000000000001", ScanId = "22222222-2222-4222-8222-000000000002", TurnId = "22222222-2222-4222-8222-000000000003";
    public record Person(HttpClient Web, string UserId, string Email, string OrganizationId, string Role, string ProjectId);

    public Person Owner { get; private set; } = null!;
    public Person Admin { get; private set; } = null!;
    public Person Member { get; private set; } = null!;
    public Person Stranger { get; private set; } = null!;
    public string OwnerMemberId { get; private set; } = "";
    /// <summary>A membership of A that is not the owner's, so team functions cannot refuse it for that reason.</summary>
    public static string OtherMemberId { get; private set; } = "";

    class Offline : HttpMessageHandler
    {
        protected override Task<HttpResponseMessage> SendAsync(HttpRequestMessage request, CancellationToken stop) =>
            Task.FromResult(new HttpResponseMessage(HttpStatusCode.ServiceUnavailable) { Content = new StringContent("{}") });
    }

    protected override void ConfigureWebHost(IWebHostBuilder builder)
    {
        // Nothing here may reach the real internet; the named fakes of the base app still win.
        builder.ConfigureServices(s => s.ConfigureHttpClientDefaults(h => h.ConfigurePrimaryHttpMessageHandler(() => new Offline())));
        builder.UseSetting("Bing:ApiKey", "installers-bing-key");
        // The sweeps call hundreds of functions a minute as the same person; SecurityTests checks the limit itself.
        builder.UseSetting("RateLimits:Expensive", "0");
        builder.UseSetting("RateLimits:Mcp", "0");
        base.ConfigureWebHost(builder);
    }

    public T Scoped<T>(Func<IServiceProvider, T> run) { using var scope = Services.CreateScope(); return run(scope.ServiceProvider); }

    static async Task<JsonNode> Json(HttpClient web, string path, object body)
    {
        var response = await web.PostAsJsonAsync(path, body);
        var text = await response.Content.ReadAsStringAsync();
        Assert.True(response.IsSuccessStatusCode, $"{path}: {(int)response.StatusCode} {text}");
        return text is "" or "null" ? new JsonObject() : JsonNode.Parse(text)!;
    }

    async Task<Person> Join(string email, string[]? projects, bool accept)
    {
        var invitation = (string)(await Call("organization/sendTeamInvitation", new { email, projectIds = projects }))["invitationId"]!;
        var web = CreateClient(new() { AllowAutoRedirect = false });
        await Json(web, "/api/auth/sign-up/email", new { email, password = "correct horse battery", name = email.Split('@')[0] });
        await Json(web, "/api/auth/sign-in/email", new { email, password = "correct horse battery" });
        if (accept) await Json(web, "/api/auth/organization/accept-invitation", new { invitationId = invitation });
        else GiveOwnOrganization(email);
        var context = await Json(web, "/api/rpc/organization/getOrganizationContext", new { });
        var own = await web.PostAsJsonAsync("/api/rpc/projects/getProjects", new { });
        var list = JsonNode.Parse(await own.Content.ReadAsStringAsync())!.AsArray();
        var userId = Scoped(s => s.GetRequiredService<SeoDb>().Users.Single(u => u.Email == email).Id);
        return new(web, userId, email, (string)context["organizationId"]!, (string)context["role"]!, list.Count > 0 ? (string)list[0]!["id"]! : "");
    }

    // The app gives only its first person an organization. A second one can still exist (made by an older version),
    // so it is written directly here.
    void GiveOwnOrganization(string email) => Scoped(s =>
    {
        var db = s.GetRequiredService<SeoDb>();
        var user = db.Users.Single(u => u.Email == email);
        db.Organizations.Add(new() { Id = "org-stranger", Name = "Stranger", Slug = "org-stranger", CreatedAt = DateTime.UtcNow });
        db.Members.Add(new() { Id = "member-stranger", OrganizationId = "org-stranger", UserId = user.Id, Role = "owner", CreatedAt = DateTime.UtcNow });
        return db.SaveChanges();
    });

    async Task IAsyncLifetime.InitializeAsync()
    {
        await base.InitializeAsync();
        var (userId, organizationId) = Scoped(s =>
        {
            var member = s.GetRequiredService<SeoDb>().Members.Include(m => m.User).Single(m => m.User.Email == "owner@example.com");
            OwnerMemberId = member.Id;
            return (member.UserId, member.OrganizationId);
        });
        Owner = new(Web, userId, "owner@example.com", organizationId, "owner", ProjectId);
        Member = await Join("member@example.com", [ProjectId], accept: true);
        Admin = await Join("admin@example.com", null, accept: true);
        // An invitation lets B register; B does not accept it and has an organization of their own.
        Stranger = await Join("stranger@example.com", null, accept: false);
        Assert.NotEqual(organizationId, Stranger.OrganizationId);
        OtherMemberId = Scoped(s => s.GetRequiredService<SeoDb>().Members.Single(m => m.UserId == Admin.UserId).Id);
        await Seed(userId, organizationId);
    }

    async Task Seed(string user, string organization)
    {
        const string now = "2026-01-01T00:00:00.000Z", s = "zzsecret";
        using var scope = Services.CreateScope();
        var db = scope.ServiceProvider.GetRequiredService<SeoDb>();
        var time = DateTime.UtcNow;
        db.Projects.Add(new() { Id = Victim, OrganizationId = organization, Name = s + " project", Domain = s + "-a.test", BrandName = s, CreatedAt = now, LocationCode = 2840, LanguageCode = "en", AiResearchKeywords = $"[\"{s}\"]", IndexnowKey = s + "0123456789", AnalyticsProvider = "posthog" });
        db.Projects.Add(new() { Id = Archived, OrganizationId = organization, Name = s + " old", CreatedAt = now, ArchivedAt = now, LocationCode = 2840, LanguageCode = "en" });
        await db.SaveChangesAsync();

        db.Audits.Add(new() { Id = "aaaaaaaa-aaaa-4aaa-8aaa-000000000003", ProjectId = Victim, StartedByUserId = user, StartUrl = $"https://{s}-a.test/", Status = "completed", Config = """{"maxPages":10,"lighthouseStrategy":"none"}""", StartedAt = now, CompletedAt = now, Trigger = "manual" });
        db.AuditPages.Add(new() { Id = "aaaaaaaa-aaaa-4aaa-8aaa-000000000004", AuditId = "aaaaaaaa-aaaa-4aaa-8aaa-000000000003", Url = $"https://{s}-a.test/", Title = s });
        db.AuditIssues.Add(new() { Id = "aaaaaaaa-aaaa-4aaa-8aaa-000000000005", AuditId = "aaaaaaaa-aaaa-4aaa-8aaa-000000000003", PageId = "aaaaaaaa-aaaa-4aaa-8aaa-000000000004", PageUrl = $"https://{s}-a.test/", IssueType = "missing-title", Severity = "critical" });
        db.AuditLighthouseResults.Add(new() { Id = "aaaaaaaa-aaaa-4aaa-8aaa-000000000006", AuditId = "aaaaaaaa-aaaa-4aaa-8aaa-000000000003", PageId = "aaaaaaaa-aaaa-4aaa-8aaa-000000000004", Strategy = "mobile", R2Key = "site-audit/aaaaaaaa-aaaa-4aaa-8aaa-000000000001/aaaaaaaa-aaaa-4aaa-8aaa-000000000003/aaaaaaaa-aaaa-4aaa-8aaa-000000000006.json" });
        db.AuditSchedules.Add(new() { ProjectId = Victim, ScheduleInterval = "weekly", StartUrl = $"https://{s}-a.test/", Scope = "domain", MaxPages = 10, ExcludePaths = "[]", LighthouseStrategy = "none", CreatedAt = now, UpdatedAt = now });
        db.ReportTemplates.Add(new() { Id = "aaaaaaaa-aaaa-4aaa-8aaa-000000000007", ProjectId = Victim, Name = s, Description = s, Instructions = s, CreatedBy = s, CreatedByUserId = user, CreatedAt = now, UpdatedAt = now });
        db.Reports.Add(new() { Id = "aaaaaaaa-aaaa-4aaa-8aaa-000000000008", ProjectId = Victim, Title = s, Summary = s, Html = $"<html>{s}</html>", CreatedBy = s, CreatedByUserId = user, ShareToken = Share, SharedAt = now, CreatedAt = now, UpdatedAt = now, TemplateId = "aaaaaaaa-aaaa-4aaa-8aaa-000000000007" });
        db.RankTrackingConfigs.Add(new() { Id = "aaaaaaaa-aaaa-4aaa-8aaa-000000000009", ProjectId = Victim, Domain = s + "-a.test", LocationCode = 2840, LanguageCode = "en", Devices = "both", SerpDepth = 10, ScheduleInterval = "manual", IsActive = true, CreatedAt = now });
        db.RankTrackingKeywords.Add(new() { Id = "aaaaaaaa-aaaa-4aaa-8aaa-000000000010", ConfigId = "aaaaaaaa-aaaa-4aaa-8aaa-000000000009", Keyword = s, CreatedAt = now });
        db.RankCheckRuns.Add(new() { Id = "aaaaaaaa-aaaa-4aaa-8aaa-000000000011", ConfigId = "aaaaaaaa-aaaa-4aaa-8aaa-000000000009", ProjectId = Victim, Status = "completed", KeywordsTotal = 1, StartedAt = now, CompletedAt = now });
        db.RankSnapshots.Add(new() { RunId = "aaaaaaaa-aaaa-4aaa-8aaa-000000000011", TrackingKeywordId = "aaaaaaaa-aaaa-4aaa-8aaa-000000000010", Keyword = s, Device = "desktop", Position = 3, Url = $"https://{s}-a.test/", CheckedAt = now });
        db.LocalRankTrackers.Add(new() { Id = Guid1, ProjectId = Victim, Title = s, Address = s, Latitude = 1, Longitude = 1, GridSize = 3, SpacingKm = 1, LanguageCode = "en", CreatedAt = now, ScheduleInterval = "manual" });
        db.LocalRankKeywords.Add(new() { Id = "aaaaaaaa-aaaa-4aaa-8aaa-000000000012", TrackerId = Guid1, Keyword = s });
        db.LocalRankChecks.Add(new() { Id = "aaaaaaaa-aaaa-4aaa-8aaa-000000000013", ProjectId = Victim, TrackerId = Guid1, Status = "completed", CreatedAt = now, Trigger = "manual" });
        db.LocalRankScans.Add(new() { Id = ScanId, CheckId = "aaaaaaaa-aaaa-4aaa-8aaa-000000000013", ProjectId = Victim, TrackerId = Guid1, KeywordId = "aaaaaaaa-aaaa-4aaa-8aaa-000000000012", Status = "completed", CreatedAt = now });
        db.SavedKeywords.Add(new() { Id = "aaaaaaaa-aaaa-4aaa-8aaa-000000000014", ProjectId = Victim, Keyword = s, LocationCode = 2840, LanguageCode = "en", CreatedAt = now });
        db.SavedKeywordTags.Add(new() { Id = "aaaaaaaa-aaaa-4aaa-8aaa-000000000015", ProjectId = Victim, Name = s, NormalizedName = s, CreatedAt = now });
        db.CrawlerCredentials.Add(new() { Id = "aaaaaaaa-aaaa-4aaa-8aaa-000000000016", ProjectId = Victim, Host = s + "-a.test", Provider = "shopify", SignatureInput = s, Signature = s, CreatedByUserId = user, CreatedAt = now });
        db.AiTrackers.Add(new() { Id = "aaaaaaaa-aaaa-4aaa-8aaa-000000000017", ProjectId = Victim, Chatgpt = true, LocationCode = 2840, LanguageCode = "en", ScheduleInterval = "manual", CreatedAt = now });
        db.AiPrompts.Add(new() { Id = "aaaaaaaa-aaaa-4aaa-8aaa-000000000018", TrackerId = "aaaaaaaa-aaaa-4aaa-8aaa-000000000017", Topic = s, Text = s + " question", CreatedAt = now });
        db.AiRuns.Add(new() { Id = "aaaaaaaa-aaaa-4aaa-8aaa-000000000019", TrackerId = "aaaaaaaa-aaaa-4aaa-8aaa-000000000017", ProjectId = Victim, Trigger = "scheduled", Status = "completed", LocationCode = 2840, LanguageCode = "en", CreatedAt = now, CompletedAt = now });
        db.AiObservations.Add(new() { Id = "aaaaaaaa-aaaa-4aaa-8aaa-000000000020", RunId = "aaaaaaaa-aaaa-4aaa-8aaa-000000000019", PromptId = "aaaaaaaa-aaaa-4aaa-8aaa-000000000018", Engine = "chatgpt", Status = "completed", CollectedAt = now, AnswerMarkdown = s });
        db.AiSources.Add(new() { Id = "aaaaaaaa-aaaa-4aaa-8aaa-000000000021", ObservationId = "aaaaaaaa-aaaa-4aaa-8aaa-000000000020", Url = $"https://{s}-a.test/", Domain = s + "-a.test", Title = s });
        db.AgentThreads.Add(new() { Id = $"{Victim}:{user}", ProjectId = Victim, UserId = user, Title = s });
        db.AgentTurns.Add(new() { Id = TurnId, ThreadId = $"{Victim}:{user}", Question = s, Answer = s, Status = "complete", Activity = "[]", StartedAt = now, UpdatedAt = now });
        db.Notifications.Add(new() { Id = "aaaaaaaa-aaaa-4aaa-8aaa-000000000022", ProjectId = Victim, Kind = "audit", CreatedAt = Clock.NowIso(), AuditId = "aaaaaaaa-aaaa-4aaa-8aaa-000000000003", IssueType = s, AffectedPages = 1 });
        db.Apikeys.Add(new() { Id = "aaaaaaaa-aaaa-4aaa-8aaa-000000000023", ConfigId = "default", Name = s, Key = s + "-hash", ReferenceId = user, Enabled = true, CreatedAt = time, UpdatedAt = time });
        db.Invitations.Add(new() { Id = "aaaaaaaa-aaaa-4aaa-8aaa-000000000024", OrganizationId = organization, Email = s + "@example.com", Role = "admin", Status = "pending", CreatedAt = time, ExpiresAt = time.AddDays(7), InviterId = user });
        db.OauthClients.Add(new() { Id = "aaaaaaaa-aaaa-4aaa-8aaa-000000000036", Name = s, RedirectUris = [$"https://{s}.test/cb"], AuthMethod = "none", CreatedAt = time, ExpiresAt = time.AddDays(7) });
        db.OauthGrants.Add(new() { Id = "aaaaaaaa-aaaa-4aaa-8aaa-000000000036", ClientId = "aaaaaaaa-aaaa-4aaa-8aaa-000000000036", UserId = user, OrganizationId = organization, RedirectHost = s + ".test", CreatedAt = time });
        db.ProjectEmbeds.Add(new() { ProjectId = Victim, Token = "v2." + new string('z', 32), CreatedByUserId = user, CreatedAt = now });
        db.ProjectContextSections.Add(new() { ProjectId = Victim, Key = "business", Content = s, UpdatedAt = now, UpdatedBy = s });
        db.ProjectCompetitors.Add(new() { Id = "aaaaaaaa-aaaa-4aaa-8aaa-000000000025", ProjectId = Victim, Domain = s + "-rival.test", UpdatedAt = now, UpdatedBy = s });
        db.ProjectKeyPages.Add(new() { Id = "aaaaaaaa-aaaa-4aaa-8aaa-000000000026", ProjectId = Victim, Url = $"https://{s}-a.test/key", Role = "money", UpdatedAt = now, UpdatedBy = s });
        db.ProjectResearchLogs.Add(new() { Id = "aaaaaaaa-aaaa-4aaa-8aaa-000000000027", ProjectId = Victim, EntryDate = "2026-01-01", Summary = s, CreatedBy = s, CreatedAt = now });
        db.GscConnections.Add(new() { Id = "aaaaaaaa-aaaa-4aaa-8aaa-000000000028", ProjectId = Victim, OrganizationId = organization, SiteUrl = $"sc-domain:{s}-a.test", ConnectedByUserId = user, ConnectedAccountEmail = s + "@example.com", GscAccountId = "aaaaaaaa-aaaa-4aaa-8aaa-000000000029", CreatedAt = now, UpdatedAt = now });
        db.Ga4Connections.Add(new() { Id = "aaaaaaaa-aaaa-4aaa-8aaa-000000000030", ProjectId = Victim, OrganizationId = organization, PropertyId = "properties/1", PropertyDisplayName = s, PropertyTimeZone = "UTC", PropertyCurrencyCode = "USD", ConnectedByUserId = user, Ga4AccountId = "aaaaaaaa-aaaa-4aaa-8aaa-000000000029", ConnectedAccountEmail = s + "@example.com", CreatedAt = now, UpdatedAt = now });
        db.AnalyticsKeyConnections.Add(new() { Id = "aaaaaaaa-aaaa-4aaa-8aaa-000000000031", ProjectId = Victim, OrganizationId = organization, Provider = "posthog", Host = $"https://{s}.test", SiteId = "1", SiteName = s, TimeZone = "UTC", ApiKeyHint = s, ConnectedByUserId = user, CreatedAt = now, UpdatedAt = now });
        await db.SaveChangesAsync();

        await db.Database.ExecuteSqlRawAsync($$"""
            insert into saved_keyword_tag_assignments (saved_keyword_id, tag_id) values ('aaaaaaaa-aaaa-4aaa-8aaa-000000000014', 'aaaaaaaa-aaaa-4aaa-8aaa-000000000015');
            insert into speed_runs (id, project_id, url, strategy, status, source, report) values ('aaaaaaaa-aaaa-4aaa-8aaa-000000000032', '{{Victim}}', 'https://{{s}}-a.test/', 'mobile', 'done', 'lab', '"{{s}}"');
            insert into bing_links (project_id, origin, key, source, target, anchor, first_seen, last_seen) values ('{{Victim}}', 'bing', 'aaaaaaaa-aaaa-4aaa-8aaa-000000000033', 'https://{{s}}-from.test/', 'https://{{s}}-a.test/', '{{s}}', now(), now());
            insert into free_rank_keywords (id, project_id, keyword) values ('aaaaaaaa-aaaa-4aaa-8aaa-000000000034', '{{Victim}}', '{{s}}');
            insert into alert_routes (project_id, channel, user_id, kinds) values ('{{Victim}}', 'email', '{{user}}', 'weekly');
            insert into alert_log (project_id, channel, kind, title, body, status) values ('{{Victim}}', 'email', 'weekly', '{{s}}', '{{s}}', 'sent');
            insert into monitor_sites (project_id, state, message, checked_at, daily_at) values ('{{Victim}}', 'up', '{{s}}', now() + interval '1 day', now() + interval '1 day');
            insert into provider_costs (organization_id, project_id, provider, operation, usd) values ('{{organization}}', '{{Victim}}', '{{s}}', '{{s}}', 1);
            """);
        var files = scope.ServiceProvider.GetRequiredService<FileStore>();
        await files.Put("site-audit/aaaaaaaa-aaaa-4aaa-8aaa-000000000001/aaaaaaaa-aaaa-4aaa-8aaa-000000000003/aaaaaaaa-aaaa-4aaa-8aaa-000000000006.json", System.Text.Encoding.UTF8.GetBytes("{\"metadata\":{\"finalUrl\":\"https://" + s + "-a.test/\"}}"), "application/json");
        await files.Put($"{AiVisibilityResults.ExportPrefix}{Victim}/{Guid1}.csv", System.Text.Encoding.UTF8.GetBytes(s), "text/csv");
    }

    /// <summary>Every row that belongs to the victim, as text. Sign-in and cache tables change by themselves.</summary>
    public async Task<HashSet<string>> VictimRows(string? attackersProject = null)
    {
        await using var db = NpgsqlDataSource.Create(Services.GetRequiredService<Microsoft.Extensions.Configuration.IConfiguration>()["ConnectionStrings:Db"]!);
        List<string> tables = [];
        await using (var list = db.CreateCommand("select table_name from information_schema.tables where table_schema = 'public' and table_type = 'BASE TABLE' and table_name not in ('session', 'cache', 'app_addresses', 'user')"))
        await using (var read = await list.ExecuteReaderAsync())
            while (await read.ReadAsync()) tables.Add(read.GetString(0));
        HashSet<string> rows = [];
        foreach (var table in tables)
        {
            await using var command = db.CreateCommand($"select row_to_json(t)::text from \"{table}\" t where row_to_json(t)::text ~ 'aaaaaaaa-aaaa|zzsecret|22222222-2222|{Owner.OrganizationId}'");
            await using var read = await command.ExecuteReaderAsync();
            while (await read.ReadAsync())
                if (attackersProject is null || !read.GetString(0).Contains(attackersProject)) rows.Add($"{table} {read.GetString(0)}");
        }
        return rows;
    }
}
