using System.Net.Http.Json;
using System.Text.Json;
using System.Text.Json.Nodes;
using Microsoft.EntityFrameworkCore;
using Seo.Api.Core;
using Seo.Api.Data;
using Seo.Api.Data.Entities;

namespace Seo.Api.Providers;

public record SearchRow(string[]? Keys, double Clicks, double Impressions, double Ctr, double? Position) { public string? Key => Keys?.FirstOrDefault(); }
public record SearchFilter(string Dimension, string Operator, string Expression);
public record SearchSite(string SiteUrl, string PermissionLevel, PlatformProperty? PlatformProperty);
public record PlatformProperty(string Platform, string? Handle);

/// <summary>What to ask Search Console. Dates are Pacific days, both included.</summary>
public record SearchQuery(string StartDate, string EndDate, string[] Dimensions, SearchFilter[]? Filters = null, int RowLimit = 250, int StartRow = 0, string Type = "web", string Scope = "overall", string DataState = "all");

/// <summary>Search Console said no. <see cref="LostAccess"/> means the project should show as not connected.</summary>
public class SearchConsoleError(string code, string message, int status = 0, string? body = null) : AppError(code, message)
{
    public int HttpStatus => status;
    public string Body => body ?? "";
    public bool ApiDisabled => Code == "gsc_api_disabled";
    public bool LostAccess => Code is "gsc_not_connected" or "gsc_reconnect_required" || ApiDisabled;
}

/// <summary>Reads clicks, impressions and index status from Google Search Console.</summary>
public class SearchConsole(SeoDb db, GoogleAuth google)
{
    const string Api = "https://www.googleapis.com/webmasters/v3";
    public const int MaxRows = 25_000, LagDays = 3;

    /// <summary>A project's connected property with a token ready, safe to query in parallel.</summary>
    public record Site(GscConnection Connection, string Token) { public string Url => Connection.SiteUrl; }

    // A connection made by someone who has left the team stops working.
    public Task<GscConnection?> Connection(string projectId) => db.GscConnections.AsNoTracking().FirstOrDefaultAsync(c => c.ProjectId == projectId && db.Members.Any(m => m.UserId == c.ConnectedByUserId && m.OrganizationId == c.OrganizationId));

    public async Task<Site> Open(string projectId)
    {
        var connection = await Connection(projectId) ?? throw new SearchConsoleError("gsc_not_connected", "Search Console is not connected for this project.");
        return new(connection, await Token(connection.ConnectedByUserId, connection.GscAccountId));
    }

    public async Task<string> Token(string userId, string? accountId)
    {
        try { return await google.AccessToken(GoogleProduct.SearchConsole, userId, accountId); }
        catch (GoogleTokenException) { throw new SearchConsoleError("gsc_reconnect_required", "The Search Console connection has expired or was revoked."); }
    }

    async Task<JsonNode?> Request(string token, string url, object? body = null)
    {
        HttpResponseMessage response;
        try { response = await google.Send(token, url, body); }
        catch (Exception e) when (e is HttpRequestException or TaskCanceledException) { throw new SearchConsoleError("gsc_upstream_unavailable", "Search Console didn't respond in time. Retry shortly.", 504); }
        using (response)
        {
            if (response.IsSuccessStatusCode) return await response.Content.ReadFromJsonAsync<JsonNode>();
            var (status, text) = ((int)response.StatusCode, await response.Content.ReadAsStringAsync());
            throw status switch
            {
                403 when text.Contains("SERVICE_DISABLED") => new SearchConsoleError("gsc_api_disabled", "The Search Console API isn't enabled in your Google Cloud project. Enable it, then retry.", status, text),
                403 when text.Contains("quotaExceeded", StringComparison.OrdinalIgnoreCase) || text.Contains("LimitExceeded", StringComparison.OrdinalIgnoreCase) || text.Contains("RESOURCE_EXHAUSTED") => new("RATE_LIMITED", "Search Console's request limit is used up for now.", status, text),
                401 or 403 => new("gsc_reconnect_required", "Search Console denied access to this property (no verified permission, or the connection was revoked).", status, text),
                429 => new("RATE_LIMITED", "Search Console rate limit reached. Retry shortly.", status, text),
                404 => new("gsc_upstream_unavailable", "Search Console property not found. It may have been removed in Search Console.", status, text),
                _ => new("gsc_upstream_unavailable", $"Search Console API error ({status}): {text[..Math.Min(300, text.Length)]}", status, text),
            };
        }
    }

    public async Task<List<SearchSite>> Sites(string token) => (await Request(token, Api + "/sites"))?["siteEntry"].Deserialize<List<SearchSite>>(Json.Options) ?? [];

    public async Task<List<SearchRow>> Query(Site site, SearchQuery q) => (await Request(site.Token, $"{Api}/sites/{Uri.EscapeDataString(site.Url)}/searchAnalytics/query", new
    {
        q.StartDate, q.EndDate, q.Dimensions, RowLimit = Math.Clamp(q.RowLimit, 1, MaxRows), StartRow = q.StartRow > 0 ? q.StartRow : (int?)null, q.Type, q.DataState, Scope = q.Scope == "generativeAi" ? q.Scope : null,
        DimensionFilterGroups = q.Filters is { Length: > 0 } filters ? new[] { new { GroupType = "and", Filters = filters } } : null,
    }))?["rows"].Deserialize<List<SearchRow>>(Json.Options) ?? [];

    public record Inspection(string Url, JsonNode? Result, string? Error);

    /// <summary>Asks how Google has indexed each address, five at a time.</summary>
    public async Task<Inspection[]> Inspect(Site site, IReadOnlyList<string> urls, string? language = null)
    {
        var results = new Inspection[urls.Count];
        await Parallel.ForAsync(0, urls.Count, new ParallelOptions { MaxDegreeOfParallelism = 5 }, async (i, _) =>
        {
            try { results[i] = new(urls[i], (await Request(site.Token, "https://searchconsole.googleapis.com/v1/urlInspection/index:inspect", new { SiteUrl = site.Url, InspectionUrl = urls[i], LanguageCode = language }))?["inspectionResult"], null); }
            catch (SearchConsoleError e) when (e.Code != "gsc_reconnect_required" || e.HttpStatus == 403) { results[i] = new(urls[i], null, e.Message); }
        });
        return results;
    }

    /// <summary>First and last day of a range. The newest days are left out because Google is still counting them.</summary>
    public static (string Start, string End) Range(string range, DateTime? today = null)
    {
        var now = (today ?? DateTime.UtcNow).Date;
        var end = now.AddDays(-LagDays);
        var start = range switch { "last_7_days" => end.AddDays(-6), "last_3_months" => end.AddMonths(-3), "last_6_months" => end.AddMonths(-6), "last_12_months" => end.AddMonths(-12), "last_16_months" => end.AddMonths(-16), _ => end.AddDays(-27) };
        return (Day(Later(start, now.AddMonths(-16))), Day(end));
    }
    static DateTime Later(DateTime a, DateTime b) => a > b ? a : b;
    public static string Day(DateTime date) => date.ToString("yyyy-MM-dd");
    public static string Shift(string day, int days) => Day(DateTime.ParseExact(day, "yyyy-MM-dd", null).AddDays(days));
    /// <summary>The same number of days, just before.</summary>
    public static (string Start, string End) Before(string start, string end) => (Shift(start, -(DateTime.Parse(end) - DateTime.Parse(start)).Days - 1), Shift(start, -1));

    /// <summary>Each search with the page that ranks best for it.</summary>
    public static List<BestPage> BestPages(IEnumerable<SearchRow> rows) => rows.Where(r => r.Keys is [{ Length: > 0 }, { Length: > 0 }] && r.Position is not null)
        .GroupBy(r => r.Keys![0]).Select(g => g.OrderBy(r => r.Position).ThenByDescending(r => r.Impressions).First()).Select(r => new BestPage(r.Keys![0], r.Keys[1], r.Clicks, r.Impressions, r.Position!.Value)).ToList();
    public record BestPage(string Query, string Page, double Clicks, double Impressions, double Position);
}
