using System.ComponentModel.DataAnnotations;
using System.Text;
using Microsoft.EntityFrameworkCore;
using Seo.Api.Core;
using Seo.Api.Data;
using Seo.Api.Data.Entities;

namespace Seo.Api.Features;

/// <summary>What the team and its AI helpers know about a project's business: goals, competitors, key pages and past research.</summary>
public class ProjectContext(SeoDb db)
{
    public const int ProseLimit = 4000;
    const int LogSummary = 1000, LogDays = 90, LogShown = 20, MostCustom = 20, MostCompetitors = 100, MostPages = 100;
    const string Custom = "custom:";
    public static readonly (string Key, string Label)[] Keys = [("business_overview", "Business overview"), ("current_goal", "Current goal"), ("positioning", "Positioning"), ("writing_preferences", "Writing preferences")];

    public record Section(string Key, string Content, string UpdatedAt, string UpdatedBy);
    public record CustomSection(string Slug, string? Title, string Content, string UpdatedAt, string UpdatedBy);
    public record Competitor(string Id, string Domain, string? Name, string? Notes, string UpdatedAt, string UpdatedBy);
    public record KeyPage(string Id, string Url, string Role, string? Topic, string? Notes, string UpdatedAt, string UpdatedBy);
    public record LogEntry(string Id, string EntryDate, string Summary, string CreatedBy);
    public record TemplateName(string Name, string Description);
    public record View(string? BrandName, List<Section> Sections, string[] MissingSections, List<CustomSection> CustomSections, List<Competitor> Competitors, List<KeyPage> KeyPages, List<LogEntry> ResearchLog, List<TemplateName> ReportTemplates);

    public record CompetitorInput([Required, StringLength(255)] string Domain, [StringLength(120)] string? Name = null, [StringLength(500)] string? Notes = null);
    public record PageInput([Required, StringLength(2048)] string Url, [RegularExpression("hub|spoke|money|other")] string? Role = null, [StringLength(200)] string? Topic = null, [StringLength(500)] string? Notes = null);
    public record LogInput([Required, StringLength(ProseLimit)] string Summary);
    /// <summary>One change. Exactly one of the kinds is filled in; Title and Content belong to the sections.</summary>
    public record Change([StringLength(120)] string? BrandName = null, [RegularExpression("business_overview|current_goal|positioning|writing_preferences")] string? Section = null,
        [StringLength(60), RegularExpression("^[a-z0-9]+(?:-[a-z0-9]+)*$", ErrorMessage = "Use a lowercase slug like 'launch-plan'")] string? CustomSection = null, [StringLength(120)] string? Title = null, string? Content = null,
        [StringLength(60)] string? DeleteCustomSection = null, [MinLength(1), MaxLength(100)] CompetitorInput[]? AddCompetitors = null, [MinLength(1), MaxLength(100)] string[]? RemoveCompetitors = null,
        [MinLength(1), MaxLength(100)] PageInput[]? AddKeyPages = null, [MinLength(1), MaxLength(100)] string[]? RemoveKeyPages = null, [MinLength(1), MaxLength(100)] string[]? RemoveResearchLog = null, LogInput? AppendResearchLog = null);
    public record UpdateInput([Required, MinLength(1), MaxLength(50)] Change[] Updates);
    public record GoalInput([Required, StringLength(ProseLimit)] string Goal);

    [Rpc("projectContext/getProjectContext")]
    public Task<View> Get(Ctx ctx) => Read(ctx.ProjectId);

    public async Task<View> Read(string projectId)
    {
        var sections = (await db.ProjectContextSections.AsNoTracking().Where(s => s.ProjectId == projectId).ToListAsync()).ToDictionary(s => s.Key);
        return new(await db.Projects.Where(p => p.Id == projectId).Select(p => p.BrandName).SingleAsync(),
            Keys.Where(k => sections.ContainsKey(k.Key)).Select(k => sections[k.Key]).Select(s => new Section(s.Key, s.Content, s.UpdatedAt, s.UpdatedBy)).ToList(),
            Keys.Select(k => k.Key).Where(k => !sections.ContainsKey(k)).ToArray(),
            sections.Values.Where(s => s.Key.StartsWith(Custom)).OrderBy(s => s.Key, StringComparer.Ordinal).Select(s => new CustomSection(s.Key[Custom.Length..], s.Title, s.Content, s.UpdatedAt, s.UpdatedBy)).ToList(),
            await db.ProjectCompetitors.Where(c => c.ProjectId == projectId).OrderBy(c => c.Domain).Select(c => new Competitor(c.Id, c.Domain, c.Name, c.Notes, c.UpdatedAt, c.UpdatedBy)).ToListAsync(),
            await db.ProjectKeyPages.Where(p => p.ProjectId == projectId).OrderBy(p => p.Url).Select(p => new KeyPage(p.Id, p.Url, p.Role, p.Topic, p.Notes, p.UpdatedAt, p.UpdatedBy)).ToListAsync(),
            await db.ProjectResearchLogs.Where(l => l.ProjectId == projectId).OrderByDescending(l => l.EntryDate).ThenByDescending(l => l.CreatedAt).Take(LogShown).Select(l => new LogEntry(l.Id, l.EntryDate, l.Summary, l.CreatedBy)).ToListAsync(),
            await db.ReportTemplates.Where(t => t.ProjectId == projectId).OrderBy(t => t.Name).Select(t => new TemplateName(t.Name, t.Description)).ToListAsync());
    }

    /// <summary>Saves the goal given at sign-up. A goal that is already there stays.</summary>
    [Rpc("projectContext/saveProjectGoal")]
    public async Task SaveGoal(Ctx ctx, GoalInput input)
    {
        if (await db.ProjectContextSections.AnyAsync(s => s.ProjectId == ctx.ProjectId && s.Key == "current_goal")) return;
        db.ProjectContextSections.Add(new() { ProjectId = ctx.ProjectId, Key = "current_goal", Content = input.Goal.Trim(), UpdatedAt = Clock.NowIso(), UpdatedBy = "user" });
        await db.SaveChangesAsync();
    }

    [Rpc("projectContext/updateProjectContext")]
    public Task<View> Update(Ctx ctx, UpdateInput input) => Apply(ctx.ProjectId, input.Updates, "user");

    /// <summary>Makes all the changes, or none if one is not allowed. Author: user, agent or mcp.</summary>
    public async Task<View> Apply(string projectId, Change[] changes, string author)
    {
        var project = await db.Projects.SingleAsync(p => p.Id == projectId);
        var sections = (await db.ProjectContextSections.Where(s => s.ProjectId == projectId).ToListAsync()).ToDictionary(s => s.Key);
        var competitors = (await db.ProjectCompetitors.Where(c => c.ProjectId == projectId).ToListAsync()).ToDictionary(c => c.Domain);
        var pages = (await db.ProjectKeyPages.Where(p => p.ProjectId == projectId).ToListAsync()).ToDictionary(p => p.Url);
        var (now, today) = (Clock.NowIso(), DateTime.UtcNow.ToString("yyyy-MM-dd"));

        void Remove<T>(Dictionary<string, T> from, string key) where T : class { if (from.Remove(key, out var row)) db.Remove(row); }
        void Write(string key, string? title, string? text)
        {
            var content = (text ?? throw AppError.Invalid("content is required.")).Trim();
            if (content.Length > ProseLimit) throw AppError.Invalid($"Sections are capped at {ProseLimit} characters. Summarize instead of pasting.");
            if (content == "") { Remove(sections, key); return; }
            if (!sections.TryGetValue(key, out var row))
            {
                if (key.StartsWith(Custom) && sections.Keys.Count(k => k.StartsWith(Custom)) >= MostCustom) throw AppError.Invalid($"A project can hold {MostCustom} custom sections. Delete one first.");
                // The same row can be deleted and written again in one batch.
                row = db.ProjectContextSections.Local.FirstOrDefault(s => s.ProjectId == projectId && s.Key == key);
                if (row is null) db.Add(row = new() { ProjectId = projectId, Key = key });
                else db.Entry(row).State = EntityState.Modified;
                sections[key] = row;
            }
            (row.Title, row.Content, row.UpdatedAt, row.UpdatedBy) = (title ?? row.Title, content, now, author);
        }

        void One(Change c)
        {
            object?[] kinds = [c.BrandName, c.Section, c.CustomSection, c.DeleteCustomSection, c.AddCompetitors, c.RemoveCompetitors, c.AddKeyPages, c.RemoveKeyPages, c.RemoveResearchLog, c.AppendResearchLog];
            if (kinds.Count(k => k is not null) != 1) throw AppError.Invalid("Give exactly one change.");
            if (c.BrandName is not null) project.BrandName = c.BrandName.Trim() is { Length: > 0 } brand ? brand : null;
            else if (c.Section is not null) Write(c.Section, null, c.Content);
            else if (c.CustomSection is not null) Write(Custom + c.CustomSection, c.Title?.Trim(), c.Content);
            else if (c.DeleteCustomSection is not null) Remove(sections, Custom + c.DeleteCustomSection);
            else if (c.RemoveCompetitors is not null) foreach (var domain in c.RemoveCompetitors) Remove(competitors, Targets.Domain(domain));
            else if (c.RemoveKeyPages is not null) foreach (var url in c.RemoveKeyPages) Remove(pages, PageUrl(url));
            else if (c.RemoveResearchLog is not null) db.RemoveRange(db.ProjectResearchLogs.Where(l => l.ProjectId == projectId && c.RemoveResearchLog.Contains(l.Id)));
            else if (c.AppendResearchLog is not null) db.ProjectResearchLogs.Add(new() { Id = Guid.NewGuid().ToString(), ProjectId = projectId, EntryDate = today, Summary = Shorten(c.AppendResearchLog.Summary.Trim()), CreatedBy = author, CreatedAt = now });
            else if (c.AddCompetitors is not null)
                foreach (var add in c.AddCompetitors)
                {
                    var domain = Targets.Domain(add.Domain);
                    if (!competitors.TryGetValue(domain, out var row))
                    {
                        if (competitors.Count >= MostCompetitors) throw AppError.Invalid($"A project can track {MostCompetitors} competitors. Remove some first.");
                        db.Add(competitors[domain] = row = new() { Id = Guid.NewGuid().ToString(), ProjectId = projectId, Domain = domain });
                    }
                    (row.Name, row.Notes, row.UpdatedAt, row.UpdatedBy) = (add.Name?.Trim() ?? row.Name, add.Notes?.Trim() ?? row.Notes, now, author);
                }
            else
                foreach (var add in c.AddKeyPages!)
                {
                    var url = PageUrl(add.Url);
                    if (!pages.TryGetValue(url, out var row))
                    {
                        if (pages.Count >= MostPages) throw AppError.Invalid($"A project can hold {MostPages} key pages. This is a shortlist, not a page inventory.");
                        db.Add(pages[url] = row = new() { Id = Guid.NewGuid().ToString(), ProjectId = projectId, Url = url, Role = "other" });
                    }
                    (row.Role, row.Topic, row.Notes, row.UpdatedAt, row.UpdatedBy) = (add.Role ?? row.Role, add.Topic?.Trim() ?? row.Topic, add.Notes?.Trim() ?? row.Notes, now, author);
                }
        }

        for (var i = 0; i < changes.Length; i++)
            try { One(changes[i]); }
            catch (AppError e) { db.ChangeTracker.Clear(); throw new AppError(e.Code, $"updates[{i}] was rejected (nothing in this batch was applied): {e.Message}"); }
        if (changes.Any(c => c.AppendResearchLog is not null))
        {
            var oldest = DateTime.UtcNow.AddDays(-LogDays).ToString("yyyy-MM-dd");
            db.RemoveRange(db.ProjectResearchLogs.Where(l => l.ProjectId == projectId && l.EntryDate.CompareTo(oldest) < 0));
        }
        await db.SaveChangesAsync();
        return await Read(projectId);
    }

    static string Shorten(string text)
    {
        if (text.Length <= LogSummary) return text;
        var cut = text[..(LogSummary - 1)];
        return (char.IsHighSurrogate(cut[^1]) ? cut[..^1] : cut).TrimEnd() + "…";
    }

    static string PageUrl(string text)
    {
        text = text.Trim();
        if (!Uri.TryCreate(text.Contains("://") ? text : "https://" + text, UriKind.Absolute, out var uri) || uri.Scheme is not ("http" or "https") || uri.Host == "") throw AppError.Invalid($"Not a valid page URL: {text}");
        var url = new UriBuilder(uri) { Scheme = "https", Port = uri.IsDefaultPort ? -1 : uri.Port, Fragment = "", Host = Targets.WithoutWww(uri.IdnHost) }.Uri;
        return url.PathAndQuery == "/" ? url.AbsoluteUri.TrimEnd('/') : url.AbsoluteUri;
    }

    /// <summary>The same as text, for AI helpers. Empty sections are listed so they know what to ask about.</summary>
    public static string Markdown(View view)
    {
        var text = new StringBuilder("# Project context\n\n");
        void Part(string heading, IEnumerable<string> lines) { var body = string.Join('\n', lines); text.Append($"## {heading}\n\n{(body == "" ? "_Empty_" : body)}\n\n"); }
        static string Note(string? notes) => string.IsNullOrEmpty(notes) ? "" : $" ({notes})";
        if (!string.IsNullOrEmpty(view.BrandName)) Part("Brand name", [view.BrandName]);
        foreach (var (key, label) in Keys) Part(label, view.Sections.Where(s => s.Key == key).Select(s => s.Content));
        foreach (var s in view.CustomSections) Part(s.Title ?? s.Slug, [s.Content]);
        Part("Competitors", view.Competitors.Select(c => $"- {c.Domain}{(string.IsNullOrEmpty(c.Name) ? "" : $" — {c.Name}")}{Note(c.Notes)}"));
        Part("Key pages", view.KeyPages.Select(p => $"- {p.Url} — {p.Role}{(string.IsNullOrEmpty(p.Topic) ? "" : $" · {p.Topic}")}{Note(p.Notes)}"));
        var log = view.ResearchLog.Select(l => $"- {l.EntryDate}: {l.Summary} [id: {l.Id}]").ToList();
        if (log.Count >= LogShown) log.AddRange(["", $"_Older entries within the {LogDays}-day window are omitted._"]);
        Part(view.ResearchLog.Count == 0 ? "Research log" : $"Research log ({view.ResearchLog.Count} {(view.ResearchLog.Count == 1 ? "entry" : "entries")})", log);
        if (view.ReportTemplates.Count > 0) Part("Report templates", view.ReportTemplates.Select(t => $"- {t.Name}: {t.Description}"));
        return text.Append($"Missing sections: {(view.MissingSections.Length == 0 ? "none" : string.Join(", ", view.MissingSections))}").ToString();
    }
}
