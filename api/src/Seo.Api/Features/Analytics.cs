using System.ComponentModel.DataAnnotations;
using Microsoft.EntityFrameworkCore;
using Seo.Api.Auth;
using Seo.Api.Core;
using Seo.Api.Data;
using Seo.Api.Providers;

namespace Seo.Api.Features;

/// <summary>Visitor figures, whichever tool a project uses, and connecting the ones that need an API key.</summary>
public class Analytics(SeoDb db, Ga4 ga4, Posthog posthog, Umami umami, Plausible plausible, SearchConsole console)
{
    const string AnyKey = @"^\s*[\x21-\x7e]{10,500}\s*$";
    public record ProviderInput([Required, AllowedValues("google_analytics", "posthog", "umami", "plausible")] string Provider);
    public record PosthogKey([Required, MaxLength(500)] string Host, [Required, RegularExpression(@"^\s*phx_[A-Za-z0-9]{10,200}\s*$")] string ApiKey);
    public record PosthogInput([Required, MaxLength(500)] string Host, [Required, RegularExpression(@"^\s*phx_[A-Za-z0-9]{10,200}\s*$")] string ApiKey, [Required, RegularExpression(@"^\d{1,20}$")] string PosthogProjectId);
    public record UmamiKey([Required, MaxLength(500)] string Host, [Required, RegularExpression(AnyKey)] string ApiKey);
    public record UmamiInput([Required, MaxLength(500)] string Host, [Required, RegularExpression(AnyKey)] string ApiKey, Guid WebsiteId, [Required] string TimeZone);
    public record PlausibleInput([Required, MaxLength(500)] string Host, [Required, RegularExpression(AnyKey)] string ApiKey, [Required, RegularExpression(@"^\s*[-./_:\p{L}\d]{1,253}\s*$")] string SiteDomain, [Required] string TimeZone);

    IVisitorAnalytics[] All => [ga4, posthog, umami, plausible];
    public record Source(IVisitorAnalytics Tool, string Name, string TimeZone);

    /// <summary>The connected tools; the first is the one in use.</summary>
    public async Task<List<Source>> Connected(string projectId)
    {
        var chosen = await db.Projects.Where(p => p.Id == projectId).Select(p => p.AnalyticsProvider).FirstOrDefaultAsync();
        var found = new List<Source>();
        foreach (var tool in All) if (await tool.Connected(projectId) is { } c) found.Add(new(tool, c.SiteName, c.TimeZone));
        return found.OrderBy(s => s.Tool.Provider == chosen ? 0 : 1).ToList();
    }

    [Rpc("analytics/getProjectAnalyticsSources")]
    public async Task<object> Sources(Ctx ctx)
    {
        var found = await Connected(ctx.ProjectId);
        return new { canManage = Permissions.Can(ctx.Role, Permissions.ManageIntegrations), active = found.FirstOrDefault()?.Tool.Provider, connected = All.SelectMany(t => found.Where(f => f.Tool == t)).Select(f => new { provider = f.Tool.Provider, name = f.Name }) };
    }

    [Rpc("analytics/setActiveAnalyticsProvider")]
    public async Task<object> SetActive(Ctx ctx, ProviderInput input)
    {
        ctx.Require(Permissions.ManageIntegrations);
        if ((await Connected(ctx.ProjectId)).All(s => s.Tool.Provider != input.Provider)) throw AppError.Invalid("Connect this analytics provider before making it active.");
        await db.Projects.Where(p => p.Id == ctx.ProjectId).ExecuteUpdateAsync(s => s.SetProperty(p => p.AnalyticsProvider, input.Provider));
        return new { active = input.Provider };
    }

    public record Metric(string Label, string Format, double? Current, double? Previous);
    public record Day(string Date, double Value);
    public record Dashboard(bool Connected, string Provider, string SiteName, double? Headline, List<Metric> Metrics, string TrendLabel, List<Day> Trend);

    [Rpc("analytics/getAnalyticsDashboardReport")]
    public async Task<object> DashboardReport(Ctx ctx)
    {
        try { return await ReadDashboard(ctx.ProjectId) as object ?? new { connected = false }; }
        catch (AnalyticsError e) when (e.LostAccess) { return new { connected = false }; }
        catch (AnalyticsError e) when (e.OverLimit) { throw new AppError("RATE_LIMITED", e.Message); }
    }

    public async Task<Dashboard?> ReadDashboard(string projectId)
    {
        if ((await Connected(projectId)).FirstOrDefault()?.Tool is not { } tool) return null;
        var report = await tool.Overview(projectId);
        var byDay = report.Trend.Where(r => r.GetValueOrDefault("date") is string).ToDictionary(r => (string)r["date"]!, r => AnalyticsOverview.Value(r, tool.TrendMetric) ?? 0);
        var days = new List<Day>();
        for (var day = report.Request.ResolvedDateRange.StartDate; day.CompareTo(report.Request.ResolvedDateRange.EndDate) <= 0; day = SearchConsole.Shift(day, 1)) days.Add(new(day, byDay.GetValueOrDefault(day)));
        return new(true, tool.Provider, report.Source.Name, AnalyticsOverview.Value(report.Current, tool.Headline[0].Key), tool.Headline.Select(m => new Metric(m.Label, m.Format, AnalyticsOverview.Value(report.Current, m.Key), AnalyticsOverview.Value(report.Previous, m.Key))).ToList(), tool.TrendLabel, days);
    }

    // ---- Tools that connect with a key ----

    static async Task<object> Shown(Ctx ctx, KeyAnalytics tool)
    {
        var c = await tool.Find(ctx.ProjectId);
        return new { connected = c is not null, canManage = Permissions.Can(ctx.Role, Permissions.ManageIntegrations), keyOnGateway = false, ready = true, host = c?.Host, siteName = c?.SiteName, apiKeyHint = c?.ApiKeyHint };
    }
    static async Task<object> Disconnect(Ctx ctx, KeyAnalytics tool)
    {
        ctx.Require(Permissions.ManageIntegrations);
        await tool.Disconnect(ctx.ProjectId);
        return new { connected = false };
    }
    static object Outcome(string? problem) => problem is null ? new { ok = true } : new { ok = false, problem };
    static string Zone(string name) => TimeZoneInfo.TryFindSystemTimeZoneById(name, out _) ? name : throw AppError.Invalid("Unknown IANA timezone");

    [Rpc("posthog/getPosthogConnection")] public Task<object> PosthogConnection(Ctx ctx) => Shown(ctx, posthog);
    [Rpc("umami/getUmamiConnection")] public Task<object> UmamiConnection(Ctx ctx) => Shown(ctx, umami);
    [Rpc("plausible/getPlausibleConnection")] public Task<object> PlausibleConnection(Ctx ctx) => Shown(ctx, plausible);
    [Rpc("posthog/disconnectPosthog")] public Task<object> DisconnectPosthog(Ctx ctx) => Disconnect(ctx, posthog);
    [Rpc("umami/disconnectUmami")] public Task<object> DisconnectUmami(Ctx ctx) => Disconnect(ctx, umami);
    [Rpc("plausible/disconnectPlausible")] public Task<object> DisconnectPlausible(Ctx ctx) => Disconnect(ctx, plausible);

    [Rpc("posthog/listPosthogProjects")]
    public async Task<object> PosthogProjects(Ctx ctx, PosthogKey input)
    {
        ctx.Require(Permissions.ManageIntegrations);
        var (host, projects, problem) = await posthog.Projects(input.Host, input.ApiKey.Trim());
        return problem is null ? new { ok = true, host, projects } : Outcome(problem);
    }
    [Rpc("posthog/connectPosthog")]
    public async Task<object> ConnectPosthog(Ctx ctx, PosthogInput input)
    {
        ctx.Require(Permissions.ManageIntegrations);
        return Outcome(await posthog.Connect(ctx, input.Host, input.ApiKey.Trim(), input.PosthogProjectId));
    }
    [Rpc("umami/listUmamiWebsites")]
    public async Task<object> UmamiWebsites(Ctx ctx, UmamiKey input)
    {
        ctx.Require(Permissions.ManageIntegrations);
        var (host, websites, problem) = await umami.Websites(input.Host, input.ApiKey.Trim());
        return problem is null ? new { ok = true, host, websites } : Outcome(problem);
    }
    [Rpc("umami/connectUmami")]
    public async Task<object> ConnectUmami(Ctx ctx, UmamiInput input)
    {
        ctx.Require(Permissions.ManageIntegrations);
        return Outcome(await umami.Connect(ctx, input.Host, input.ApiKey.Trim(), input.WebsiteId.ToString(), Zone(input.TimeZone)));
    }
    [Rpc("plausible/connectPlausible")]
    public async Task<object> ConnectPlausible(Ctx ctx, PlausibleInput input)
    {
        ctx.Require(Permissions.ManageIntegrations);
        return Outcome(await plausible.Connect(ctx, input.Host, input.ApiKey.Trim(), input.SiteDomain.Trim().ToLowerInvariant(), Zone(input.TimeZone)));
    }

    // ---- Pages worth improving ----

    class Candidate { public required string Page; public string? Key; public required SearchRow Row; public ReportRow? Visits; public int? Score; public object? Parts; }

    static string? PageKey(string text, bool ignoreWww)
    {
        text = text.Trim();
        if (text is "" or "(not set)" || !Uri.TryCreate(text.Contains("://") ? text : "https://" + text, UriKind.Absolute, out var uri)) return null;
        var host = ignoreWww ? Targets.WithoutWww(uri.Host.ToLowerInvariant()) : uri.Host.ToLowerInvariant();
        return $"{host}{(uri.IsDefaultPort ? "" : ":" + uri.Port)}{(uri.AbsolutePath.Length > 1 ? uri.AbsolutePath.TrimEnd('/') : "/")}";
    }

    static double[] Ranks(double[] values) => values.Length == 1 ? [1] : values.Select(v => Math.Round(values.Count(o => o < v) / (double)(values.Length - 1), 4)).ToArray();

    /// <summary>Pages ranking 4 to 20, scored by demand, what their visits are worth, and how close they are.</summary>
    public async Task<object> Opportunities(string projectId, string? start, string? end, int limit = 50)
    {
        if (limit is < 1 or > 100) throw AnalyticsError.Invalid("limit must be an integer from 1 to 100.");
        var source = (await Connected(projectId)).FirstOrDefault() ?? throw new AnalyticsError("analytics_not_connected", "No analytics provider is connected for this project. Connect one in the project's settings.");
        var site = await console.Open(projectId);
        var last = SearchConsole.Shift(ReportDates.Today(source.TimeZone), -3);
        var dates = start is null && end is null ? new DateSpan(SearchConsole.Shift(last, -27), last) : ReportDates.Resolve(start, end, source.TimeZone).Resolved;
        var searches = await console.Query(site, new(dates.StartDate, dates.EndDate, ["page"], RowLimit: 1000, DataState: "final"));
        var landing = await source.Tool.LandingPages(projectId, new(dates.StartDate, dates.EndDate, 1000));
        var (visits, unusable) = (new Dictionary<string, ReportRow>(), 0);
        foreach (var row in landing.Rows)
            if (row.GetValueOrDefault("landingPage") is string path && path.StartsWith('/') && PageKey($"{row.GetValueOrDefault("hostName")}{path}", source.Tool.IgnoresWww) is { } key) visits[key] = row; else unusable++;
        var pages = searches.Where(r => r.Position is >= 4 and <= 20).Select(r => { var key = PageKey(r.Key ?? "", source.Tool.IgnoresWww); return new Candidate { Page = r.Key ?? "", Key = key, Row = r, Visits = key is null ? null : visits.GetValueOrDefault(key) }; }).ToList();
        var joined = pages.Where(p => p.Visits is not null).ToList();
        var metric = source.Tool.ValueMetric(joined.Select(j => j.Visits!).ToList());
        var demand = Ranks(joined.Select(p => p.Row.Impressions).ToArray());
        var worth = Ranks(joined.Select(p => AnalyticsOverview.Value(p.Visits, metric) is { } v ? metric == "bounceRate" ? 1 - v : v : 0).ToArray());
        var reach = Ranks(joined.Select(p => 20 - p.Row.Position!.Value).ToArray());
        for (var i = 0; i < joined.Count; i++) (joined[i].Parts, joined[i].Score) = (new { demand = demand[i], businessValue = worth[i], reachability = reach[i] }, (int)Math.Round(100 * (0.5 * demand[i] + 0.3 * worth[i] + 0.2 * reach[i])));
        var shown = pages.OrderByDescending(p => p.Score ?? -1).ThenByDescending(p => p.Row.Impressions).Take(limit).ToList();
        return new
        {
            status = "ok", source = new { searchConsoleSiteUrl = site.Url, analytics = landing.Source }, request = new { dateRange = dates, limit, searchConsoleTimeZone = "America/Los_Angeles", analyticsTimeZone = source.TimeZone }, rowCount = shown.Count, totalCandidateRows = pages.Count,
            rows = shown.Select(p => new { page = p.Page, normalizedPage = p.Key, p.Row.Clicks, p.Row.Impressions, p.Row.Ctr, p.Row.Position, joinStatus = p.Visits is null ? "gsc_only" : "joined", analytics = p.Visits?.Where(v => v.Key is not ("hostName" or "landingPage")).ToDictionary(), score = p.Score, scoreComponents = p.Parts }),
            scoring = new { formula = "round(100 * (0.5 * demand + 0.3 * businessValue + 0.2 * reachability))", businessValueMetric = metric, scoreDataLimited = landing.HasLimitedData },
            coverage = new { gscRowsConsidered = searches.Count, analyticsRowsConsidered = landing.Rows.Count, matchedRows = joined.Count, unmatchedGscRows = pages.Count - joined.Count, unmatchedAnalyticsRows = Math.Max(visits.Count - joined.Count, 0) + unusable },
            truncated = new { gsc = searches.Count >= 1000, analytics = landing.TotalRowCount > landing.Rows.Count, candidates = shown.Count < pages.Count },
            warnings = landing.Warnings.Concat(source.TimeZone == "America/Los_Angeles" ? [] : ["source_time_zones_differ"]).Concat(landing.Rows.Count == 0 && pages.Count > 0 ? ["analytics_no_organic_landing_pages"] : []),
        };
    }
}
