using System.Text.Json.Nodes;
using Microsoft.EntityFrameworkCore;
using Seo.Api.Auth;
using Seo.Api.Core;
using Seo.Api.Data;
using Seo.Api.Features;

namespace Seo.Api.Mcp;

public class ProjectTools(SeoDb db, Projects projects, ProjectContext context, ProjectWebsite website, Reports reports, GoogleConnections google, Analytics analytics, Settings settings)
{
    static readonly string ReportFormat = File.ReadAllText(Path.Combine(AppContext.BaseDirectory, "Resources", "report-format.md"));

    [Tool("whoami")]
    public object WhoAmI(Call call) => new { call.Ctx.UserEmail, call.Ctx.OrganizationId, call.Ctx.Role, scopes = new[] { "mcp" }, mode = "self-hosted", creditsRemaining = (int?)null };

    [Tool("list_projects")]
    public async Task<object> List(Call call)
    {
        var all = await projects.List(call.Ctx);
        var wanted = call.Text("domain") is { Length: > 0 } text ? Targets.Domain(text) : null;
        var found = wanted is null ? all : all.Where(p => p.Domain is { Length: > 0 } d && (Targets.WithoutWww(d) == Targets.WithoutWww(wanted))).ToList();
        return new Answer(new { projects = found }, Say: found.Count > 0 ? null : wanted is null ? "No projects yet. Create one with create_project." : $"No project tracks {wanted}. Call list_projects without a domain to see them all, or create_project to add it.");
    }

    [Tool("create_project")]
    public async Task<object> Create(Call call)
    {
        call.Ctx.Require(Permissions.CreateProject);
        var input = new Projects.SaveInput(call.Need("name"), null, null, call.Text("domain"), call.Int("locationCode"), call.Text("languageCode"));
        Guard.Validate(input);
        var made = await projects.Create(call.Ctx, input);
        return new { project = made, url = $"{call.BaseUrl}/p/{made.Id}" };
    }

    [Tool("archive_project")]
    public async Task<object> Archive(Call call) { await projects.Archive(call.Ctx); return new { call.ProjectId, archived = true }; }

    [Tool("research_project_website")]
    public async Task<object> Research(Call call) => new Answer(await website.Research(call.Ctx, call.Need("website")), "/settings");

    [Tool("save_project_website_setup")]
    public async Task<object> SaveSetup(Call call)
    {
        var saved = await website.Save(call.Ctx, call.Checked<ProjectWebsite.SaveInput>(), "mcp");
        return new Answer(new { project = ProjectWebsite.ProjectShape(saved.Project), saved.SeededTracking, saved.KeywordsIgnored }, "/settings");
    }

    [Tool("get_project_context")]
    public async Task<object> Context(Call call)
    {
        var view = await context.Read(call.ProjectId);
        var (recent, total) = await reports.Page(call.ProjectId, 5, 0);
        var data = System.Text.Json.JsonSerializer.SerializeToNode(view, Json.Options)!.AsObject();
        data["project"] = System.Text.Json.JsonSerializer.SerializeToNode(new { call.Ctx.Project.Id, call.Ctx.Project.Name, call.Ctx.Project.Domain, call.Ctx.Project.LocationCode, call.Ctx.Project.LanguageCode }, Json.Options);
        data["connections"] = System.Text.Json.JsonSerializer.SerializeToNode(new { searchConsole = await db.GscConnections.AnyAsync(c => c.ProjectId == call.ProjectId), googleAnalytics = await db.Ga4Connections.AnyAsync(c => c.ProjectId == call.ProjectId), analytics = (await analytics.Connected(call.ProjectId)).Select(s => s.Tool.Provider) }, Json.Options);
        data["reports"] = System.Text.Json.JsonSerializer.SerializeToNode(new { totalCount = total, recent = recent.Select(r => new { r.Id, r.Title, r.Skill, r.UpdatedAt }) }, Json.Options);
        data["reportFormat"] = "When you start writing a report, call get_report_format and build the page from its answer: it replaces the format, starter template and CSS in older skill files.";
        return new Answer(data, "/context");
    }

    [Tool("update_project_context")]
    public async Task<object> UpdateContext(Call call)
    {
        var changes = call.Checked<ProjectContext.UpdateInput>().Updates;
        return new Answer(await context.Apply(call.ProjectId, changes, "mcp"), "/context", $"Saved {changes.Length} change{(changes.Length == 1 ? "" : "s")}.");
    }

    [Tool("get_report_format")]
    public object Format(Call call) => new Answer(new { format = ReportFormat }, Whole: true);

    // ---- Google accounts

    async Task<(JsonObject Data, bool Any)> Accounts(Task<object> read)
    {
        var data = System.Text.Json.JsonSerializer.SerializeToNode(await read, Json.Options)!.AsObject();
        return (data, (data["accounts"] as JsonArray)?.Count > 0);
    }

    [Tool("list_search_console_sites")]
    public Task<object> Sites(Call call) => Listed(call, google.Sites(call.Ctx), "Search Console");
    [Tool("list_google_analytics_properties")]
    public Task<object> Properties(Call call) => Listed(call, google.Properties(call.Ctx), "Google Analytics");
    async Task<object> Listed(Call call, Task<object> read, string product)
    {
        var (data, any) = await Accounts(read);
        var url = call.Page("/settings/integrations");
        data["ok"] = true;
        data["connectUrl"] = url;
        return new Answer(data, "/settings/integrations", any ? null : $"No Google account with {product} access is connected for this user. Connect one here: {url}");
    }

    [Tool("set_search_console_site")]
    public async Task<object> SetSite(Call call)
    {
        var (site, account) = (call.Need("siteUrl"), call.Need("gscAccountId"));
        await google.SetSite(call.Ctx, new(account, site));
        return new Answer(new { ok = true, call.ProjectId, siteUrl = site, gscAccountId = account }, "/search-performance");
    }

    [Tool("set_google_analytics_property")]
    public async Task<object> SetProperty(Call call)
    {
        var input = new GoogleConnections.PropertyInput(call.Need("ga4AccountId"), call.Need("propertyId"));
        Guard.Validate(input);
        await google.SetProperty(call.Ctx, input);
        return new Answer(new { ok = true, call.ProjectId, input.PropertyId, ga4AccountId = input.AccountId }, "/settings/integrations");
    }

    public Task<string> Unit(Call call) => settings.GetUnit(call.Ctx);
}

public class ReportTools(Reports reports, ReportTemplates templates)
{
    static string Short(string text, int max = 200) { var one = string.Join(' ', text.Split((char[]?)null, StringSplitOptions.RemoveEmptyEntries)); return one.Length > max ? one[..(max - 1)] + "…" : one; }
    static string? ShareUrl(Call call, string? token) => token is null ? null : $"{call.BaseUrl}/s/{token}";

    [Tool("save_report")]
    public async Task<object> Save(Call call)
    {
        var saved = await reports.Save(call.Ctx, new(call.Text("reportId"), call.Need("title").Trim(), call.Need("summary").Trim(), call.Need("html"), call.Text("skill"), call.Text("templateId")), call.Client == "openai-mcp" ? "ChatGPT" : call.Client);
        var path = $"/reports/{saved.ReportId}";
        return new Answer(new { notice = saved.SkillsOutdated ? "This report used an older format. Next time, call get_report_format first and build the page from its answer." : null, saved.ReportId, saved.Title, saved.Created, saved.HtmlBytes, url = call.Page(path) }, path, $"{(saved.Created ? "Saved" : "Updated")} the report \"{saved.Title}\". Give the user this link: {call.Page(path)}");
    }

    [Tool("list_reports")]
    public async Task<object> List(Call call)
    {
        var (limit, offset) = (call.Int("limit") ?? 20, call.Int("offset") ?? 0);
        var (rows, total) = await reports.Page(call.ProjectId, limit, offset);
        return new Answer(new
        {
            reports = rows.Select(r => new { r.Id, r.Title, summary = Short(r.Summary), r.Skill, r.TemplateId, r.CreatedBy, r.CreatedAt, r.UpdatedAt, htmlBytes = r.SizeBytes, url = call.Page($"/reports/{r.Id}"), shareUrl = ShareUrl(call, r.ShareToken) }),
            totalCount = total, offset, limit, nextOffset = offset + rows.Count < total ? offset + rows.Count : (int?)null,
        }, "/reports", total == 0 ? "This project has no saved reports yet." : null);
    }

    [Tool("get_report")]
    public async Task<object> Get(Call call)
    {
        var r = await reports.Find(call.ProjectId, call.Need("reportId"));
        var html = call.Flag("includeHtml") == true ? await reports.Html(call.ProjectId, r.Id) : null;
        return new Answer(new { report = new { r.Id, r.Title, r.Summary, r.Skill, r.TemplateId, r.CreatedBy, r.CreatedAt, r.UpdatedAt, htmlBytes = r.SizeBytes, url = call.Page($"/reports/{r.Id}"), shareUrl = ShareUrl(call, r.ShareToken), html } }, $"/reports/{r.Id}", Whole: true);
    }

    [Tool("set_report_sharing")]
    public async Task<object> Share(Call call)
    {
        var input = new Reports.ReportInput(call.Need("reportId"));
        if (call.Flag("public") == true) await reports.Share(call.Ctx, input); else await reports.Unshare(call.Ctx, input);
        var (r, path) = (await reports.Find(call.ProjectId, input.ReportId), $"/reports/{input.ReportId}");
        var share = ShareUrl(call, r.ShareToken);
        return new Answer(new { reportId = r.Id, @public = share is not null, url = call.Page(path), shareUrl = share }, path, share is null ? "Public sharing is off. The report is private." : $"Anyone with this link can read the latest saved report without an account: {share}");
    }

    [Tool("delete_report")]
    public async Task<object> Delete(Call call) { var id = call.Need("reportId"); await reports.Delete(call.Ctx, new(id)); return new Answer(new { reportId = id, deleted = true }, "/reports"); }

    [Tool("list_report_templates")]
    public async Task<object> Templates(Call call)
    {
        var (list, left) = await templates.List(call.Ctx);
        return new Answer(new { templates = list.Select(t => new { t.Id, t.Name, t.Description, t.Instructions, t.UpdatedAt }), remaining = left }, "/reports", list.Count == 0 ? "This project has no report templates. Reports use the running skill's own format." : null);
    }

    [Tool("save_report_template")]
    public async Task<object> SaveTemplate(Call call)
    {
        var (id, name, created) = await templates.Save(call.Ctx, call.Checked<ReportTemplates.SaveInput>(), call.Client);
        return new Answer(new { templateId = id, name, created, url = call.Page("/reports") }, "/reports", $"{(created ? "Saved" : "Updated")} the template. Pass templateId \"{id}\" to save_report when you write a report from it.");
    }

    [Tool("delete_report_template")]
    public async Task<object> DeleteTemplate(Call call) { var id = call.Need("templateId"); await templates.Delete(call.Ctx, new(id)); return new Answer(new { templateId = id, deleted = true }, "/reports", "Existing reports are kept."); }
}
