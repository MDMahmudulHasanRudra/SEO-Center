using System.ComponentModel.DataAnnotations;
using System.Security.Cryptography;
using System.Text;
using System.Text.Json.Nodes;
using Microsoft.EntityFrameworkCore;
using Seo.Api.Core;
using Seo.Api.Data;
using Seo.Api.Providers;

namespace Seo.Api.Features;

/// <summary>Free facts about the project's own website: the links to it and its searches on Bing.</summary>
public class BingData(SeoDb db, Bing bing, Cache cache, IConfiguration config)
{
    const int MaxRequests = 300, MaxShown = 10_000, MaxImported = 50_000;

    public record Link(string Source, string Target, string Anchor, int? Pages = null);
    public record Row(string Website, string Source, string Target, string Anchor, int? Pages, string Origin, bool New, bool Lost);
    public record Look(string Origin, DateTime At, bool Complete, int Found);
    public record Links(string Domain, List<Look> Looks, List<Row> Rows, bool Truncated);
    public record Outcome(bool Ok, string Message);
    public record ImportInput([Required, MaxLength(8_000_000)] string Text);
    public record Search(string Query, int Clicks, int Impressions, double? Position);
    public record Searches(bool Ok, string? Message, string? From, string? To, List<Search> Rows);

    sealed record Stored(string Origin, string Source, string Target, string Anchor, int? Pages, DateTime FirstSeen, DateTime LastSeen);

    string? Key => config["Bing:ApiKey"]?.Trim() is { Length: > 0 } key ? key : null;

    [Rpc("bing/getLinks")]
    public async Task<Links> Get(Ctx ctx)
    {
        var looks = await db.Database.SqlQuery<Look>($"""
            select origin as "Origin", created_at as "At", complete as "Complete", found as "Found" from bing_looks where project_id = {ctx.ProjectId} order by created_at desc
            """).ToListAsync();
        var stored = await db.Database.SqlQuery<Stored>($"""
            select origin as "Origin", source as "Source", target as "Target", anchor as "Anchor", pages as "Pages", first_seen as "FirstSeen", last_seen as "LastSeen"
            from bing_links where project_id = {ctx.ProjectId} order by last_seen desc, source limit {MaxShown + 1}
            """).ToListAsync();
        var byOrigin = looks.ToLookup(l => l.Origin);
        var rows = stored.Take(MaxShown).Select(s =>
        {
            var (isNew, lost) = Compare(s.FirstSeen, s.LastSeen, byOrigin[s.Origin].ToList());
            return new Row(Website(s.Source), s.Source, s.Target, s.Anchor, s.Pages, s.Origin, isNew, lost);
        }).ToList();
        return new(ctx.Project.Domain ?? "", looks.DistinctBy(l => l.Origin).ToList(), rows, stored.Count > MaxShown);
    }

    /// <summary>
    /// New: first seen in the newest look, when an earlier complete look could have shown it.
    /// Lost: there at the last complete look before, and not in the newest complete one. Looks are newest first.
    /// </summary>
    public static (bool New, bool Lost) Compare(DateTime firstSeen, DateTime lastSeen, IReadOnlyList<Look> looks)
    {
        if (looks.Count == 0 || looks.Skip(1).FirstOrDefault(l => l.Complete) is not { } before) return (false, false);
        var latest = looks[0];
        return (firstSeen >= latest.At, latest.Complete && lastSeen < latest.At && lastSeen >= before.At);
    }

    public static string Website(string source) =>
        Uri.TryCreate(source.Contains("://") ? source : "https://" + source, UriKind.Absolute, out var u) && u.Host != "" ? Bing.Bare(u.Host) : source;

    const string NotYours = "Bing on this server belongs to another team, so their numbers are not shown here. You can still import a links file.";

    // The one Bing key opens every website verified in its owner's account, so only the organization that set the server up may use it.
    async Task<bool> OwnsKey(Ctx ctx) => await db.Organizations.OrderBy(o => o.CreatedAt).ThenBy(o => o.Id).Select(o => o.Id).FirstOrDefaultAsync() == ctx.OrganizationId;

    [Rpc("bing/refreshLinks")]
    public async Task<Outcome> Refresh(Ctx ctx)
    {
        if (!await OwnsKey(ctx)) return new(false, NotYours);
        if (Key is not { } key) return new(false, "Connect Bing Webmaster Tools first.");
        if (ctx.Project.Domain is not { Length: > 0 } domain) return new(false, "Add the project's website first.");
        using var stop = new CancellationTokenSource(TimeSpan.FromSeconds(100));
        var found = new List<Link>();
        var complete = true;
        string? trouble = null;
        try
        {
            var sites = await bing.Sites(key, stop.Token);
            if (Bing.Match(sites, domain) is not { } site)
                return new(false, $"{domain} is not in your Bing account yet. Open bing.com/webmasters, choose Add a site, then Import from Google Search Console (or add {domain} by hand and follow Bing's steps). Then press this button again.");
            if (!site.Verified) return new(false, $"{domain} is in your Bing account but not verified. Open bing.com/webmasters and finish verifying it, then press this button again.");

            var asked = 0;
            var pages = new List<string>();
            try
            {
                for (int page = 0, total = 1; page < total; page++)
                {
                    if (asked++ >= 40) { complete = false; break; }
                    var answer = await bing.Get(key, "GetLinkCounts", stop.Token, ("siteUrl", site.Url), ("page", page.ToString()));
                    if (answer?["Links"] is not JsonArray list) throw new BingError(0, "Bing sent a list of links this app could not read.");
                    pages.AddRange(list.Select(l => Bing.Text(l?["Url"])).Where(u => u != ""));
                    total = (int)Bing.Number(answer["TotalPages"]);
                }
                var quoted = false;
                foreach (var target in pages.Distinct())
                {
                    for (int page = 0, total = 1; page < total && complete; page++)
                    {
                        if (asked++ >= MaxRequests || found.Count >= MaxImported) { complete = false; break; }
                        var (details, count, usedQuotes) = await Sources(key, site.Url, target, page, quoted, stop.Token);
                        (quoted, total) = (usedQuotes, count);
                        found.AddRange(details.Select(d => new Link(Bing.Text(d?["Url"]), target, Bing.Text(d?["AnchorText"]))).Where(l => l.Source != ""));
                    }
                    if (!complete) break;
                }
            }
            // What arrived before Bing stopped answering is still worth keeping.
            catch (BingError e) when (found.Count > 0) { (complete, trouble) = (false, e.Message); }
        }
        catch (BingError e) { return new(false, e.Message); }

        var links = External(found, domain);
        await Save(ctx.ProjectId, "bing", links, complete);
        var message = links.Count == 0 ? "Bing lists no links to your website yet. New sites can take some weeks to show any." : $"Bing lists {links.Count} link{(links.Count == 1 ? "" : "s")}.";
        if (!complete) message += $" This is only part of the list{(trouble is null ? "" : $" ({trouble})")}, so nothing is marked as lost this time.";
        return new(true, message);
    }

    /// <summary>Microsoft's example sends the page as a quoted, slash-escaped JSON string, so that is the second try.</summary>
    async Task<(JsonArray Details, int Pages, bool Quoted)> Sources(string key, string site, string target, int page, bool quoted, CancellationToken stop)
    {
        async Task<(JsonArray, int, bool)> Ask(bool quote)
        {
            var link = quote ? "\"" + target.Replace("/", "\\/") + "\"" : target;
            var answer = await bing.Get(key, "GetUrlLinks", stop, ("siteUrl", site), ("link", link), ("page", page.ToString()));
            return answer?["Details"] is JsonArray details ? (details, (int)Bing.Number(answer["TotalPages"]), quote) : throw new BingError(0, "Bing sent a list of links this app could not read.");
        }
        if (quoted) return await Ask(true);
        (JsonArray, int, bool) plain;
        try { plain = await Ask(false); }
        catch (BingError e) when (e.Code is 7 or 8) { return await Ask(true); }
        if (page > 0 || plain.Item1.Count > 0) return plain;
        try { return await Ask(true) is var second && second.Item1.Count > 0 ? second : plain; }
        catch (BingError e) when (e.Code is 7 or 8) { return plain; }
    }

    /// <summary>Links from the website itself say nothing about who else links to it.</summary>
    static List<Link> External(IEnumerable<Link> links, string domain)
    {
        var own = Bing.Bare(domain);
        return links.Where(l => Website(l.Source) is var site && site != own && !site.EndsWith("." + own))
            .Select(l => l with { Source = Cut(l.Source, 2000), Target = Cut(l.Target, 2000), Anchor = Cut(l.Anchor.Trim(), 300) })
            .DistinctBy(l => (l.Source, l.Target, l.Anchor)).ToList();
    }

    static string Cut(string text, int length) => text.Length <= length ? text : text[..length];

    async Task Save(string projectId, string origin, List<Link> links, bool complete)
    {
        var now = DateTime.UtcNow;
        var keys = links.Select(l => Convert.ToHexStringLower(SHA256.HashData(Encoding.UTF8.GetBytes($"{l.Source}\n{l.Target}\n{l.Anchor}")))).ToArray();
        var (sources, targets, anchors) = (links.Select(l => l.Source).ToArray(), links.Select(l => l.Target).ToArray(), links.Select(l => l.Anchor).ToArray());
        var pages = links.Select(l => l.Pages ?? -1).ToArray();
        await using var transaction = await db.Database.BeginTransactionAsync();
        await db.Database.ExecuteSqlAsync($"""
            insert into bing_links (project_id, origin, key, source, target, anchor, pages, first_seen, last_seen)
            select {projectId}, {origin}, k, s, t, a, nullif(p, -1), {now}, {now} from unnest({keys}, {sources}, {targets}, {anchors}, {pages}) as u(k, s, t, a, p)
            on conflict (project_id, origin, key) do update set last_seen = excluded.last_seen, pages = excluded.pages
            """);
        await db.Database.ExecuteSqlAsync($"insert into bing_looks (project_id, origin, complete, found, created_at) values ({projectId}, {origin}, {complete}, {links.Count}, {now})");
        await transaction.CommitAsync();
    }

    [Rpc("bing/importLinks")]
    public async Task<Outcome> Import(Ctx ctx, ImportInput input)
    {
        if (ctx.Project.Domain is not { Length: > 0 } domain) return new(false, "Add the project's website first.");
        var (origin, parsed, problem) = LinkExport.Read(input.Text);
        if (problem is not null) return new(false, problem);
        var links = External(parsed, domain);
        if (links.Count == 0) return new(false, "The file has no links from other websites.");
        var kept = links.Take(MaxImported).ToList();
        await Save(ctx.ProjectId, origin, kept, kept.Count == links.Count);
        return new(true, $"Imported {kept.Count} row{(kept.Count == 1 ? "" : "s")} from {LinkExport.Name(origin)}.{(kept.Count < links.Count ? $" The file had more than {MaxImported:N0}; the rest was left out." : "")}");
    }

    [Rpc("bing/getSearches")]
    public async Task<Searches> GetSearches(Ctx ctx)
    {
        Searches No(string message) => new(false, message, null, null, []);
        if (!await OwnsKey(ctx)) return No(NotYours);
        if (Key is not { } key) return No("Connect Bing Webmaster Tools first.");
        if (ctx.Project.Domain is not { Length: > 0 } domain) return No("Add the project's website first.");
        using var stop = new CancellationTokenSource(TimeSpan.FromSeconds(40));
        try
        {
            // Bing refreshes these about weekly; a day keeps the page quick and the key's allowance unused.
            return await cache.GetOrSet(Cache.Key("bing-searches", new { domain, key }), TimeSpan.FromDays(1), async () =>
            {
                if (Bing.Match(await bing.Sites(key, stop.Token), domain) is not { Verified: true } site)
                    throw new BingError(14, $"{domain} is not verified in your Bing account. Open bing.com/webmasters, choose Add a site, then Import from Google Search Console.");
                return await bing.Get(key, "GetQueryStats", stop.Token, ("siteUrl", site.Url)) is JsonArray rows ? Total(rows) : throw new BingError(0, "Bing sent search numbers this app could not read.");
            });
        }
        catch (BingError e) { return No(e.Message); }
    }

    /// <summary>Bing sends a row per search and date; this adds them up. Position is weighted by how often it was shown.</summary>
    public static Searches Total(JsonArray rows)
    {
        var all = rows.OfType<JsonObject>().Select(r => (Query: Bing.Text(r["Query"]), Day: Bing.Day(Bing.Text(r["Date"])), Clicks: Bing.Number(r["Clicks"]), Shown: Bing.Number(r["Impressions"]), Position: Bing.Number(r["AvgImpressionPosition"])))
            .Where(r => r.Query != "").ToList();
        var days = all.Where(r => r.Day is not null).Select(r => r.Day!.Value).Order().ToList();
        var totals = all.GroupBy(r => r.Query).Select(g =>
        {
            var placed = g.Where(r => r.Position > 0 && r.Shown > 0).ToList();
            double? position = placed.Count == 0 ? null : Math.Round(placed.Sum(r => r.Position * r.Shown) / placed.Sum(r => r.Shown), 1);
            return new Search(g.Key, (int)g.Sum(r => r.Clicks), (int)g.Sum(r => r.Shown), position);
        }).OrderByDescending(s => s.Clicks).ThenByDescending(s => s.Impressions).Take(500).ToList();
        return new(true, null, days.Count > 0 ? days[0].ToString("yyyy-MM-dd") : null, days.Count > 0 ? days[^1].ToString("yyyy-MM-dd") : null, totals);
    }
}

/// <summary>Reads the link files people can download from Google Search Console, Bing Webmaster Tools and Ahrefs.</summary>
public static class LinkExport
{
    public static string Name(string origin) => origin switch
    {
        "google-pages" => "Google Search Console (linking pages)",
        "google-sites" => "Google Search Console (top linking sites)",
        "ahrefs" => "Ahrefs",
        "bing-file" => "a Bing export",
        _ => "Bing",
    };

    public static (string Origin, List<BingData.Link> Links, string? Problem) Read(string text)
    {
        var rows = Csv(text.TrimStart('﻿'));
        if (rows.Count < 2) return ("", [], "The file is empty. Export it again and choose CSV.");
        var header = rows[0].Select(h => h.Trim().ToLowerInvariant()).ToList();
        int Column(params string[] names) => names.Select(n => header.IndexOf(n)).FirstOrDefault(i => i >= 0, -1);

        var source = Column("referring page url", "linking page", "source url", "source page", "referring page", "url from", "source", "url");
        var target = Column("target url", "target page", "url to", "destination url", "linked page", "target");
        var anchor = Column("anchor", "anchor text", "link anchor");
        var site = Column("site", "linking site", "referring domain", "domain");
        var pages = Column("linking pages", "backlinks", "links to target");

        string origin;
        if (source >= 0)
            origin = header.Contains("referring page url") ? "ahrefs" : header.Contains("linking page") || header.Contains("last crawled") ? "google-pages" : "bing-file";
        else if (site >= 0 && pages >= 0) origin = header[site] == "site" ? "google-sites" : "ahrefs";
        else return ("", [], "This does not look like a list of links. Use Search Console's “Latest links” or “Top linking sites” export (in English), Bing's backlinks export or Ahrefs' backlinks CSV.");

        var from = source >= 0 ? source : site;
        static string At(List<string> row, int i) => i >= 0 && i < row.Count ? row[i].Trim() : "";
        var links = rows.Skip(1).Select(r => new BingData.Link(At(r, from), At(r, target), At(r, anchor),
                source < 0 && int.TryParse(At(r, pages).Replace(",", ""), out var n) && n >= 0 ? n : null))
            // Only web addresses and host names; a stray total or note row is neither.
            .Where(l => Uri.TryCreate(l.Source.Contains("://") ? l.Source : "https://" + l.Source, UriKind.Absolute, out var u) && u.Scheme is "http" or "https" && u.Host.Contains('.'))
            .ToList();
        return links.Count == 0 ? (origin, links, "No web addresses were found in the file.") : (origin, links, null);
    }

    /// <summary>Comma, semicolon or tab, whichever the first line uses most; quoted cells may hold any of them.</summary>
    public static List<List<string>> Csv(string text)
    {
        var first = text.Split('\n', 2)[0];
        var separator = new[] { ',', '\t', ';' }.MaxBy(c => first.Count(x => x == c));
        var (rows, row, cell, quoted) = (new List<List<string>>(), new List<string>(), new StringBuilder(), false);
        void EndRow()
        {
            row.Add(cell.ToString());
            cell.Clear();
            if (row.Any(c => c != "")) rows.Add(row);
            row = [];
        }
        for (var i = 0; i < text.Length; i++)
        {
            var c = text[i];
            if (quoted)
            {
                if (c != '"') cell.Append(c);
                else if (i + 1 < text.Length && text[i + 1] == '"') { cell.Append('"'); i++; }
                else quoted = false;
            }
            else if (c == '"' && cell.Length == 0) quoted = true;
            else if (c == separator) { row.Add(cell.ToString()); cell.Clear(); }
            else if (c == '\n') EndRow();
            else if (c != '\r') cell.Append(c);
        }
        EndRow();
        return rows;
    }
}
