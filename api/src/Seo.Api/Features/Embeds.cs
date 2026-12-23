using System.Security.Cryptography;
using System.Text.Json;
using Microsoft.EntityFrameworkCore;
using Seo.Api.Auth;
using Seo.Api.Core;
using Seo.Api.Data;

namespace Seo.Api.Features;

/// <summary>A read-only page for one project that can be put in another site's frame. Whoever has the link sees it, until it is turned off.</summary>
public class Embeds(SeoDb db, IServiceProvider services, ILogger<Embeds> log)
{
    public record SetInput(bool Enabled);
    const string Prefix = "v2.";
    public static readonly string[] Widgets = ["rankings", "search-console", "saved-keywords", "prompt-tracking"];
    static string[] Allowed(string token) => token.StartsWith(Prefix) ? Widgets : ["rankings", "search-console"];

    async Task<object> Link(string projectId) => new { token = await db.ProjectEmbeds.Where(e => e.ProjectId == projectId).Select(e => e.Token).FirstOrDefaultAsync() };

    [Rpc("embeds/getEmbedLink")]
    public Task<object> Get(Ctx ctx) { ctx.Require(Permissions.ManageIntegrations); return Link(ctx.ProjectId); }

    [Rpc("embeds/setEmbedLink")]
    public async Task<object> Set(Ctx ctx, SetInput input)
    {
        ctx.Require(Permissions.ManageIntegrations);
        if (input.Enabled) await db.Database.ExecuteSqlAsync($"insert into project_embeds (project_id, token, created_by_user_id, created_at) values ({ctx.ProjectId}, {Prefix + Reports.NewToken()}, {ctx.UserId}, {Clock.NowIso()}) on conflict do nothing");
        else await db.ProjectEmbeds.Where(e => e.ProjectId == ctx.ProjectId).ExecuteDeleteAsync();
        return await Link(ctx.ProjectId);
    }

    /// <summary>The project behind a link, seen as the person who made it. The link dies when they lose the right to make one.</summary>
    async Task<Ctx?> Open(string token)
    {
        if (!Reports.IsToken(token.StartsWith(Prefix) ? token[Prefix.Length..] : token)) return null;
        var link = await db.ProjectEmbeds.AsNoTracking().Include(e => e.Project).FirstOrDefaultAsync(e => e.Token == token && e.Project.ArchivedAt == null);
        if (link is null) return null;
        var role = await db.Members.Where(m => m.UserId == link.CreatedByUserId && m.OrganizationId == link.Project.OrganizationId).Select(m => m.Role).FirstOrDefaultAsync();
        return role is not null && Permissions.Can(role, Permissions.ManageIntegrations) ? new Ctx(link.CreatedByUserId, "", link.Project.OrganizationId, role, link.Project) : null;
    }

    static IResult Dead(HttpContext http)
    {
        http.Response.Headers.ContentSecurityPolicy = "default-src 'none'; frame-ancestors *";
        return Results.Text("This embed link isn't active.", "text/plain; charset=utf-8", statusCode: 404);
    }

    async Task<IResult> Page(HttpContext http, string token, string? widget)
    {
        if (await Open(token) is not { } ctx) return Dead(http);
        var allowed = Allowed(token);
        if (widget is not null && !allowed.Contains(widget)) return Dead(http);
        var file = Path.Combine(AppContext.BaseDirectory, "Assets", "widget.html");
        var nonce = Convert.ToHexStringLower(RandomNumberGenerator.GetBytes(16));
        var page = JsonSerializer.Serialize(new { token, widgets = widget is null ? allowed : [widget], domain = ctx.Project.Domain });
        http.Response.Headers.ContentSecurityPolicy = $"default-src 'none'; script-src 'nonce-{nonce}'; style-src 'unsafe-inline'; img-src 'self' data:; font-src 'self' data:; connect-src 'self'; base-uri 'none'; form-action 'none'; object-src 'none'; frame-ancestors *";
        return Results.Text((await File.ReadAllTextAsync(file)).Replace("<script>", $"<script nonce=\"{nonce}\">").Replace("<div id=\"root\"></div>", $"<script type=\"application/json\" id=\"openseo-embed\">{page}</script><div id=\"root\"></div>"), "text/html; charset=utf-8");
    }

    record Call(string? Query, JsonElement Input);

    // Each read is one of the app's own functions; nothing else can be reached through a link.
    static readonly Dictionary<string, (string Widget, string Function)> Reads = new()
    {
        ["trackers"] = ("rankings", "rank-tracking/getRankTrackingConfigs"), ["positions"] = ("rankings", "rank-tracking/getLatestRankResults"), ["distribution"] = ("rankings", "rank-tracking/getRankConfigTrend"),
        ["performance"] = ("search-console", "searchPerformance/getSearchPerformanceReport"), ["breakdown"] = ("search-console", "searchPerformance/getSearchPerformanceTable"),
        ["keywords"] = ("saved-keywords", "keywords/getSavedKeywords"), ["prompts"] = ("prompt-tracking", ""), ["visibility"] = ("prompt-tracking", "ai-visibility/getAiVisibilityTrend"),
    };

    async Task<IResult> Read(HttpContext http, string token)
    {
        if (await Open(token) is not { } ctx) return Dead(http);
        IResult Answer(object? body, int status = 200) => Results.Text(Json.Write(body), "application/json", statusCode: status);
        Call? call;
        try { call = await http.Request.ReadFromJsonAsync<Call>(Json.Options); }
        catch (Exception e) when (e is JsonException or InvalidOperationException) { call = null; }
        if (call?.Query is null || call.Input.ValueKind != JsonValueKind.Object || !Reads.TryGetValue(call.Query, out var read)) return Answer(new { error = "Invalid report request." }, 400);
        if (!Allowed(token).Contains(read.Widget)) return Dead(http);
        Providers.CostScope.Current = ctx;
        try
        {
            if (call.Query == "prompts") return Answer(await Prompts(ctx));
            var result = await RpcHost.Invoke(RpcHost.Entries[read.Function], services, ctx, call.Input, http, http.RequestAborted);
            // Only what the page draws: no internal notes such as why a check was skipped.
            if (result is List<RankTracking.ConfigView> trackers) return Answer(trackers.Select(t => new { t.Id, t.Domain, t.Devices, t.LocationCode, t.LocationName, t.LanguageCode, t.ScheduleInterval, t.SerpDepth, t.NextCheckAt, scheduledCheckQueued = false }));
            return Answer(result is RankTracking.Results ranks ? ranks.Rows : result);
        }
        catch (AppError e) when (e.Code == "NOT_FOUND") { return Dead(http); }
        catch (AppError e) when (e.Code == "VALIDATION_ERROR") { return Answer(new { error = "Invalid report filters." }, 400); }
        catch (Exception e) when (e is not OperationCanceledException) { log.LogWarning(e, "Embed read {Query} failed", call.Query); return Answer(new { error = "Couldn't load this report. Try again." }, 502); }
    }

    async Task<object> Prompts(Ctx ctx)
    {
        var state = await services.GetRequiredService<AiVisibility>().Get(ctx);
        var latest = await db.AiRuns.AsNoTracking().Where(r => r.ProjectId == ctx.ProjectId).OrderByDescending(r => r.CreatedAt).FirstOrDefaultAsync();
        var rows = latest is null ? [] : (await services.GetRequiredService<AiVisibilityResults>().Page(ctx, new(RunId: latest.Id, Branded: "all"))).Rows;
        var prompts = state.Prompts.Where(p => !p.Archived).ToArray();
        var ids = prompts.Select(p => p.Id).ToHashSet();
        var brands = AiVisibilityResults.Summarize(rows.Where(r => !r.Branded && state.Engines.Contains(r.Engine))).OrderByDescending(b => b.Mentions).ThenByDescending(b => b.Own).ToList();
        var (own, total) = (brands.FindIndex(b => b.Own), brands.Sum(b => b.Mentions));
        var brand = state.Brands.FirstOrDefault(b => b.Own);
        return new
        {
            share = own < 0 || total == 0 ? null : new { share = (int)Math.Round(100.0 * brands[own].Mentions / total, MidpointRounding.AwayFromZero), rank = own + 1, brands = brands.Count },
            brand = brand is null ? null : AiVisibility.Label(brand.Name, brand.Domain, true), state.Topics, state.Engines, prompts, lastRun = latest?.CreatedAt, collecting = latest?.Status is "running" or "queued",
            rows = rows.Where(r => ids.Contains(r.PromptId)).Select(r => r with { Error = null }),
        };
    }

    public static void Map(WebApplication app)
    {
        var pages = app.MapGroup("/e/{token}").RequireRateLimiting("embeds").AddEndpointFilter(async (context, next) =>
        {
            context.HttpContext.Response.Headers.CacheControl = "private, no-store";
            context.HttpContext.Response.Headers["X-Robots-Tag"] = "noindex, nofollow";
            return await next(context);
        });
        pages.MapGet("", (string token, HttpContext http, Embeds embeds) => embeds.Page(http, token, null));
        pages.MapPost("/data", (string token, HttpContext http, Embeds embeds) => embeds.Read(http, token));
        pages.MapGet("/{widget}", (string token, string widget, HttpContext http, Embeds embeds) => embeds.Page(http, token, widget));
    }
}
