global using ReportRow = System.Collections.Generic.Dictionary<string, object?>;
using System.Net.Http.Json;
using System.Text.Json.Nodes;
using System.Text.Json.Serialization;
using System.Text.RegularExpressions;
using Microsoft.EntityFrameworkCore;
using Seo.Api.Core;
using Seo.Api.Crawl;
using Seo.Api.Data;
using Seo.Api.Data.Entities;

namespace Seo.Api.Providers;

/// <summary>A visitor report that could not be made. The code says whether reconnecting would help.</summary>
public class AnalyticsError(string code, string message, int? retryAfter = null) : AppError(code, message)
{
    public int? RetryAfterSeconds => retryAfter;
    public bool LostAccess => Code is "analytics_not_connected" or "ga4_not_connected" or "ga4_reconnect_required" or "ga4_property_inaccessible" or "analytics_key_rejected" or "analytics_site_inaccessible";
    public bool OverLimit => Code is "ga4_quota_exhausted" or "analytics_rate_limited";
    public static new AnalyticsError Invalid(string message) => new("validation_error", message);
}

public record DateSpan(string StartDate, string EndDate)
{
    public int Days => (DateTime.Parse(EndDate) - DateTime.Parse(StartDate)).Days + 1;
    public DateSpan Previous() => new(SearchConsole.Shift(StartDate, -Days), SearchConsole.Shift(StartDate, -1));
}

public partial record ReportDates(DateSpan? Requested, DateSpan Resolved, List<string> Warnings)
{
    [GeneratedRegex(@"^\d{4}-\d{2}-\d{2}$")] private static partial Regex Pattern();
    static bool Valid(string day) => Pattern().IsMatch(day) && DateTime.TryParse(day, out _);
    public static string Today(string zone, DateTime? now = null) => SearchConsole.Day(TimeZoneInfo.ConvertTimeFromUtc(now ?? DateTime.UtcNow, TimeZoneInfo.FindSystemTimeZoneById(zone)));

    /// <summary>The chosen days, or the last 28 complete ones in the site's own time zone.</summary>
    public static ReportDates Resolve(string? start, string? end, string zone)
    {
        if (start is null != end is null) throw AnalyticsError.Invalid("Provide both startDate and endDate, or neither.");
        if (start is not null && (!Valid(start) || !Valid(end!) || start.CompareTo(end) > 0 || start.CompareTo("2000-01-01") < 0)) throw AnalyticsError.Invalid("Dates must be valid YYYY-MM-DD values from 2000-01-01, with startDate on or before endDate.");
        var lastFull = SearchConsole.Shift(Today(zone), -1);
        var (until, warnings) = (end ?? lastFull, new List<string>());
        var from = start ?? SearchConsole.Shift(until, -27);
        if (until.CompareTo(lastFull) > 0) { until = lastFull; warnings.Add("end_date_clamped"); }
        if (from.CompareTo(until) > 0) throw AnalyticsError.Invalid("The resolved startDate is after the last complete Analytics day.");
        var span = new DateSpan(from, until);
        if (span.Days > 731) throw AnalyticsError.Invalid("A report covers at most 731 days. Shorten the date range.");
        return new(start is null ? null : new(start, end!), span, warnings);
    }
}

public record Compared(double? Current, double? Previous)
{
    public double? AbsoluteChange => Current - Previous;
    public double? PercentChange => Previous is null or 0 ? null : AbsoluteChange / Previous;
}

public record AnalyticsSource(string Provider, string Id, string Name, string? Host = null);
/// <summary>Which rows a report should return.</summary>
public record ReportPage(string? StartDate = null, string? EndDate = null, int Limit = 100, int Offset = 0)
{
    public void Check(int maxOffset = int.MaxValue)
    {
        if (Limit is < 1 or > 1000) throw AnalyticsError.Invalid("limit must be an integer from 1 to 1000.");
        if (Offset < 0 || Offset >= maxOffset) throw AnalyticsError.Invalid($"offset must be an integer from 0 to {maxOffset - 1}.");
    }
}
public record PageInfo(int Offset, int Limit, bool HasMore, int? NextOffset);
public record ReportRequest(string ReportKind, DateSpan? RequestedDateRange, DateSpan ResolvedDateRange, string TimeZone, string Channel, string? Breakdown, string[] Dimensions, string[] Metrics, int Limit, int Offset, string? CurrencyCode = null);
public record OverviewRequest(DateSpan? RequestedDateRange, DateSpan ResolvedDateRange, DateSpan PreviousDateRange, string TimeZone, string Channel, string Trend, string? CurrencyCode = null);

public class AnalyticsReport
{
    public string Status => "ok";
    public required AnalyticsSource Source { get; init; }
    public required ReportRequest Request { get; init; }
    [JsonIgnore(Condition = JsonIgnoreCondition.WhenWritingNull)] public string? Definition { get; init; }
    public int RowCount => Rows.Count;
    public required int TotalRowCount { get; init; }
    public required List<ReportRow> Rows { get; init; }
    public required PageInfo PageInfo { get; init; }
    public required List<string> Warnings { get; init; }
    public bool HasLimitedData { get; init; }
    [JsonIgnore(Condition = JsonIgnoreCondition.WhenWritingNull)] public object? ReportMetadata { get; init; }
    [JsonIgnore(Condition = JsonIgnoreCondition.WhenWritingNull)] public JsonNode? Quota { get; init; }
    [JsonIgnore(Condition = JsonIgnoreCondition.WhenWritingNull)] public object? Comparison { get; init; }
    [JsonIgnore(Condition = JsonIgnoreCondition.WhenWritingNull)] public object? Activity { get; init; }
    [JsonIgnore(Condition = JsonIgnoreCondition.WhenWritingNull)] public object? DiagnosticCoverage { get; init; }
    public List<Diagnostic> Diagnostics { get; init; } = [];
}

public record Diagnostic(string Code, string Severity, string Message, object Evidence);

public class AnalyticsOverview
{
    public string Status => "ok";
    public required AnalyticsSource Source { get; init; }
    public required OverviewRequest Request { get; init; }
    [JsonIgnore(Condition = JsonIgnoreCondition.WhenWritingNull)] public string? Definition { get; init; }
    public ReportRow? Current { get; init; }
    public ReportRow? Previous { get; init; }
    public Dictionary<string, Compared> Comparison => Metrics.ToDictionary(m => m, m => new Compared(Value(Current, m), Value(Previous, m)));
    [JsonIgnore] public required string[] Metrics { get; init; }
    public required List<ReportRow> Trend { get; init; }
    public required List<string> Warnings { get; init; }
    public List<Diagnostic> Diagnostics { get; init; } = [];
    public bool HasLimitedData { get; init; }
    [JsonIgnore(Condition = JsonIgnoreCondition.WhenWritingNull)] public JsonNode? Quota { get; init; }
    public static double? Value(ReportRow? row, string metric) => row?.GetValueOrDefault(metric) as double?;
}

public record HeadlineMetric(string Key, string Label, string Format = "count");

/// <summary>A tool that counts visitors. The dashboard and reports read all of them the same way.</summary>
public interface IVisitorAnalytics
{
    string Provider { get; }
    HeadlineMetric[] Headline { get; }
    string TrendLabel { get; }
    string TrendMetric { get; }
    /// <summary>What makes one landing page worth more than another. Null means use the first with data.</summary>
    string ValueMetric(IReadOnlyCollection<ReportRow> joined);
    /// <summary>Whether the tool drops www. from host names.</summary>
    bool IgnoresWww => false;
    Task<(string SiteName, string TimeZone)?> Connected(string projectId);
    Task<AnalyticsOverview> Overview(string projectId, string? start = null, string? end = null, string trend = "daily");
    Task<AnalyticsReport> LandingPages(string projectId, ReportPage page);
    Task<AnalyticsReport> Acquisition(string projectId, ReportPage page, string breakdown = "channel_group");
    Task<AnalyticsReport> Conversions(string projectId, ReportPage page, string breakdown = "event", string channel = "organic_search");
}

/// <summary>An answer from a visitor tool that was not a success.</summary>
public class KeyApiException(int status, string message, int? retryAfter = null) : Exception(message) { public int Status => status; public int? RetryAfter => retryAfter; }

/// <summary>What PostHog, Umami and Plausible share: an API key per project, kept encrypted, and a host that may be self-hosted.</summary>
public abstract partial class KeyAnalytics(SeoDb db, Secrets secrets, PublicWeb web) : IVisitorAnalytics
{
    protected const int MaxRows = 10_000, MaxTrend = 1000, MaxHosts = 10;
    public abstract string Provider { get; }
    public abstract string Name { get; }
    protected abstract string Noun { get; }
    protected abstract string ReconnectHint { get; }
    public abstract HeadlineMetric[] Headline { get; }
    public abstract string TrendLabel { get; }
    public abstract string TrendMetric { get; }
    public abstract string ValueMetric(IReadOnlyCollection<ReportRow> joined);
    public virtual bool IgnoresWww => false;
    [GeneratedRegex(@"^[A-Za-z0-9_+\-/]+$")] private static partial Regex ZoneName();

    /// <summary>A connection ready to use.</summary>
    protected record Access(AnalyticsKeyConnection Connection, string Key) { public string Site => Connection.SiteId; public string Zone => Connection.TimeZone; public string Host => Connection.Host; }

    public Task<AnalyticsKeyConnection?> Find(string projectId) => db.AnalyticsKeyConnections.AsNoTracking().FirstOrDefaultAsync(c => c.ProjectId == projectId && c.Provider == Provider && db.Members.Any(m => m.UserId == c.ConnectedByUserId && m.OrganizationId == c.OrganizationId));
    public async Task<(string SiteName, string TimeZone)?> Connected(string projectId) => await Find(projectId) is { } c ? (c.SiteName, c.TimeZone) : null;

    async Task<Access> Open(string projectId)
    {
        var c = await Find(projectId) ?? throw new AnalyticsError("analytics_not_connected", $"{Name} is not connected for this project.");
        // The zone is written into PostHog queries, so nothing but a zone name may pass.
        if (!ZoneName().IsMatch(c.TimeZone)) throw new AnalyticsError("analytics_malformed_response", $"{Name} reported a time zone we can't use.");
        return new(c, secrets.Open(c.EncryptedApiKey) ?? throw new AnalyticsError("analytics_key_rejected", $"The saved {Name} key can't be read any more. {ReconnectHint}"));
    }

    /// <summary>The address to call. Anything but a public https address is refused, unless this install allows private hosts.</summary>
    protected async Task<string> Origin(string host)
    {
        var uri = new Uri(await web.StartUrl(host));
        if (uri.Scheme != "https" && !web.AllowsPrivate) throw new AppError("CRAWL_TARGET_BLOCKED");
        return uri.GetLeftPart(UriPartial.Authority);
    }

    protected async Task<JsonNode> Request(string key, string url, object? body = null)
    {
        using var content = body is null ? null : JsonContent.Create(body);
        using var response = await web.Send(url, new Dictionary<string, string> { ["Accept"] = "application/json", ["Authorization"] = "Bearer " + key }, TimeSpan.FromSeconds(30), body is null ? HttpMethod.Get : HttpMethod.Post, content: content);
        if (!response.IsSuccessStatusCode) throw new KeyApiException((int)response.StatusCode, $"{Name} answered {(int)response.StatusCode}.", (int?)response.Headers.RetryAfter?.Delta?.TotalSeconds);
        try { return JsonNode.Parse(await PublicWeb.Bytes(response, 20_000_000, cut: false) ?? throw Unreadable) ?? throw Unreadable; }
        catch (System.Text.Json.JsonException) { throw Unreadable; }
    }

    protected AnalyticsError Unreadable => new("analytics_malformed_response", $"{Name} returned a response we couldn't read.");
    protected static AnalyticsError Unsupported(string message) => new("analytics_option_unsupported", message);

    /// <summary>Opens the connection and turns whatever goes wrong into words someone can act on.</summary>
    protected async Task<T> Read<T>(string projectId, Func<Access, Task<T>> read)
    {
        var access = await Open(projectId);
        try { return await read(access); }
        catch (KeyApiException e)
        {
            throw e.Status switch
            {
                401 or 403 => new AnalyticsError("analytics_key_rejected", $"{Name} rejected the saved API key. {ReconnectHint}"),
                402 => new("analytics_key_rejected", $"The {Name} account's plan no longer includes API access."),
                404 => new("analytics_site_inaccessible", $"The connected {Name} {Noun} no longer exists or the saved key can't see it."),
                429 => new("analytics_rate_limited", $"{Name}'s request limit for this {Noun} is used up for now.", e.RetryAfter),
                _ => new("analytics_upstream_unavailable", $"{Name} is temporarily unavailable."),
            };
        }
        catch (AppError e) when (e.Code == "CRAWL_TARGET_BLOCKED") { throw new AnalyticsError("analytics_site_inaccessible", $"We can't reach that {Name} address. Use the public https address of your {Name} instance."); }
        catch (Exception e) when (e is OperationCanceledException or HttpRequestException) { throw new AnalyticsError("analytics_upstream_unavailable", $"{Name} didn't answer in time."); }
    }

    /// <summary>Why a first connection failed, in the words the setup form knows.</summary>
    static string Problem(Exception e) => e switch
    {
        KeyApiException { Status: 401 or 403 } => "key_rejected", KeyApiException { Status: 402 } => "plan_required", KeyApiException { Status: 404 } => "site_not_found",
        AnalyticsError => "unreachable", AppError => "host_rejected", _ => "unreachable",
    };

    /// <summary>Runs a setup call. The problem is null when it worked.</summary>
    protected static async Task<(T? Value, string? Problem)> Try<T>(Func<Task<T>> call)
    {
        try { return (await call(), null); }
        catch (Exception e) when (e is KeyApiException or AppError or HttpRequestException or OperationCanceledException) { return (default, Problem(e)); }
    }

    protected async Task Save(Ctx ctx, string host, string key, string siteId, string siteName, string zone)
    {
        var c = await db.AnalyticsKeyConnections.FirstOrDefaultAsync(c => c.ProjectId == ctx.ProjectId && c.Provider == Provider);
        if (c is null) db.Add(c = new() { Id = Guid.NewGuid().ToString(), ProjectId = ctx.ProjectId, Provider = Provider, CreatedAt = Clock.NowIso() });
        (c.OrganizationId, c.Host, c.EncryptedApiKey, c.ApiKeyHint, c.SiteId, c.SiteName, c.TimeZone, c.ConnectedByUserId, c.UpdatedAt) = (ctx.OrganizationId, host, secrets.Seal(key), key[^4..], siteId, siteName, zone, ctx.UserId, Clock.NowIso());
        await db.SaveChangesAsync();
        await db.Projects.Where(p => p.Id == ctx.ProjectId).ExecuteUpdateAsync(s => s.SetProperty(p => p.AnalyticsProvider, Provider));
    }

    public Task Disconnect(string projectId) => db.AnalyticsKeyConnections.Where(c => c.ProjectId == projectId && c.Provider == Provider).ExecuteDeleteAsync();

    protected AnalyticsSource Source(Access a) => new(Provider, a.Site, a.Connection.SiteName, a.Host);

    /// <summary>Numbers can come as text, for example from a big-integer column.</summary>
    protected static double? Num(JsonNode? node) => node.Number() ?? (double.TryParse(node.Text(), System.Globalization.CultureInfo.InvariantCulture, out var n) ? n : null);

    protected record Found(List<ReportRow> Rows, int Total, params string[] Warnings);

    protected Task<AnalyticsReport> Report(string projectId, ReportPage page, string kind, string channel, string? breakdown, string[] dimensions, string[] metrics, string? definition, Func<Access, DateSpan, Task<Found>> read)
    {
        page.Check(MaxRows);
        return Read(projectId, async a =>
        {
            var dates = ReportDates.Resolve(page.StartDate, page.EndDate, a.Zone);
            var limit = Math.Min(page.Limit, MaxRows - page.Offset);
            var found = await read(a, dates.Resolved);
            var total = Math.Min(found.Total, MaxRows);
            var more = found.Rows.Count > 0 && page.Offset + found.Rows.Count < total;
            return new AnalyticsReport
            {
                Source = Source(a), Request = new(kind, dates.Requested, dates.Resolved, a.Zone, channel, breakdown, dimensions, metrics, limit, page.Offset), Definition = definition, TotalRowCount = total, Rows = found.Rows,
                PageInfo = new(page.Offset, limit, more, more ? page.Offset + found.Rows.Count : null), Warnings = [.. dates.Warnings, .. found.Total > MaxRows ? new[] { "row_cap_reached" } : [], .. found.Warnings],
            };
        });
    }

    protected Task<AnalyticsOverview> Summary(string projectId, string? start, string? end, string trend, string[] metrics, string definition, Func<Access, DateSpan, Task<ReportRow>> totals, Func<Access, DateSpan, Task<List<ReportRow>>> series) => Read(projectId, async a =>
    {
        var dates = ReportDates.Resolve(start, end, a.Zone);
        var (current, previous, days) = (totals(a, dates.Resolved), totals(a, dates.Resolved.Previous()), series(a, dates.Resolved));
        await Task.WhenAll(current, previous, days);
        return new AnalyticsOverview
        {
            Source = Source(a), Request = new(dates.Requested, dates.Resolved, dates.Resolved.Previous(), a.Zone, "organic_search", trend), Definition = definition, Metrics = metrics, Current = current.Result, Previous = previous.Result,
            Trend = days.Result.Take(MaxTrend).ToList(), Warnings = [.. dates.Warnings, .. days.Result.Count > MaxTrend ? new[] { "trend_truncated" } : []],
        };
    });

    public abstract Task<AnalyticsOverview> Overview(string projectId, string? start = null, string? end = null, string trend = "daily");
    public abstract Task<AnalyticsReport> LandingPages(string projectId, ReportPage page);
    public abstract Task<AnalyticsReport> Acquisition(string projectId, ReportPage page, string breakdown = "channel_group");
    public abstract Task<AnalyticsReport> Conversions(string projectId, ReportPage page, string breakdown = "event", string channel = "organic_search");
}
