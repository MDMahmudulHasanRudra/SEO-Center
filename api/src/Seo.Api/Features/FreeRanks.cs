using System.ComponentModel.DataAnnotations;
using System.Globalization;
using System.Net;
using System.Net.Http.Json;
using System.Text.Json.Nodes;
using System.Text.RegularExpressions;
using Microsoft.EntityFrameworkCore;
using Seo.Api.Core;
using Seo.Api.Data;
using Seo.Api.Data.Entities;
using Seo.Api.Integrations;
using Seo.Api.Jobs;
using Seo.Api.Providers;

namespace Seo.Api.Features;

/// <summary>The Rankings page without a paid data provider: Search Console averages, and live checks through SerpApi.</summary>
public partial class FreeRanks(SeoDb db, SearchConsole console, SearchConsoleRanks sync, IHttpClientFactory http, IConfiguration config, SettingsStore store)
{
    public const int MaxKeywords = 500, ChartDays = 90;
    public record None;
    public record AddInput([Required, MinLength(1), MaxLength(MaxKeywords)] string[] Keywords);
    public record IdsInput([Required, MinLength(1), MaxLength(MaxKeywords)] string[] Ids);
    public record PlaceInput(bool OwnCountryOnly);
    public record CheckInput([Required] string Id, [Required, AllowedValues("desktop", "mobile")] string Device, [MaxLength(200)] string? Place, [Range(1, 5)] int Pages = 1);

    public record Day(string KeywordId, DateOnly Date, double Position, int Clicks, int Impressions);
    public record LiveCheck(string KeywordId, DateTime CheckedAt, string Country, string? Place, string Device, int Pages, int? Position, string? Url, string? Title);
    public record Numbers(double? Position, double? Change7, double? Change28, double? LatestPosition, DateOnly? LatestDay, int Clicks, int Impressions, double?[] Chart);
    record Word(string Id, string Keyword, string? Page, bool History);
    record State(string Country, DateTime? SyncedAt, bool Running, DateOnly? Day, string? Error);

    /// <summary>Averages weighted by how often the site was shown. A change above zero means the site moved up.</summary>
    public static Numbers Summarize(IReadOnlyCollection<Day> days, DateOnly end)
    {
        double? Average(int newest, int length)
        {
            var part = days.Where(d => d.Date <= end.AddDays(-newest) && d.Date > end.AddDays(-newest - length)).ToList();
            double shown = part.Sum(d => Math.Max(1, d.Impressions));
            return part.Count == 0 ? null : part.Sum(d => d.Position * Math.Max(1, d.Impressions)) / shown;
        }
        static double? Change(double? before, double? now) => before is null || now is null ? null : Math.Round(before.Value - now.Value, 1);
        var (week, month) = (Average(0, 7), Average(0, 28));
        var latest = days.MaxBy(d => d.Date);
        var lastFour = days.Where(d => d.Date > end.AddDays(-28) && d.Date <= end).ToList();
        var byDay = days.ToDictionary(d => d.Date, d => d.Position);
        return new(week is { } w ? Math.Round(w, 1) : null, Change(Average(7, 7), week), Change(Average(28, 28), month),
            latest is null ? null : Math.Round(latest.Position, 1), latest?.Date, lastFour.Sum(d => d.Clicks), lastFour.Sum(d => d.Impressions),
            Enumerable.Range(0, ChartDays).Select(i => byDay.TryGetValue(end.AddDays(i - ChartDays + 1), out var p) ? Math.Round(p, 1) : (double?)null).ToArray());
    }

    [GeneratedRegex(@"\s+")] private static partial Regex Spaces();
    /// <summary>Search Console reports searches in lower case with single spaces.</summary>
    public static string Clean(string keyword) => Spaces().Replace(keyword, " ").Trim().ToLowerInvariant();

    static string Alpha3(int location) => new RegionInfo(Markets.Iso(location)).ThreeLetterISORegionName.ToLowerInvariant();
    int Budget => int.TryParse(config["SerpApi:MonthlyBudget"], out var n) && n >= 0 ? n : SerpApi.FreeSearches;
    // One count for each team's own key; the server team's has no name behind it.
    string Month => DateTime.UtcNow.ToString("yyyy-MM") + (CostScope.Current is { } caller && !store.RunsServer(caller.OrganizationId) ? "|" + caller.OrganizationId : "");
    async Task<int> Used() => (await db.Database.SqlQuery<int>($"select used as \"Value\" from serpapi_usage where month = {Month}").ToListAsync()).FirstOrDefault();

    Task<List<Word>> Words(string projectId) => db.Database.SqlQuery<Word>(
        $"select id as \"Id\", keyword as \"Keyword\", page as \"Page\", history as \"History\" from free_rank_keywords where project_id = {projectId} order by created_at, keyword").ToListAsync();

    async Task<State?> Sync(string projectId) => (await db.Database.SqlQuery<State>($"""
        select country as "Country", synced_at as "SyncedAt", coalesce(running_since > now() - interval '30 minutes', false) as "Running", day as "Day", error as "Error"
        from free_rank_sync where project_id = {projectId}
        """).ToListAsync()).FirstOrDefault();

    [Rpc("freeRanks/get")]
    public async Task<object> Get(Ctx ctx, None _)
    {
        var words = await Words(ctx.ProjectId);
        var connection = await console.Connection(ctx.ProjectId);
        var state = await Sync(ctx.ProjectId);
        // Opening the page fetches what is missing. After a failure it waits an hour, so a broken connection is not hammered.
        var age = DateTime.UtcNow - state?.SyncedAt?.ToUniversalTime();
        if (connection is not null && words.Count > 0 && state is not { Running: true }
            && (age is null || age > TimeSpan.FromHours(20) || words.Any(w => !w.History) && (state!.Error is null || age > TimeSpan.FromHours(1))))
        {
            await sync.Start(ctx.ProjectId);
            state = await Sync(ctx.ProjectId);
        }
        var days = (await db.Database.SqlQuery<Day>($"""
            select d.keyword_id as "KeywordId", d.day as "Date", d.position as "Position", d.clicks as "Clicks", d.impressions as "Impressions"
            from free_rank_days d join free_rank_keywords k on k.id = d.keyword_id
            where k.project_id = {ctx.ProjectId} and d.day > current_date - 120
            """).ToListAsync()).ToLookup(d => d.KeywordId);
        var checks = (await db.Database.SqlQuery<LiveCheck>($"""
            select distinct on (c.keyword_id) c.keyword_id as "KeywordId", c.checked_at as "CheckedAt", c.country as "Country", c.place as "Place", c.device as "Device",
                   c.pages as "Pages", c.position as "Position", c.url as "Url", c.title as "Title"
            from free_rank_checks c join free_rank_keywords k on k.id = c.keyword_id where k.project_id = {ctx.ProjectId} order by c.keyword_id, c.id desc
            """).ToListAsync()).ToDictionary(c => c.KeywordId);
        var end = state?.Day ?? DateOnly.FromDateTime(DateTime.UtcNow).AddDays(-SearchConsole.LagDays);
        var used = await Used();
        return new
        {
            Website = Website(ctx.Project, connection?.SiteUrl),
            Connected = connection is not null,
            Syncing = state?.Running == true,
            state?.Error,
            DataDay = state?.Day,
            OwnCountry = Markets.Country(ctx.Project.LocationCode),
            OwnCountryOnly = state?.Country is { Length: > 0 },
            Live = new { Connected = config["SerpApi:ApiKey"] is { Length: > 0 }, Used = used, Budget, Left = Math.Max(0, Budget - used) },
            Keywords = words.Select(w => new { w.Id, w.Keyword, w.Page, Pending = connection is not null && !w.History, Numbers = Summarize(days[w.Id].ToList(), end), Check = checks.GetValueOrDefault(w.Id) }),
        };
    }

    [Rpc("freeRanks/add")]
    public async Task<object> Add(Ctx ctx, AddInput input)
    {
        var have = (await Words(ctx.ProjectId)).Select(w => w.Keyword).ToHashSet();
        var wanted = input.Keywords.Select(Clean).Where(k => k.Length is > 0 and <= 200).Distinct().Where(k => !have.Contains(k)).ToArray();
        var fit = wanted.Take(Math.Max(0, MaxKeywords - have.Count)).ToArray();
        var ids = fit.Select(_ => Guid.NewGuid().ToString()).ToArray();
        await db.Database.ExecuteSqlAsync($"insert into free_rank_keywords (id, project_id, keyword) select i, {ctx.ProjectId}, k from unnest({ids}, {fit}) as t(i, k) on conflict do nothing");
        if (fit.Length > 0 && await console.Connection(ctx.ProjectId) is not null) await sync.Start(ctx.ProjectId);
        return new { Added = fit.Length, OverLimit = wanted.Length - fit.Length };
    }

    [Rpc("freeRanks/remove")]
    public async Task<object> Remove(Ctx ctx, IdsInput input)
    {
        var removed = await db.Database.ExecuteSqlAsync($"delete from free_rank_keywords where project_id = {ctx.ProjectId} and id = any({input.Ids})");
        return new { Removed = removed };
    }

    [Rpc("freeRanks/setPlace")]
    public async Task<object> SetPlace(Ctx ctx, PlaceInput input)
    {
        var country = input.OwnCountryOnly ? Alpha3(ctx.Project.LocationCode) : "";
        await db.Database.ExecuteSqlAsync($"insert into free_rank_sync (project_id) values ({ctx.ProjectId}) on conflict do nothing");
        if (await db.Database.ExecuteSqlAsync($"update free_rank_sync set country = {country}, day = null, synced_at = null, running_since = null, error = null where project_id = {ctx.ProjectId} and country <> {country}") == 1)
            await sync.Forget(ctx.ProjectId);
        return new { Ok = true };
    }

    [Rpc("freeRanks/refresh")]
    public async Task<object> Refresh(Ctx ctx, None _)
    {
        await sync.Start(ctx.ProjectId);
        return new { Ok = true };
    }

    /// <summary>Searches Search Console reported in the last four weeks that are not tracked yet.</summary>
    [Rpc("freeRanks/suggestions")]
    public async Task<object> Suggestions(Ctx ctx, None _)
    {
        if (await console.Connection(ctx.ProjectId) is null) return new { Items = Array.Empty<object>(), Message = (string?)"Connect Search Console to pick from your real searches." };
        try
        {
            var site = await console.Open(ctx.ProjectId);
            var (start, end) = SearchConsole.Range("last_28_days");
            var have = (await Words(ctx.ProjectId)).Select(w => w.Keyword).ToHashSet();
            var rows = await console.Query(site, new(start, end, ["query"], RowLimit: 500, DataState: "final"));
            var items = rows.Where(r => r.Key is { Length: > 0 and <= 200 } && !have.Contains(r.Key)).OrderByDescending(r => r.Impressions).Take(200)
                .Select(r => (object)new { Keyword = r.Key, r.Clicks, r.Impressions, Position = r.Position is { } p ? Math.Round(p, 1) : (double?)null }).ToArray();
            return new { Items = items, Message = items.Length == 0 ? "Google has not reported any other searches for this website in the last four weeks." : null };
        }
        catch (SearchConsoleError)
        {
            return new { Items = Array.Empty<object>(), Message = (string?)"Search Console did not answer. Try again, or connect it again if this keeps happening." };
        }
    }

    public record HistoryRow(string Keyword, DateOnly Date, double Position, int Clicks, int Impressions);

    [Rpc("freeRanks/history")]
    public Task<List<HistoryRow>> History(Ctx ctx, None _) => db.Database.SqlQuery<HistoryRow>($"""
        select k.keyword as "Keyword", d.day as "Date", d.position as "Position", d.clicks as "Clicks", d.impressions as "Impressions"
        from free_rank_days d join free_rank_keywords k on k.id = d.keyword_id where k.project_id = {ctx.ProjectId} order by k.keyword, d.day
        """).ToListAsync();

    /// <summary>The address to look for in results: the project's own, else the connected property's.</summary>
    static string? Website(Project project, string? property)
    {
        var value = project.Domain is { Length: > 0 } domain ? domain : property?.Replace("sc-domain:", "");
        if (value is null) return null;
        return Uri.TryCreate(value.Contains("://") ? value : "https://" + value, UriKind.Absolute, out var url) ? Bare(url.Host) : null;
    }
    static string Bare(string host) => host.StartsWith("www.") ? host[4..] : host;

    public record Hit(int Position, string Url, string? Title);

    /// <summary>The site's first result on one page of answers; <paramref name="before"/> is how many results came on earlier pages.</summary>
    public static Hit? Find(JsonNode? answer, string website, int before)
    {
        if (answer?["organic_results"] is not JsonArray results) return null;
        for (var i = 0; i < results.Count; i++)
        {
            var link = results[i]?["link"].Text();
            if (!Uri.TryCreate(link, UriKind.Absolute, out var url)) continue;
            var host = Bare(url.Host);
            if (host != website && !host.EndsWith("." + website)) continue;
            var position = (int?)results[i]?["position"].Number() ?? i + 1;
            return new(position > before ? position : before + position, link!, results[i]?["title"].Text());
        }
        return null;
    }

    /// <summary>Takes one search from this month's allowance, or says no. Counted in one statement, so two people cannot overspend.</summary>
    async Task<bool> Reserve(int budget) => budget > 0 && await db.Database.ExecuteSqlAsync(
        $"insert into serpapi_usage (month, used) values ({Month}, 1) on conflict (month) do update set used = serpapi_usage.used + 1 where serpapi_usage.used < {budget}") == 1;

    Task Refund() => db.Database.ExecuteSqlAsync($"update serpapi_usage set used = greatest(0, used - 1) where month = {Month}");

    /// <summary>One keyword at a time, so the page can show progress and stop at the first refusal.</summary>
    [Rpc("freeRanks/checkLive")]
    public async Task<object> CheckLive(Ctx ctx, CheckInput input)
    {
        if (config["SerpApi:ApiKey"] is not { Length: > 0 } key) return await Failed("Connect SerpApi first.");
        var word = (await Words(ctx.ProjectId)).FirstOrDefault(w => w.Id == input.Id) ?? throw AppError.NotFound();
        var website = Website(ctx.Project, (await console.Connection(ctx.ProjectId))?.SiteUrl);
        if (website is null) return await Failed("Add your website's address to this project first, so the app knows what to look for.");
        var (country, language, place) = (Markets.Iso(ctx.Project.LocationCode).ToLowerInvariant(), ctx.Project.LanguageCode, input.Place?.Trim() is { Length: > 0 } p ? p : null);
        Hit? hit = null;
        var read = 0;
        for (var page = 0; page < input.Pages && hit is null; page++)
        {
            if (!await Reserve(Budget)) return await Failed($"This month's limit of {Budget} checks is used up. It starts again next month.");
            var url = $"https://serpapi.com/search.json?engine=google&q={Uri.EscapeDataString(word.Keyword)}&gl={country}&hl={Uri.EscapeDataString(language)}&device={input.Device}"
                + (place is null ? "" : "&location=" + Uri.EscapeDataString(place)) + (page == 0 ? "" : $"&start={page * 10}") + "&api_key=" + Uri.EscapeDataString(key);
            JsonNode? answer;
            try
            {
                using var stop = new CancellationTokenSource(TimeSpan.FromSeconds(45));
                using var response = await http.CreateClient("serpapi").GetAsync(url, stop.Token);
                if (!response.IsSuccessStatusCode)
                {
                    await Refund();
                    return await Failed(response.StatusCode switch
                    {
                        HttpStatusCode.Unauthorized or HttpStatusCode.Forbidden => "SerpApi did not accept the key. Check it on the Integrations page.",
                        HttpStatusCode.TooManyRequests => "SerpApi's own limit is reached (its free plan allows 250 a month and 50 an hour). Try again later.",
                        HttpStatusCode.BadRequest => place is null ? "SerpApi could not run this search." : "SerpApi does not know that place. Try a city and country, such as \"Dhaka, Bangladesh\", or leave it empty.",
                        _ => "SerpApi is not answering properly. Try again in a few minutes.",
                    });
                }
                answer = await response.Content.ReadFromJsonAsync<JsonNode>(stop.Token);
            }
            catch (Exception e) when (e is HttpRequestException or OperationCanceledException or System.Text.Json.JsonException)
            {
                // It may have been counted at SerpApi, so it stays counted here.
                return await Failed("SerpApi did not answer in time. Try again in a few minutes.");
            }
            if (answer is not JsonObject || answer["organic_results"] is not JsonArray && answer["search_metadata"] is null)
                return await Failed("SerpApi sent an answer the app could not read.");
            read = page + 1;
            hit = Find(answer, website, page * 10);
            if (answer["organic_results"] is not JsonArray { Count: > 0 }) break;
        }
        await db.Database.ExecuteSqlAsync($"""
            insert into free_rank_checks (keyword_id, country, place, device, pages, position, url, title)
            values ({word.Id}, {country.ToUpperInvariant()}, {place}, {input.Device}, {input.Pages}, {hit?.Position}, {hit?.Url}, {hit?.Title})
            """);
        return new { Ok = true, Message = (string?)null, hit?.Position, Used = read, Left = Math.Max(0, Budget - await Used()) };
    }

    async Task<object> Failed(string message) => new { Ok = false, Message = (string?)message, Position = (int?)null, Used = 0, Left = Math.Max(0, Budget - await Used()) };
}
