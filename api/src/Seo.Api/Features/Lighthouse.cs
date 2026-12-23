using System.ComponentModel.DataAnnotations;
using Microsoft.EntityFrameworkCore;
using Seo.Api.Core;
using Seo.Api.Data;
using Seo.Api.Providers;

namespace Seo.Api.Features;

/// <summary>The full speed report behind one row of an audit.</summary>
public class Lighthouse(SeoDb db, FileStore files)
{
    public record ReportInput([Required] string ResultId);
    public record ExportInput([Required] string ResultId, [AllowedValues("full", "issues", "category")] string Mode, [AllowedValues(null, "performance", "accessibility", "best-practices", "seo")] string? Category);

    async Task<(string Id, string Strategy, string CreatedAt, JsonReport Report)> Load(Ctx ctx, string id)
    {
        var row = await db.AuditLighthouseResults.AsNoTracking().Where(r => r.Id == id && r.Audit.ProjectId == ctx.ProjectId).Select(r => new { r.Id, r.Strategy, r.Audit.StartedAt, r.R2Key }).FirstOrDefaultAsync();
        var file = row?.R2Key is null ? null : await files.Get(row.R2Key);
        return file is null ? throw AppError.NotFound() : (row!.Id, row.Strategy, row.StartedAt, Json.Read<JsonReport>(System.Text.Encoding.UTF8.GetString(file.Content))!);
    }

    [Rpc("lighthouse/getAuditLighthouseIssues")]
    public async Task<object> Get(Ctx ctx, ReportInput input)
    {
        var (id, strategy, createdAt, report) = await Load(ctx, input.ResultId);
        return new { id, finalUrl = report.Metadata.FinalUrl, strategy, createdAt, report.HasIssueDetails, report.Scores, report.Metrics, issues = report.Sorted() };
    }

    [Rpc("lighthouse/exportAuditLighthouseIssues")]
    public async Task<object> Export(Ctx ctx, ExportInput input)
    {
        if (input.Mode == "category" && input.Category is null) throw AppError.Invalid("Choose a category.");
        var (id, strategy, createdAt, report) = await Load(ctx, input.ResultId);
        var category = input.Mode == "category" ? input.Category : null;
        var suffix = input.Mode switch { "full" => "-payload", "issues" => "-issues", _ => $"-{category}-issues" };
        object content = input.Mode == "full" ? report : new { resultId = id, finalUrl = report.Metadata.FinalUrl, strategy, createdAt, category, issues = report.Sorted(category) };
        return new { filename = $"lighthouse-{strategy}-{createdAt.Replace(':', '-').Replace('.', '-')}{suffix}.json", content = System.Text.Json.JsonSerializer.Serialize(content, new System.Text.Json.JsonSerializerOptions(Json.Options) { WriteIndented = true }) };
    }
}
