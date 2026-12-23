using System.ComponentModel.DataAnnotations;
using System.Text.Json.Nodes;
using Seo.Api.Core;
using Seo.Api.Providers;

namespace Seo.Api.Features;

public record BacklinkRow(string? DomainFrom, string? UrlFrom, string? UrlTo, string? Anchor, string? ItemType, bool? IsDofollow, string[] RelAttributes, double? Rank, double? DomainFromRank, double? PageFromRank, double? SpamScore, string? FirstSeen, string? LastSeen, bool IsLost, bool IsBroken, int? LinksCount);
public record ReferringDomain(string? Domain, int? Backlinks, int? ReferringPages, double? Rank, double? SpamScore, string? FirstSeen, int? BrokenBacklinks, int? BrokenPages);
public record LinkedPage(string? Page, int? Backlinks, int? ReferringDomains, double? Rank, int? BrokenBacklinks);
public record LinkPage<T>(List<T> Rows, int? TotalCount, bool HasMore, int Page, int PageSize, string FetchedAt);

/// <summary>Who links to a site.</summary>
public class Backlinks(DataForSeo api, Cache cache, ILogger<Backlinks> log)
{
    static readonly TimeSpan Keep = TimeSpan.FromHours(6);
    const int SpamLimit = 40;
    public record Ask([Required, MaxLength(2048)] string Target, string? Scope = null);
    public record RowFilters(string? Include, string? Exclude, double? MinDomainRank, double? MaxDomainRank, double? MinLinkAuthority, double? MaxLinkAuthority, double? MinSpamScore, double? MaxSpamScore,
        [AllowedValues(null, "dofollow", "nofollow")] string? LinkType, bool? HideLost, bool? HideBroken, [MaxLength(255)] string? DomainFrom);
    public record RowsAsk([Required, MaxLength(2048)] string Target, string? Scope = null, [Range(1, 100_000)] int Page = 1, [AllowedValues(50, 100, 200)] int PageSize = 50, [AllowedValues("asc", "desc")] string SortOrder = "desc", bool HideSpam = true,
        [AllowedValues("rank", "domainRank", "spamScore", "firstSeen")] string SortField = "firstSeen", RowFilters? Filters = null, [AllowedValues("one_per_domain", "as_is")] string Mode = "one_per_domain");
    public record DomainFilters(string? Include, string? Exclude, double? MinBacklinks, double? MaxBacklinks, double? MinRank, double? MaxRank, double? MinSpamScore, double? MaxSpamScore);
    public record DomainsAsk([Required, MaxLength(2048)] string Target, string? Scope = null, [Range(1, 100_000)] int Page = 1, [AllowedValues(50, 100, 200)] int PageSize = 50, [AllowedValues("asc", "desc")] string SortOrder = "desc",
        [AllowedValues("domain", "backlinks", "referringPages", "rank", "spamScore", "firstSeen", "brokenBacklinks")] string SortField = "backlinks", DomainFilters? Filters = null, bool HideSpam = false);
    public record PageFilters(string? Include, string? Exclude, double? MinBacklinks, double? MaxBacklinks, double? MinReferringDomains, double? MaxReferringDomains, double? MinRank, double? MaxRank);
    public record PagesAsk([Required, MaxLength(2048)] string Target, string? Scope = null, [Range(1, 100_000)] int Page = 1, [AllowedValues(50, 100, 200)] int PageSize = 50, [AllowedValues("asc", "desc")] string SortOrder = "desc",
        [AllowedValues("backlinks", "referringDomains", "rank", "brokenBacklinks")] string SortField = "backlinks", PageFilters? Filters = null);

    public record Summary(double? Rank, int? Backlinks, int? ReferringPages, int? ReferringDomains, int? BrokenBacklinks, int? BrokenPages, double? BacklinksSpamScore, double? TargetSpamScore, int? NewBacklinks, int? LostBacklinks, int? NewReferringDomains, int? LostReferringDomains);
    public record Trend(string Date, int? Backlinks, int? ReferringDomains, double? Rank);
    public record NewLost(string Date, int? NewBacklinks, int? LostBacklinks, int? NewReferringDomains, int? LostReferringDomains);
    public record Overview(string Target, string DisplayTarget, string Scope, Summary Summary, List<Trend> Trends, List<NewLost> NewLostTrends, string FetchedAt);

    /// <summary>What the provider is asked for: a host, or the full address of one page.</summary>
    record Asked(string Api, string Display, Target Target)
    {
        public bool Subdomains => Target.IncludeSubdomains;
        public string Scope => Target.Scope;
        public object Key => new { Api, Scope, Path = Scope == "subfolder" ? Target.Path : "" };
    }

    static Asked Parse(string input, string? scope)
    {
        var target = Targets.Parse(input, scope == "page" ? "exact_url" : scope);
        if (target.Scope != "exact_url") return new(target.Host, target.Display, target);
        if (input.Contains('?') || input.Contains('#')) throw AppError.Invalid("Remove the query string or fragment (? or #) to look up an exact page");
        var text = input.Trim();
        var url = $"{(text.StartsWith("http://", StringComparison.OrdinalIgnoreCase) ? "http" : "https")}://{target.UrlHost}{(target.Path == "" ? "/" : target.Path)}{(target.Path != "" && text.EndsWith('/') ? "/" : "")}";
        return new(url, url, target);
    }

    async Task<(List<JsonNode> Items, int? Total)> List(string path, Asked a, int limit, int offset, string? order, object[]? filters, string? mode = null)
    {
        var result = await api.Result($"/v3/backlinks/{path}/live", new { target = a.Api, include_subdomains = a.Subdomains, include_indirect_links = true, exclude_internal_backlinks = true, backlinks_status_type = "live", rank_scale = "one_hundred", limit, offset, order_by = order is null ? null : new[] { order }, mode, filters }, true);
        return (DataForSeo.Items(result).ToList(), result?["total_count"].Int());
    }

    static BacklinkRow Row(JsonNode b) => new BacklinkRow(b["domain_from"].Text(), b["url_from"].Text(), b["url_to"].Text(), b["anchor"].Text(), b["item_type"].Text(), b["dofollow"].Flag(),
            (b["rel_attributes"] ?? b["attributes"]).List().Select(r => r.Text()).OfType<string>().ToArray(), b["rank"].Number(), b["domain_from_rank"].Number(), b["page_from_rank"].Number(), (b["backlink_spam_score"] ?? b["backlinks_spam_score"]).Number(),
            b["first_seen"].Text(), (b["lost_date"] ?? b["last_seen"] ?? b["last_visited"]).Text(), b["is_lost"].Flag() ?? b["lost_date"] is not null, b["is_broken"].Flag() ?? false, b["links_count"].Int());

    static object[] Since(string field) => [field, ">=", $"{DateTime.UtcNow.AddDays(-7):yyyy-MM-dd} 00:00:00 +00:00"];

    /// <summary>Links found or lost in the last seven days, or simply the newest ones.</summary>
    public async Task<List<BacklinkRow>> Recent(string domain, string kind)
    {
        var field = kind == "lost" ? "last_seen" : "first_seen";
        var result = await api.Result("/v3/backlinks/backlinks/live", new { target = Targets.Domain(domain), include_subdomains = true, include_indirect_links = true, exclude_internal_backlinks = true, backlinks_status_type = kind == "lost" ? "lost" : "live", rank_scale = "one_hundred", limit = 25, order_by = new[] { $"{field},desc" }, mode = "one_per_domain", filters = kind == "all" ? null : new[] { Since(field) } }, true);
        return DataForSeo.Items(result).Select(Row).ToList();
    }

    public record NewDomain(string Domain, int? Backlinks, string? FirstSeen);

    /// <summary>Sites that linked here for the first time in the last seven days.</summary>
    public async Task<List<NewDomain>> RecentDomains(string domain)
    {
        var result = await api.Result("/v3/backlinks/referring_domains/live", new { target = Targets.Domain(domain), include_subdomains = true, include_indirect_links = true, exclude_internal_backlinks = true, backlinks_status_type = "live", rank_scale = "one_hundred", limit = 25, order_by = new[] { "first_seen,desc" }, filters = new[] { Since("first_seen") } }, true);
        return DataForSeo.Items(result).Where(d => d["domain"].Text() is not null).Select(d => new NewDomain(d["domain"].Text()!, d["backlinks"].Int(), d["first_seen"].Text())).ToList();
    }

    static int? Either(JsonNode? node, string name) => (node?[name] ?? node?[name.Replace("referring", "reffering")]).Int();

    [Rpc("backlinks/getBacklinksOverview")]
    public Task<Overview> GetOverview(Ctx ctx, Ask input)
    {
        var a = Parse(input.Target, input.Scope);
        return cache.GetOrSet(Cache.Key("backlinks:overview", a.Key), Keep, () => a.Scope == "subfolder" ? Folder(a) : Whole(a));
    }

    // The provider has no summary for a folder; count the links that point into it.
    async Task<Overview> Folder(Asked a)
    {
        var inside = new Filters().InFolder("url_to", a.Target).Build();
        var counts = await Task.WhenAll(List("backlinks", a, 1, 0, null, inside, "as_is"), List("backlinks", a, 1, 0, null, inside, "one_per_domain"));
        return new(a.Api, a.Display, "subfolder", new(null, counts[0].Total, null, counts[1].Total, null, null, null, null, null, null, null, null), [], [], Clock.NowIso());
    }

    async Task<Overview> Whole(Asked a)
    {
        var summary = api.Result("/v3/backlinks/summary/live", new { target = a.Api, include_subdomains = a.Subdomains, include_indirect_links = true, exclude_internal_backlinks = true, backlinks_status_type = "live", rank_scale = "one_hundred" }, true);
        var history = a.Scope == "exact_url" ? Task.FromResult(new List<JsonNode>()) : History(a.Api);
        await Task.WhenAll(summary, history);
        var s = await summary;
        var rows = (await history).Where(h => h["date"].Text() is { Length: >= 10 }).ToList();
        var trends = rows.Select(h => new Trend(h["date"].Text()![..10], h["backlinks"].Int(), h["referring_domains"].Int(), h["rank"].Number())).ToList();
        if (trends.Count > 0 && a.Subdomains) trends.Add(new(DateTime.UtcNow.ToString("yyyy-MM-dd"), s?["backlinks"].Int(), s?["referring_domains"].Int(), s?["rank"].Number()));
        return new(a.Api, a.Display, a.Scope, new(s?["rank"].Number(), s?["backlinks"].Int(), s?["referring_pages"].Int(), s?["referring_domains"].Int(), s?["broken_backlinks"].Int(), s?["broken_pages"].Int(), s?["backlinks_spam_score"].Number(),
                s?["info"]?["target_spam_score"].Number(), s?["new_backlinks"].Int(), s?["lost_backlinks"].Int(), Either(s, "new_referring_domains"), Either(s, "lost_referring_domains")), trends,
            rows.Select(h => new NewLost(h["date"].Text()![..10], h["new_backlinks"].Int(), h["lost_backlinks"].Int(), Either(h, "new_referring_domains"), Either(h, "lost_referring_domains"))).ToList(), Clock.NowIso());
    }

    async Task<List<JsonNode>> History(string host)
    {
        var until = DateTime.UtcNow.Date.AddDays(-1);
        try { return DataForSeo.Items(await api.Result("/v3/backlinks/history/live", new { target = host, date_from = until.AddYears(-1).ToString("yyyy-MM-dd"), date_to = until.ToString("yyyy-MM-dd"), rank_scale = "one_hundred" }, true)).ToList(); }
        // History exists for whole domains only; a subdomain still gets its totals.
        catch (AppError e) when (host.Count(c => c == '.') > 1) { log.LogInformation("No backlink history for {Host}: {Message}", host, e.Message); return []; }
    }

    async Task<LinkPage<T>> Page<T>(string path, Asked a, int page, int size, string order, object[]? filters, Func<JsonNode, T> map, string? mode = null) =>
        await cache.GetOrSet(Cache.Key("backlinks:" + path, new { a.Key, page, size, order, filters, mode }), Keep, async () =>
        {
            var offset = (page - 1) * size;
            var (items, total) = await List(path, a, size, offset, order, filters, mode);
            // The provider's total can overshoot; a short page is the real end.
            if (items.Count < size && (items.Count > 0 || offset == 0) && total > offset + items.Count) total = offset + items.Count;
            return new LinkPage<T>(items.Select(map).ToList(), total, DomainResearch.HasMore(offset, items.Count, total, size), page, size, Clock.NowIso());
        });

    [Rpc("backlinks/getBacklinksRows")]
    public Task<LinkPage<BacklinkRow>> GetRows(Ctx ctx, RowsAsk input)
    {
        var (a, f) = (Parse(input.Target, input.Scope), input.Filters);
        var filters = a.Scope == "subfolder" ? new Filters().InFolder("url_to", a.Target) : new();
        filters.Include("url_from", f?.Include).Exclude("url_from", f?.Exclude).Range("domain_from_rank", f?.MinDomainRank, f?.MaxDomainRank).Range("rank", f?.MinLinkAuthority, f?.MaxLinkAuthority).Range("backlink_spam_score", f?.MinSpamScore, f?.MaxSpamScore)
            .Is("dofollow", "=", f?.LinkType is { } type ? type == "dofollow" : null).Is("is_lost", "=", f?.HideLost == true ? false : null).Is("is_broken", "=", f?.HideBroken == true ? false : null)
            .Is("domain_from", "=", string.IsNullOrEmpty(f?.DomainFrom) ? null : f.DomainFrom);
        if (input.HideSpam) filters.Any(["backlink_spam_score", "<", SpamLimit], ["backlink_spam_score", "=", null!]);
        var sort = input.SortField switch { "rank" => "rank", "domainRank" => "domain_from_rank", "spamScore" => "backlink_spam_score", _ => "first_seen" };
        return Page("backlinks", a, input.Page, input.PageSize, $"{sort},{input.SortOrder}", filters.Build(), Row, input.Mode);
    }

    [Rpc("backlinks/getBacklinksReferringDomains")]
    public Task<LinkPage<ReferringDomain>> GetDomains(Ctx ctx, DomainsAsk input)
    {
        var (a, f) = (Parse(input.Target, input.Scope), input.Filters);
        if (a.Scope == "subfolder") throw AppError.Invalid("Referring domains can't be broken down for a subfolder — use the Backlinks tab, or switch to Domain or Subdomains scope.");
        var filters = new Filters().Include("domain", f?.Include).Exclude("domain", f?.Exclude).Range("backlinks", f?.MinBacklinks, f?.MaxBacklinks).Range("rank", f?.MinRank, f?.MaxRank).Range("backlinks_spam_score", f?.MinSpamScore, f?.MaxSpamScore)
            .Is("backlinks_spam_score", "<=", input.HideSpam ? SpamLimit : null);
        var sort = input.SortField switch { "referringPages" => "referring_pages", "spamScore" => "backlinks_spam_score", "firstSeen" => "first_seen", "brokenBacklinks" => "broken_backlinks", var same => same };
        return Page("referring_domains", a, input.Page, input.PageSize, $"{sort},{input.SortOrder}", filters.Build(), d => new ReferringDomain(d["domain"].Text(), d["backlinks"].Int(), d["referring_pages"].Int(), d["rank"].Number(), d["backlinks_spam_score"].Number(), d["first_seen"].Text(), d["broken_backlinks"].Int(), d["broken_pages"].Int()));
    }

    [Rpc("backlinks/getBacklinksTopPages")]
    public Task<LinkPage<LinkedPage>> GetPages(Ctx ctx, PagesAsk input)
    {
        var (a, f) = (Parse(input.Target, input.Scope), input.Filters);
        var filters = a.Scope == "subfolder" ? new Filters().InFolder("url", a.Target) : new();
        filters.Include("url", f?.Include).Exclude("url", f?.Exclude).Range("backlinks", f?.MinBacklinks, f?.MaxBacklinks).Range("referring_domains", f?.MinReferringDomains, f?.MaxReferringDomains).Range("rank", f?.MinRank, f?.MaxRank);
        var sort = input.SortField switch { "referringDomains" => "referring_domains", "brokenBacklinks" => "broken_backlinks", var same => same };
        return Page("domain_pages_summary", a, input.Page, input.PageSize, $"{sort},{input.SortOrder}", filters.Build(), p => new LinkedPage((p["page"] ?? p["url"]).Text(), p["backlinks"].Int(), p["referring_domains"].Int(), p["rank"].Number(), p["broken_backlinks"].Int()));
    }
}
