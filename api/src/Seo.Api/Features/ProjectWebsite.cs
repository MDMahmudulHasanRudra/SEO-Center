using System.ComponentModel.DataAnnotations;
using Microsoft.EntityFrameworkCore;
using Seo.Api.Core;
using Seo.Api.Data;
using Seo.Api.Data.Entities;
using Seo.Api.Providers;

namespace Seo.Api.Features;

/// <summary>Saves what website research found after someone has looked it over.</summary>
public class ProjectWebsite(SeoDb db, AiResearch ai, WebsiteResearch research)
{
    public record RivalInput([Required, StringLength(255)] string Domain, [StringLength(120)] string? Name = null, [StringLength(500)] string? Notes = null);
    public record TopicInput([Required, StringLength(120)] string Name, [Required, Length(5, 5)] string[] Prompts);
    public record SaveInput([Required, StringLength(120)] string Name, [Required, StringLength(2000)] string Domain, [Required, StringLength(ProjectContext.ProseLimit)] string Overview, [Required, MaxLength(100)] RivalInput[] Competitors,
        [MaxLength(5)] TopicInput[]? SuggestedTopics = null, [MaxLength(15)] string[]? SuggestedKeywords = null);
    public record SavedSetup(Project Project, bool SeededTracking, bool KeywordsIgnored);

    [Rpc("projectWebsite/saveProjectWebsiteSetup")]
    public async Task<object> Save(Ctx ctx, SaveInput input) => ProjectShape((await Save(ctx, input, "user")).Project);
    public static object ProjectShape(Project p) => new { p.Id, p.OrganizationId, p.Name, p.BrandName, p.Domain, p.LocationCode, p.LanguageCode, p.CreatedAt, p.ArchivedAt, p.AiResearchKeywords, p.IndexnowKey, p.AnalyticsProvider };

    public async Task<WebsiteResearch.Found> Research(Ctx ctx, string website) { CostScope.Current = ctx; return await research.Run(website, ctx.Project); }

    public async Task<SavedSetup> Save(Ctx ctx, SaveInput input, string author)
    {
        var topics = (input.SuggestedTopics ?? []).Select(t => new WebsiteResearch.Topic(t.Name.Trim(), t.Prompts.Select(p => p.Trim()).ToArray())).ToArray();
        if (topics.Any(t => t.Name.Split((char[]?)null, StringSplitOptions.RemoveEmptyEntries).Length is 0 or > 5)) throw AppError.Invalid("Generated topic names must contain five words or fewer.");
        if (topics.DistinctBy(t => WebsiteResearch.Same(t.Name)).Count() != topics.Length) throw AppError.Invalid("Generated topics must be unique.");
        var texts = topics.Take(WebsiteResearch.TrackedTopics).SelectMany(t => t.Prompts).Select(WebsiteResearch.Same).ToArray();
        if (texts.Contains("") || texts.Distinct().Count() != texts.Length) throw AppError.Invalid("Generated prompts must be unique.");

        var project = await db.Projects.SingleAsync(p => p.Id == ctx.ProjectId && p.ArchivedAt == null);
        if (string.IsNullOrEmpty(project.Domain)) project.Domain = Targets.Domain(input.Domain);
        project.BrandName = AiVisibility.IsDefaultName(input.Name) ? null : input.Name.Trim();
        var now = Clock.NowIso();
        // Things someone already wrote stay as they are.
        if (!await db.ProjectContextSections.AnyAsync(s => s.ProjectId == project.Id && s.Key == "business_overview"))
            db.ProjectContextSections.Add(new() { ProjectId = project.Id, Key = "business_overview", Content = input.Overview.Trim(), UpdatedAt = now, UpdatedBy = author });
        if (!await db.ProjectCompetitors.AnyAsync(c => c.ProjectId == project.Id))
            foreach (var rival in input.Competitors.Select(c => c with { Domain = Targets.Domain(c.Domain) }).DistinctBy(c => c.Domain))
            {
                if (rival.Domain == project.Domain) throw AppError.Invalid("Your own website cannot be a competitor.");
                db.ProjectCompetitors.Add(new() { Id = Guid.NewGuid().ToString(), ProjectId = project.Id, Domain = rival.Domain, Name = string.IsNullOrWhiteSpace(rival.Name) ? null : rival.Name.Trim(), Notes = rival.Notes?.Trim() ?? "", UpdatedAt = now, UpdatedBy = author });
            }
        await db.SaveChangesAsync();
        var before = KeywordSuggestions.Topics(project.AiResearchKeywords).Select(WebsiteResearch.Same).ToHashSet();
        await ai.SaveTopics(project.Id, topics, input.SuggestedKeywords ?? []);
        var seeded = await ai.StartTracking(project, topics);
        await ai.ForgetSetup(project.Id);
        await db.Entry(project).ReloadAsync();
        return new(project, seeded, before.Count > 0 && topics.Select(t => t.Name).Concat(input.SuggestedKeywords ?? []).Any(k => !before.Contains(WebsiteResearch.Same(k))));
    }
}
