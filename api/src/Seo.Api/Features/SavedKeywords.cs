using System.ComponentModel.DataAnnotations;
using System.Text.RegularExpressions;
using Microsoft.EntityFrameworkCore;
using Seo.Api.Core;
using Seo.Api.Data;
using Seo.Api.Data.Entities;
using Seo.Api.Providers;

namespace Seo.Api.Features;

/// <summary>The project's keyword list, its numbers and its tags.</summary>
public partial class SavedKeywords(SeoDb db, KeywordData data)
{
    public record Metric([Required] string Keyword, int? SearchVolume, double? Cpc, double? Competition, int? KeywordDifficulty, string? Intent, MonthVolume[]? MonthlySearches);
    public record SaveInput([Required, MinLength(1), MaxLength(500)] string[] Keywords, int? LocationCode, string? LanguageCode, [MaxLength(20)] string[]? Tags,
        [AllowedValues(null, "append", "replace")] string? TagMode, [MaxLength(500)] Metric[]? Metrics);
    public record ListInput([MaxLength(200)] string? Search, [MaxLength(20)] string[]? IncludeTerms, [MaxLength(20)] string[]? ExcludeTerms, int? MinVolume, int? MaxVolume,
        double? MinCpc, double? MaxCpc, int? MinDifficulty, int? MaxDifficulty, [MaxLength(50)] string[]? TagIds, [MaxLength(50)] string[]? TagNames,
        [Range(1, 1_000_000)] int Page = 1, [AllowedValues(50, 100, 250)] int PageSize = 50, string Sort = "createdAt", [AllowedValues("asc", "desc")] string Order = "desc");
    public record IdsInput([Required, MinLength(1), MaxLength(2000)] string[] SavedKeywordIds);
    public record RefreshInput(string[]? SavedKeywordIds);
    public record TagsInput([Required, MinLength(1), MaxLength(2000)] string[] SavedKeywordIds, [MaxLength(20)] string[]? AddTags, [MaxLength(50)] string[]? RemoveTagIds);
    public record TagInput([Required] string TagId, string? Name, [AllowedValues(null, "slate", "rose", "amber", "lime", "emerald", "sky", "violet", "fuchsia")] string? Color);
    public record TagIdInput([Required] string TagId);
    public record TagView(string Id, string Name, string NormalizedName, string? Color);
    public record Row(string Id, string ProjectId, string Keyword, int LocationCode, string LanguageCode, string CreatedAt, int? SearchVolume, float? Cpc, float? Competition,
        int? KeywordDifficulty, string? Intent, MonthVolume[] MonthlySearches, string? FetchedAt, IEnumerable<TagView> Tags);

    [GeneratedRegex(@"\s+")] private static partial Regex Spaces();
    static string TagName(string text) => Spaces().Replace(text.Trim(), " ") is { Length: > 0 and <= 64 } name ? name : throw AppError.Invalid("A tag needs 1 to 64 characters.");
    static TagView View(SavedKeywordTag t) => new(t.Id, t.Name, t.NormalizedName, t.Color);

    [Rpc("keywords/saveKeywords")]
    public async Task<object> Save(Ctx ctx, SaveInput input)
    {
        if (input.TagMode == "replace" && input.Tags is not { Length: > 0 }) throw AppError.Invalid("Replacement tags are required when tagMode is replace.");
        var (location, language) = Markets.Resolve(input.LocationCode, input.LanguageCode, ctx.Project.LocationCode, ctx.Project.LanguageCode);
        var keywords = input.Keywords.Select(KeywordData.Normalize).Where(k => k != "").Distinct().ToArray();
        var metrics = (input.Metrics ?? []).Select(m => new KeywordRow(KeywordData.Normalize(m.Keyword), m.SearchVolume, m.MonthlySearches ?? [], m.Cpc, m.Competition, m.KeywordDifficulty, m.Intent ?? "unknown"));
        await using var tx = await db.Database.BeginTransactionAsync();
        await data.Store(ctx.ProjectId, location, language, metrics.Where(m => keywords.Contains(m.Keyword)));
        await db.Database.ExecuteSqlAsync($"insert into saved_keywords (id, project_id, keyword, location_code, language_code) select gen_random_uuid()::text, {ctx.ProjectId}, k, {location}, {language} from unnest({keywords}) k on conflict do nothing");
        var ids = await db.SavedKeywords.Where(k => k.ProjectId == ctx.ProjectId && k.LocationCode == location && k.LanguageCode == language && keywords.Contains(k.Keyword)).Select(k => k.Id).ToArrayAsync();
        if (input.Tags is { Length: > 0 } tags)
        {
            var kept = (await AddTags(ctx.ProjectId, ids, tags)).Select(t => t.Id).ToArray();
            if (input.TagMode == "replace")
                await db.SavedKeywordTagAssignments.Where(a => ids.Contains(a.SavedKeywordId) && !kept.Contains(a.TagId)).ExecuteDeleteAsync();
        }
        await tx.CommitAsync();
        return new { Success = true, SavedKeywordIds = ids };
    }

    [Rpc("keywords/getSavedKeywords")]
    public async Task<object> List(Ctx ctx, ListInput input)
    {
        var (rows, total) = await Query(ctx, input, input.PageSize);
        var tags = await db.SavedKeywordTags.Where(t => t.ProjectId == ctx.ProjectId).OrderBy(t => t.NormalizedName)
            .Select(t => new { t.Id, t.Name, t.NormalizedName, t.Color, KeywordCount = db.SavedKeywordTagAssignments.Count(a => a.TagId == t.Id) }).ToListAsync();
        return new { Rows = rows, TotalCount = total, Tags = tags };
    }

    [Rpc("keywords/exportSavedKeywords")]
    public async Task<object> Export(Ctx ctx, ListInput input) => new { (await Query(ctx, input with { Page = 1 }, null)).Rows };

    public async Task<(List<Row> Rows, int Total)> Query(Ctx ctx, ListInput f, int? take)
    {
        var tagIds = (f.TagIds ?? []).ToList();
        if (f.TagNames is { Length: > 0 } names)
        {
            var normalized = names.Select(n => TagName(n).ToLowerInvariant()).ToArray();
            tagIds.AddRange(await db.SavedKeywordTags.Where(t => t.ProjectId == ctx.ProjectId && normalized.Contains(t.NormalizedName)).Select(t => t.Id).ToListAsync());
            if (tagIds.Count == 0) return ([], 0);
        }
        var query = from k in db.SavedKeywords.AsNoTracking().Where(k => k.ProjectId == ctx.ProjectId)
                    from m in db.KeywordMetrics.Where(m => m.ProjectId == k.ProjectId && m.Keyword == k.Keyword && m.LocationCode == k.LocationCode && m.LanguageCode == k.LanguageCode).DefaultIfEmpty()
                    select new { k, m };
        foreach (var term in (f.IncludeTerms ?? []).Append(f.Search ?? "").Select(t => t.Trim().ToLowerInvariant()).Where(t => t != "")) query = query.Where(x => x.k.Keyword.ToLower().Contains(term));
        foreach (var term in (f.ExcludeTerms ?? []).Select(t => t.Trim().ToLowerInvariant()).Where(t => t != "")) query = query.Where(x => !x.k.Keyword.ToLower().Contains(term));
        if (f.MinVolume is { } v1) query = query.Where(x => x.m!.SearchVolume >= v1);
        if (f.MaxVolume is { } v2) query = query.Where(x => x.m!.SearchVolume <= v2);
        if (f.MinCpc is { } c1) query = query.Where(x => x.m!.Cpc >= c1);
        if (f.MaxCpc is { } c2) query = query.Where(x => x.m!.Cpc <= c2);
        if (f.MinDifficulty is { } d1) query = query.Where(x => x.m!.KeywordDifficulty >= d1);
        if (f.MaxDifficulty is { } d2) query = query.Where(x => x.m!.KeywordDifficulty <= d2);
        if (tagIds.Count > 0) query = query.Where(x => db.SavedKeywordTagAssignments.Any(a => a.SavedKeywordId == x.k.Id && tagIds.Contains(a.TagId)));
        var total = await query.CountAsync();
        var down = f.Order == "desc";
        // Keywords without a number go last in either direction.
        var ordered = f.Sort switch
        {
            "keyword" => down ? query.OrderByDescending(x => x.k.Keyword) : query.OrderBy(x => x.k.Keyword),
            "searchVolume" => down ? query.OrderBy(x => x.m!.SearchVolume == null).ThenByDescending(x => x.m!.SearchVolume) : query.OrderBy(x => x.m!.SearchVolume),
            "cpc" => down ? query.OrderBy(x => x.m!.Cpc == null).ThenByDescending(x => x.m!.Cpc) : query.OrderBy(x => x.m!.Cpc),
            "competition" => down ? query.OrderBy(x => x.m!.Competition == null).ThenByDescending(x => x.m!.Competition) : query.OrderBy(x => x.m!.Competition),
            "keywordDifficulty" => down ? query.OrderBy(x => x.m!.KeywordDifficulty == null).ThenByDescending(x => x.m!.KeywordDifficulty) : query.OrderBy(x => x.m!.KeywordDifficulty),
            "fetchedAt" => down ? query.OrderBy(x => x.m!.FetchedAt == null).ThenByDescending(x => x.m!.FetchedAt) : query.OrderBy(x => x.m!.FetchedAt),
            "createdAt" => down ? query.OrderByDescending(x => x.k.CreatedAt) : query.OrderBy(x => x.k.CreatedAt),
            _ => throw AppError.Invalid("Unknown sort"),
        };
        var page = ordered.ThenBy(x => x.k.Id).AsQueryable();
        if (take is { } size) page = page.Skip((f.Page - 1) * size).Take(size);
        var found = await page.ToListAsync();
        var ids = found.Select(x => x.k.Id).ToArray();
        var tags = (await (from a in db.SavedKeywordTagAssignments join t in db.SavedKeywordTags on a.TagId equals t.Id where ids.Contains(a.SavedKeywordId) orderby t.NormalizedName select new { a.SavedKeywordId, t }).ToListAsync())
            .ToLookup(x => x.SavedKeywordId, x => View(x.t));
        return (found.Select(x => new Row(x.k.Id, x.k.ProjectId, x.k.Keyword, x.k.LocationCode, x.k.LanguageCode, x.k.CreatedAt, x.m?.SearchVolume, x.m?.Cpc, x.m?.Competition,
            x.m?.KeywordDifficulty, x.m?.Intent, Json.Read<MonthVolume[]>(x.m?.MonthlySearches) ?? [], x.m?.FetchedAt, tags[x.k.Id])).ToList(), total);
    }

    [Rpc("keywords/removeSavedKeywords")]
    public async Task<object> Remove(Ctx ctx, IdsInput input) =>
        new { Success = true, DeletedCount = await db.SavedKeywords.Where(k => k.ProjectId == ctx.ProjectId && input.SavedKeywordIds.Contains(k.Id)).ExecuteDeleteAsync() };

    [Rpc("keywords/refreshSavedKeywordMetrics")]
    public async Task<object> Refresh(Ctx ctx, RefreshInput input)
    {
        var rows = await db.SavedKeywords.AsNoTracking().Where(k => k.ProjectId == ctx.ProjectId && (input.SavedKeywordIds == null || input.SavedKeywordIds.Contains(k.Id))).ToListAsync();
        var updated = 0;
        foreach (var market in rows.GroupBy(r => (r.LocationCode, r.LanguageCode)))
        {
            var metrics = await data.Metrics(market.Select(r => r.Keyword).ToList(), market.Key.LocationCode, market.Key.LanguageCode);
            await data.Store(ctx.ProjectId, market.Key.LocationCode, market.Key.LanguageCode, metrics);
            updated += metrics.Count;
        }
        return new { Updated = updated };
    }

    [Rpc("keywords/updateSavedKeywordTags")]
    public async Task<object> UpdateTags(Ctx ctx, TagsInput input)
    {
        if (input.AddTags is not { Length: > 0 } && input.RemoveTagIds is not { Length: > 0 }) throw AppError.Invalid("Add or remove at least one tag.");
        var ids = await db.SavedKeywords.Where(k => k.ProjectId == ctx.ProjectId && input.SavedKeywordIds.Contains(k.Id)).Select(k => k.Id).ToArrayAsync();
        var added = input.AddTags is { Length: > 0 } names && ids.Length > 0 ? await AddTags(ctx.ProjectId, ids, names) : [];
        var removing = input.RemoveTagIds is { Length: > 0 } wanted ? await db.SavedKeywordTags.Where(t => t.ProjectId == ctx.ProjectId && wanted.Contains(t.Id)).Select(t => t.Id).ToArrayAsync() : [];
        var removed = await db.SavedKeywordTagAssignments.Where(a => ids.Contains(a.SavedKeywordId) && removing.Contains(a.TagId)).ExecuteDeleteAsync();
        return new { Success = true, TaggedCount = ids.Length, AddedTags = added, RemovedTagIds = removing, RemovedAssignments = removed };
    }

    async Task<List<TagView>> AddTags(string projectId, string[] keywordIds, string[] tags)
    {
        var names = tags.Select(TagName).DistinctBy(n => n.ToLowerInvariant()).ToArray();
        var normalized = names.Select(n => n.ToLowerInvariant()).ToArray();
        await db.Database.ExecuteSqlAsync($"insert into saved_keyword_tags (id, project_id, name, normalized_name) select gen_random_uuid()::text, {projectId}, n, z from unnest({names}, {normalized}) t(n, z) on conflict do nothing");
        var rows = await db.SavedKeywordTags.AsNoTracking().Where(t => t.ProjectId == projectId && normalized.Contains(t.NormalizedName)).OrderBy(t => t.NormalizedName).ToListAsync();
        await db.Database.ExecuteSqlAsync($"insert into saved_keyword_tag_assignments (saved_keyword_id, tag_id) select k, t from unnest({keywordIds}) k cross join unnest({rows.Select(r => r.Id).ToArray()}) t on conflict do nothing");
        return rows.Select(View).ToList();
    }

    [Rpc("keywords/updateSavedKeywordTag")]
    public async Task<object> UpdateTag(Ctx ctx, TagInput input)
    {
        var tag = await db.SavedKeywordTags.FirstOrDefaultAsync(t => t.ProjectId == ctx.ProjectId && t.Id == input.TagId);
        if (tag is null) return new { Success = false };
        if (input.Name is not null) { tag.Name = TagName(input.Name); tag.NormalizedName = tag.Name.ToLowerInvariant(); }
        // A lone null color means back to the automatic one.
        if (input.Color is not null || input.Name is null) tag.Color = input.Color;
        try { await db.SaveChangesAsync(); }
        catch (DbUpdateException) { throw new AppError("CONFLICT", "Another tag already has this name."); }
        return new { Success = true, Tag = View(tag) };
    }

    [Rpc("keywords/deleteSavedKeywordTag")]
    public async Task<object> DeleteTag(Ctx ctx, TagIdInput input)
    {
        var used = await db.SavedKeywordTagAssignments.CountAsync(a => a.TagId == input.TagId && db.SavedKeywordTags.Any(t => t.Id == a.TagId && t.ProjectId == ctx.ProjectId));
        if (used > 0) throw new AppError("CONFLICT", $"Tag is attached to {used} keyword{(used == 1 ? "" : "s")}. Remove the tag from those keywords first.");
        return new { Success = await db.SavedKeywordTags.Where(t => t.ProjectId == ctx.ProjectId && t.Id == input.TagId).ExecuteDeleteAsync() > 0 };
    }
}
