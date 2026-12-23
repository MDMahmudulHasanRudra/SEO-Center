using System.ComponentModel.DataAnnotations;
using System.Text.RegularExpressions;
using Microsoft.EntityFrameworkCore;
using Seo.Api.Core;
using Seo.Api.Data;
using Seo.Api.Data.Entities;
using Seo.Api.Providers;

namespace Seo.Api.Features;

public partial class Dashboard(SeoDb db, ReadThrough fresh, SearchConsole console, Backlinks links, Analytics analytics)
{
    public record StepInput([Required, AllowedValues("competitor", "keywords", "audit", "mcp", "skills", "team", "project", "getting_started")] string Step, bool Dismissed);
    public record LinksInput([AllowedValues("new", "lost", "all")] string Kind = "new");
    public record QueryRow(string Query, double Clicks, double Impressions, double Position);
    public record KeywordsView(bool Connected, List<QueryRow> Rows, string StartDate, string EndDate);
    public record EmergingView(bool Connected, bool HasSearchData, List<QueryRow> Rows, string StartDate, string EndDate, string BaselineStartDate);

    IQueryable<Project> Workspace(Ctx ctx) => db.Projects.Where(p => p.OrganizationId == ctx.OrganizationId);

    [Rpc("dashboard/getDashboardActivation")]
    public async Task<object> Activation(Ctx ctx)
    {
        var (org, now) = (ctx.OrganizationId, Clock.Now());
        var states = db.ProjectActivationStates.Where(s => s.Project.OrganizationId == org);
        var state = await db.ProjectActivationStates.AsNoTracking().FirstOrDefaultAsync(s => s.ProjectId == ctx.ProjectId);
        var agent = await db.OrganizationActivationStates.AsNoTracking().FirstOrDefaultAsync(s => s.OrganizationId == org);
        var steps = (await db.DashboardStepDismissals.Where(d => d.UserId == ctx.UserId && d.Project.OrganizationId == org).Select(d => d.Step).Distinct().ToListAsync()).ToHashSet();
        var oldCard = steps.Remove("mcp") || state?.McpCardDismissedAt is not null;
        var cardGone = steps.Remove("agent_card") || oldCard;
        if (steps.Remove("agent_step") || oldCard) steps.Add("mcp");
        var visits = (await analytics.Connected(ctx.ProjectId)).FirstOrDefault();
        var search = await console.Connection(ctx.ProjectId);
        return new
        {
            ctx.Project.Domain,
            HasMultipleProjects = await Workspace(ctx).CountAsync() > 1,
            HasTeammate = await db.Members.CountAsync(m => m.OrganizationId == org) > 1 || await db.Invitations.AnyAsync(i => i.OrganizationId == org && i.Status == "pending" && i.ExpiresAt > now),
            DismissedSteps = steps,
            Ga4 = new { Connected = visits?.Tool.Provider == "google_analytics", PropertyDisplayName = visits?.Tool.Provider == "google_analytics" ? visits.Name : null, CardDismissedAt = state?.Ga4CardDismissedAt },
            Analytics = new { visits?.Tool.Provider, CardDismissedAt = state?.Ga4CardDismissedAt },
            Gsc = new { Connected = search is not null, search?.SiteUrl },
            Mcp = new { AuthorizedAt = agent?.FirstMcpAuthorizedAt, FirstToolCallAt = agent?.FirstMcpToolCallAt, CardDismissed = cardGone },
            CompetitorResearchedAt = await states.MinAsync(s => s.CompetitorStepClickedAt),
            KeywordsResearchedAt = await states.MinAsync(s => s.KeywordStepClickedAt),
            HasAudit = await db.Audits.AnyAsync(a => a.Project.OrganizationId == org),
            HasSkillReport = await db.Reports.AnyAsync(r => r.Project.OrganizationId == org && r.Skill != null && r.Skill != ""),
        };
    }

    [Rpc("dashboard/getDashboardOverview")]
    public async Task<object> Overview(Ctx ctx)
    {
        Audit? audit = null;
        if (ctx.Project.Domain is { } domain)
            audit = (await db.Audits.AsNoTracking().Where(a => a.ProjectId == ctx.ProjectId).OrderByDescending(a => a.StartedAt).ToListAsync())
                .FirstOrDefault(a => Uri.TryCreate(a.StartUrl, UriKind.Absolute, out var url) && Targets.WithoutWww(url.Host) == Targets.WithoutWww(domain));
        if (audit is null) return new { audit = (object?)null };
        var issues = await db.AuditIssues.Where(i => i.AuditId == audit.Id).GroupBy(i => new { i.IssueType, i.Severity })
            .Select(g => new { g.Key.IssueType, g.Key.Severity, Count = g.Select(i => i.PageId).Distinct().Count() }).ToListAsync();
        return new
        {
            audit = new
            {
                audit.Id, audit.Status, audit.PagesCrawled, audit.PagesTotal, audit.CurrentPhase, audit.LighthouseCompleted, audit.LighthouseFailed, audit.LighthouseTotal, audit.StartedAt,
                TopIssues = issues.OrderBy(i => i.Severity switch { "critical" => 0, "warning" => 1, _ => 2 }).ThenByDescending(i => i.Count).Take(3),
            },
        };
    }

    async Task Dismiss(string userId, string projectId, string step) =>
        await db.Database.ExecuteSqlAsync($"insert into dashboard_step_dismissals (user_id, project_id, step) values ({userId}, {projectId}, {step}) on conflict do nothing");

    [Rpc("dashboard/dismissDashboardAnalyticsCard")]
    public async Task<object> DismissAnalytics(Ctx ctx)
    {
        var now = Clock.NowIso();
        await db.Database.ExecuteSqlAsync($"insert into project_activation_state (project_id, ga4_card_dismissed_at, updated_at) values ({ctx.ProjectId}, {now}, {now}) on conflict (project_id) do update set ga4_card_dismissed_at = coalesce(project_activation_state.ga4_card_dismissed_at, excluded.ga4_card_dismissed_at)");
        return new { ok = true };
    }

    [Rpc("dashboard/dismissDashboardAgentCard")]
    public async Task<object> DismissAgent(Ctx ctx) { await Dismiss(ctx.UserId, ctx.ProjectId, "agent_card"); return new { ok = true }; }

    [Rpc("dashboard/setDashboardStepDismissed")]
    public async Task<object> SetStep(Ctx ctx, StepInput input)
    {
        var step = input.Step == "mcp" ? "agent_step" : input.Step;
        if (input.Dismissed) await Dismiss(ctx.UserId, ctx.ProjectId, step);
        else
        {
            if (input.Step == "mcp") await db.ProjectActivationStates.Where(s => s.Project.OrganizationId == ctx.OrganizationId).ExecuteUpdateAsync(s => s.SetProperty(x => x.McpCardDismissedAt, (string?)null));
            string[] keys = input.Step == "mcp" ? [step, "mcp"] : [step];
            await db.DashboardStepDismissals.Where(d => d.UserId == ctx.UserId && d.Project.OrganizationId == ctx.OrganizationId && keys.Contains(d.Step)).ExecuteDeleteAsync();
        }
        return new { ok = true };
    }

    // A changed connection must never show the previous site's numbers.
    static object ConnectionKey(GscConnection c) => new { c.ProjectId, c.SiteUrl, c.GscAccountId, c.UpdatedAt };
    static List<QueryRow> Rows(IEnumerable<SearchRow> rows) => rows.Where(r => !string.IsNullOrEmpty(r.Key)).Select(r => new QueryRow(r.Key!, r.Clicks, r.Impressions, r.Position ?? 0)).ToList();

    async Task<Fresh<T>> FromSearchConsole<T>(Ctx ctx, string area, T empty, Func<SearchConsole.Site, Task<T>> load, TimeSpan? maxAge = null)
    {
        if (await console.Connection(ctx.ProjectId) is not { } connection) return new(empty, Clock.NowIso(), false, null);
        try { return await fresh.Get(area, ctx.OrganizationId, ConnectionKey(connection), async () => await load(await console.Open(ctx.ProjectId)), maxAge: maxAge); }
        catch (SearchConsoleError e) when (e.LostAccess) { return new(empty, Clock.NowIso(), false, null); }
    }

    [Rpc("dashboard/getDashboardKeywords")]
    public Task<Fresh<KeywordsView>> Keywords(Ctx ctx)
    {
        var (start, end) = SearchConsole.Range("last_28_days");
        return FromSearchConsole(ctx, "dashboard:keywords", new KeywordsView(false, [], start, end),
            async site => new KeywordsView(true, Rows(await console.Query(site, new(start, end, ["query"], RowLimit: SearchConsole.MaxRows))), start, end));
    }

    [GeneratedRegex(@"(?:^|\s)-?(?:site|filetype|(?:all)?in(?:url|title|text)):\S", RegexOptions.IgnoreCase)]
    private static partial Regex SearchOperator();

    [Rpc("dashboard/getDashboardEmergingQueries")]
    public Task<Fresh<EmergingView>> Emerging(Ctx ctx)
    {
        var (start, end) = SearchConsole.Range("last_7_days");
        var (baseStart, baseEnd) = (SearchConsole.Shift(start, -28), SearchConsole.Shift(start, -1));
        return FromSearchConsole(ctx, "dashboard:emerging", new EmergingView(false, false, [], start, end, baseStart), async site =>
        {
            var now = console.Query(site, new(start, end, ["query"], RowLimit: SearchConsole.MaxRows));
            var before = await console.Query(site, new(baseStart, baseEnd, ["query"], RowLimit: SearchConsole.MaxRows));
            var seen = before.Select(r => r.Key).ToHashSet();
            var recent = await now;
            var candidates = Rows(recent.Where(r => r.Impressions >= 10 && r.Key is { } q && !seen.Contains(q) && !SearchOperator().IsMatch(q)).OrderByDescending(r => r.Impressions));
            List<QueryRow> found = [];
            if (before.Count < SearchConsole.MaxRows) found = candidates.Take(25).ToList();
            else
                // The older list is cut off at Google's limit, so each candidate is looked up on its own.
                foreach (var batch in candidates.Take(50).Chunk(5))
                {
                    var checks = await Task.WhenAll(batch.Select(async q => (q, old: await console.Query(site, new(baseStart, baseEnd, ["query"], [new("query", "equals", q.Query)], 1)))));
                    found.AddRange(checks.Where(c => c.old.Count == 0).Select(c => c.q));
                    if (found.Count >= 25) { found = found.Take(25).ToList(); break; }
                }
            return new EmergingView(true, recent.Count > 0 || before.Count > 0, found, start, end, baseStart);
        });
    }

    static string DomainOf(Ctx ctx) => ctx.Project.Domain ?? throw AppError.Invalid("Add your website in project settings first.");

    [Rpc("dashboard/getDashboardBacklinks")]
    public Task<Fresh<List<BacklinkRow>>> Links(Ctx ctx, LinksInput input)
    {
        var domain = DomainOf(ctx);
        return fresh.Get("dashboard:links", ctx.OrganizationId, new { domain, input.Kind }, () => links.Recent(domain, input.Kind));
    }

    [Rpc("dashboard/getDashboardLinkActivity")]
    public async Task<object> LinkActivity(Ctx ctx)
    {
        var domain = DomainOf(ctx);
        var sites = await fresh.Get("dashboard:domains", ctx.OrganizationId, new { domain }, () => links.RecentDomains(domain));
        if (sites.Value.Count > 0 || sites.Stale) return new { sites.Value, sites.FetchedAt, sites.Stale, sites.RefreshError, Kind = "domains", Links = Array.Empty<BacklinkRow>() };
        var recent = await Links(ctx, new());
        return new { Value = Array.Empty<object>(), recent.FetchedAt, recent.Stale, recent.RefreshError, Kind = "links", Links = recent.Value };
    }
}
