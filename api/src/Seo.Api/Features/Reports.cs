using System.ComponentModel.DataAnnotations;
using System.Security.Cryptography;
using System.Text;
using System.Text.RegularExpressions;
using Microsoft.EntityFrameworkCore;
using Seo.Api.Core;
using Seo.Api.Data;
using Seo.Api.Data.Entities;

namespace Seo.Api.Features;

/// <summary>Finished HTML reports written by an AI assistant, kept per project and shareable by link.</summary>
public partial class Reports(SeoDb db)
{
    public const int MaxHtml = 500_000, MaxPerProject = 10_000, MaxTitle = 120, MaxSummary = 2500;
    const long MaxPerWorkspace = 5_000_000_000;

    public record ListInput([Range(1, 100)] int Limit = 20, [Range(0, int.MaxValue)] int Offset = 0);
    public record ReportInput([Required] string ReportId);
    public record Meta(string Id, string ProjectId, string Title, string Summary, string? Skill, string? TemplateId, string CreatedBy, string CreatedByUserId, int SizeBytes, bool? SkillsOutdated, string? ShareToken, string? SharedAt, string CreatedAt, string UpdatedAt);
    public record Item(string Id, string ProjectId, string Title, string? Skill, string? TemplateId, string CreatedBy, string CreatedByUserId, int SizeBytes, bool? SkillsOutdated, string? ShareToken, string? SharedAt, string CreatedAt, string UpdatedAt, string? CreatedByName, string? TemplateName);
    public record Draft(string? ReportId, string Title, string Summary, string Html, string? Skill, string? TemplateId);
    public record Stored(string ReportId, string Title, bool Created, int HtmlBytes, bool CurrentFormat, bool SkillsOutdated);

    static AppError Missing(string id) => new("NOT_FOUND", $"No report {id} in this project. Call list_reports to see what exists.");

    // The document is left out on purpose: it can be half a megabyte.
    IQueryable<Meta> Metas(string projectId) => db.Reports.Where(r => r.ProjectId == projectId).OrderByDescending(r => r.UpdatedAt).ThenByDescending(r => r.Id)
        .Select(r => new Meta(r.Id, r.ProjectId, r.Title, r.Summary, r.Skill, r.TemplateId, r.CreatedBy, r.CreatedByUserId, r.SizeBytes, r.SkillsOutdated, r.ShareToken, r.SharedAt, r.CreatedAt, r.UpdatedAt));

    public async Task<(List<Meta> Reports, int Total)> Page(string projectId, int limit, int offset) => (await Metas(projectId).Skip(offset).Take(limit).ToListAsync(), await db.Reports.CountAsync(r => r.ProjectId == projectId));
    public async Task<Meta> Find(string projectId, string id) => await db.Reports.Where(r => r.ProjectId == projectId && r.Id == id)
        .Select(r => new Meta(r.Id, r.ProjectId, r.Title, r.Summary, r.Skill, r.TemplateId, r.CreatedBy, r.CreatedByUserId, r.SizeBytes, r.SkillsOutdated, r.ShareToken, r.SharedAt, r.CreatedAt, r.UpdatedAt)).FirstOrDefaultAsync() ?? throw Missing(id);
    public Task<string?> Html(string projectId, string id) => db.Reports.Where(r => r.ProjectId == projectId && r.Id == id).Select(r => r.Html).FirstOrDefaultAsync();

    async Task<List<Item>> Named(string projectId, List<Meta> reports)
    {
        var users = reports.Select(r => r.CreatedByUserId).Distinct().ToArray();
        var names = await db.Users.Where(u => users.Contains(u.Id)).ToDictionaryAsync(u => u.Id, u => u.Name);
        var templates = await db.ReportTemplates.Where(t => t.ProjectId == projectId).ToDictionaryAsync(t => t.Id, t => t.Name);
        return reports.Select(r => new Item(r.Id, r.ProjectId, r.Title, r.Skill, r.TemplateId, r.CreatedBy, r.CreatedByUserId, r.SizeBytes, r.SkillsOutdated, r.ShareToken, r.SharedAt, r.CreatedAt, r.UpdatedAt,
            names.GetValueOrDefault(r.CreatedByUserId), r.TemplateId is null ? null : templates.GetValueOrDefault(r.TemplateId))).ToList();
    }

    [Rpc("reports/listReports")]
    public async Task<object> List(Ctx ctx, ListInput input) => new { reports = await Named(ctx.ProjectId, (await Page(ctx.ProjectId, input.Limit, input.Offset)).Reports) };

    [Rpc("reports/getReport")]
    public async Task<Item> Get(Ctx ctx, ReportInput input) => (await Named(ctx.ProjectId, [await Find(ctx.ProjectId, input.ReportId)]))[0];

    [Rpc("reports/shareReport")]
    public async Task<object> Share(Ctx ctx, ReportInput input)
    {
        await Find(ctx.ProjectId, input.ReportId);
        var (token, now) = (NewToken(), Clock.NowIso());
        // An existing link stays as it is, so sharing twice never breaks one already sent out.
        await db.Reports.Where(r => r.Id == input.ReportId && r.ProjectId == ctx.ProjectId && r.ShareToken == null).ExecuteUpdateAsync(s => s.SetProperty(r => r.ShareToken, token).SetProperty(r => r.SharedAt, now));
        var report = await Find(ctx.ProjectId, input.ReportId);
        return new { report.ShareToken, report.SharedAt };
    }

    [Rpc("reports/unshareReport")]
    public async Task<object> Unshare(Ctx ctx, ReportInput input)
    {
        if (await db.Reports.Where(r => r.Id == input.ReportId && r.ProjectId == ctx.ProjectId).ExecuteUpdateAsync(s => s.SetProperty(r => r.ShareToken, (string?)null).SetProperty(r => r.SharedAt, (string?)null)) == 0) throw Missing(input.ReportId);
        return new { shareToken = (string?)null, sharedAt = (string?)null };
    }

    [Rpc("reports/deleteReport")]
    public async Task<object> Delete(Ctx ctx, ReportInput input)
    {
        if (await db.Reports.Where(r => r.Id == input.ReportId && r.ProjectId == ctx.ProjectId).ExecuteDeleteAsync() == 0) throw Missing(input.ReportId);
        return new { input.ReportId };
    }

    public async Task<Stored> Save(Ctx ctx, Draft d, string author)
    {
        if (d.Title.Length > MaxTitle) throw AppError.Invalid($"Title is {d.Title.Length:N0} characters; the limit is {MaxTitle}. Shorten it and save again.");
        if (d.Summary.Length > MaxSummary) throw AppError.Invalid($"Summary is {d.Summary.Length:N0} characters; the limit is {MaxSummary:N0}. Shorten it and save again.");
        var size = Encoding.UTF8.GetByteCount(d.Html);
        if (size > MaxHtml) throw AppError.Invalid($"Report is {(size + 999) / 1000:N0} KB; the limit is {MaxHtml / 1000} KB. Inlined images are the usual cause. Remove them and save again.");
        var text = d.Html.Trim();
        if (!text.Contains("<html", StringComparison.OrdinalIgnoreCase) || !text.EndsWith("</html>", StringComparison.OrdinalIgnoreCase)) throw AppError.Invalid("The HTML has no closing </html>; the model stopped early. On Codex, escape backticks and ${.");
        if (Grids(d.Html)?.Html != d.Html) throw AppError.Invalid("Use valid JSON in rank grids. Replace each < in the serialized JSON with \\u003c before saving.");
        var existing = d.ReportId is null ? null : await db.Reports.FirstOrDefaultAsync(r => r.Id == d.ReportId && r.ProjectId == ctx.ProjectId) ?? throw new AppError("NOT_FOUND", $"No report {d.ReportId} in this project. Call list_reports, or omit reportId to create a new one.");
        if (await db.Reports.Where(r => r.ProjectId == ctx.ProjectId && r.Title == d.Title && r.Id != d.ReportId).Select(r => r.Id).FirstOrDefaultAsync() is { } clash) throw AppError.Invalid($"A report titled '{d.Title}' exists (id {clash}). Pass reportId to update it, or change the title.");
        if (existing is null && await db.Reports.CountAsync(r => r.ProjectId == ctx.ProjectId) >= MaxPerProject) throw AppError.Invalid($"This project has {MaxPerProject:N0} reports, the limit. Delete one from the Reports page.");
        var used = await db.Reports.Where(r => r.Project.OrganizationId == ctx.OrganizationId).SumAsync(r => (long)r.SizeBytes);
        if (used - (existing?.SizeBytes ?? 0) + size > MaxPerWorkspace) throw AppError.Invalid($"This organization is storing {used / 1_000_000:N0} MB of reports, the limit. Delete reports you no longer need from the Reports page.");
        if (d.TemplateId is not null && !await db.ReportTemplates.AnyAsync(t => t.Id == d.TemplateId && t.ProjectId == ctx.ProjectId)) throw new AppError("NOT_FOUND", $"No report template {d.TemplateId} in this project. Call list_report_templates to see what exists.");
        var current = Verdict().IsMatch(d.Html);
        var (now, outdated) = (Clock.NowIso(), !current && author != "ChatGPT");
        var report = existing ?? new Report { Id = Guid.NewGuid().ToString(), ProjectId = ctx.ProjectId, CreatedBy = author, CreatedByUserId = ctx.UserId, CreatedAt = now };
        (report.Title, report.Summary, report.Html, report.SizeBytes, report.SkillsOutdated, report.UpdatedAt) = (d.Title, d.Summary, d.Html, size, outdated, now);
        (report.Skill, report.TemplateId) = (d.Skill ?? report.Skill, d.TemplateId ?? report.TemplateId);
        if (existing is null) db.Add(report);
        await db.SaveChangesAsync();
        return new(report.Id, d.Title, existing is null, size, current, outdated);
    }

    [GeneratedRegex("""class\s*=\s*["'][^"']*\bverdict\b""", RegexOptions.IgnoreCase)]
    private static partial Regex Verdict();

    public static string NewToken() => Convert.ToBase64String(RandomNumberGenerator.GetBytes(24)).Replace('+', '-').Replace('/', '_');
    public static bool IsToken(string text) => text.Length == 32 && text.All(c => char.IsAsciiLetterOrDigit(c) || c is '-' or '_');

    [GeneratedRegex("""<!--.*?-->|<(/?)(figure|script|style)\b((?:"[^"]*"|'[^']*'|[^'">])*)>""", RegexOptions.IgnoreCase | RegexOptions.Singleline)]
    private static partial Regex Tag();
    [GeneratedRegex("""\bdata-widget\s*=\s*["']?rank-grid\b""", RegexOptions.IgnoreCase)]
    private static partial Regex GridMark();
    [GeneratedRegex("""\btype\s*=\s*["']?\s*application/json\b""", RegexOptions.IgnoreCase)]
    private static partial Regex JsonMark();

    /// <summary>The data blocks of the rank maps in a report, with every "&lt;" in them made harmless. Null when one is not valid JSON.</summary>
    public static (string Html, List<System.Text.Json.JsonElement> Blocks)? Grids(string html)
    {
        var (output, copied, depth, at) = (new StringBuilder(), 0, 0, 0);
        List<System.Text.Json.JsonElement> blocks = [];
        while (Tag().Match(html, at) is { Success: true } m)
        {
            at = m.Index + m.Length;
            if (!m.Groups[2].Success) continue;
            var (closing, name, attributes) = (m.Groups[1].Length > 0, m.Groups[2].Value.ToLowerInvariant(), m.Groups[3].Value);
            if (name == "figure") { if (closing) depth = Math.Max(0, depth - 1); else if (depth > 0 || GridMark().IsMatch(attributes)) depth++; continue; }
            if (closing) continue;
            // Nothing inside a script or style is a tag.
            var end = html.IndexOf($"</{name}", at, StringComparison.OrdinalIgnoreCase);
            var isGrid = name == "script" && depth > 0 && JsonMark().IsMatch(attributes);
            if (end < 0) { if (isGrid) return null; break; }
            if (isGrid)
            {
                var raw = html[at..end];
                try { using var json = System.Text.Json.JsonDocument.Parse(raw); blocks.Add(json.RootElement.Clone()); }
                catch (System.Text.Json.JsonException) { return null; }
                if (raw.Contains('<')) { output.Append(html, copied, at - copied).Append(raw.Replace("<", "\\u003c")); copied = end; }
            }
            at = end;
        }
        return (copied == 0 ? html : output.Append(html, copied, html.Length - copied).ToString(), blocks);
    }
}

public class ReportTemplates(SeoDb db)
{
    public const int Most = 10, MaxName = 80, MaxDescription = 200, MaxInstructions = 3000;
    public record SaveInput(string? TemplateId, [Required] string Name, [Required] string Description, [Required] string Instructions);
    public record TemplateInput([Required] string TemplateId);
    public record View(string Id, string ProjectId, string Name, string Description, string Instructions, string CreatedBy, string CreatedByUserId, string CreatedAt, string UpdatedAt);
    public record Listed(List<View> Templates, int Remaining);

    static AppError Missing(string id) => new("NOT_FOUND", $"No report template {id} in this project. Call list_report_templates to see what exists.");

    [Rpc("reportTemplates/listReportTemplates")]
    public async Task<Listed> List(Ctx ctx)
    {
        var found = await db.ReportTemplates.Where(t => t.ProjectId == ctx.ProjectId).OrderBy(t => t.Name).ThenBy(t => t.Id)
            .Select(t => new View(t.Id, t.ProjectId, t.Name, t.Description, t.Instructions, t.CreatedBy, t.CreatedByUserId, t.CreatedAt, t.UpdatedAt)).ToListAsync();
        return new(found, Math.Max(0, Most - found.Count));
    }

    public async Task<View> Find(Ctx ctx, string id) => (await List(ctx)).Templates.FirstOrDefault(t => t.Id == id) ?? throw Missing(id);

    [Rpc("reportTemplates/saveReportTemplate")]
    public async Task<object> SaveFromApp(Ctx ctx, SaveInput input)
    {
        try { var (id, _, created) = await Save(ctx, input, "SEO app"); return new { ok = true, templateId = id, created }; }
        catch (AppError e) when (e.Code == "VALIDATION_ERROR") { return new { ok = false, message = e.Message }; }
    }

    public async Task<(string Id, string Name, bool Created)> Save(Ctx ctx, SaveInput input, string author)
    {
        var (name, description, instructions) = (input.Name.Trim(), input.Description.Trim(), input.Instructions.Trim());
        if (name == "") throw AppError.Invalid("Give the template a name.");
        if (name.Length > MaxName) throw AppError.Invalid($"Name is {name.Length:N0} characters; the limit is {MaxName}. Shorten it and save again.");
        if (description == "") throw AppError.Invalid("Add a one-line description saying when to use this template. It is what an agent reads to decide.");
        if (description.Length > MaxDescription) throw AppError.Invalid($"Description is {description.Length:N0} characters; the limit is {MaxDescription}. It is one line saying when to use the template — move the detail into the instructions.");
        if (instructions == "") throw AppError.Invalid("Add instructions: the audience, the sections in order, the tone, and the sign-off.");
        if (instructions.Length > MaxInstructions) throw AppError.Invalid($"Instructions are {instructions.Length:N0} characters; the limit is {MaxInstructions:N0}. A template is a brief, not the report — say the audience, the sections in order, the tone and the sign-off, and cut the rest.");
        var all = await db.ReportTemplates.Where(t => t.ProjectId == ctx.ProjectId).ToListAsync();
        var existing = input.TemplateId is null ? null : all.Find(t => t.Id == input.TemplateId) ?? throw new AppError("NOT_FOUND", $"No report template {input.TemplateId} in this project. Call list_report_templates, or omit templateId to create a new one.");
        if (all.Find(t => t != existing && t.Name.Equals(name, StringComparison.OrdinalIgnoreCase)) is { } clash) throw AppError.Invalid($"A template named \"{clash.Name}\" exists in this project (id {clash.Id}). Pass its templateId to update it, or choose another name.");
        if (existing is null && all.Count >= Most) throw AppError.Invalid($"This project has {Most} report templates, the limit. Delete one from the Templates page.");
        var now = Clock.NowIso();
        var template = existing ?? new ReportTemplate { Id = Guid.NewGuid().ToString(), ProjectId = ctx.ProjectId, CreatedBy = author, CreatedByUserId = ctx.UserId, CreatedAt = now };
        (template.Name, template.Description, template.Instructions, template.UpdatedAt) = (name, description, instructions, now);
        if (existing is null) db.Add(template);
        await db.SaveChangesAsync();
        return (template.Id, name, existing is null);
    }

    [Rpc("reportTemplates/deleteReportTemplate")]
    public async Task<object> Delete(Ctx ctx, TemplateInput input)
    {
        if (await db.ReportTemplates.Where(t => t.Id == input.TemplateId && t.ProjectId == ctx.ProjectId).ExecuteDeleteAsync() == 0) throw Missing(input.TemplateId);
        return new { input.TemplateId };
    }
}
