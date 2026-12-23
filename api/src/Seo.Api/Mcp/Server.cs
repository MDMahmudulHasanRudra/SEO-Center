using System.Text.Json;
using System.Text.Json.Nodes;
using System.Text.RegularExpressions;
using Microsoft.EntityFrameworkCore;
using ModelContextProtocol;
using ModelContextProtocol.AspNetCore;
using ModelContextProtocol.Protocol;
using Seo.Api.Core;
using Seo.Api.Data;
using Seo.Api.Features;

namespace Seo.Api.Mcp;

/// <summary>The /mcp address: lets Claude, ChatGPT and other clients use every tool.</summary>
public static partial class McpServer
{
    public const string WidgetUri = "ui://seo/research-v1.html";
    const string Instructions = "SEO research tools for the user's own websites. Tools that fetch fresh data use credits; one credit is $0.001 of data-provider cost. Go ahead with normal focused research, but ask the user before a planned batch of more than 2,000 credits. Most tools need a projectId from list_projects.";
    const string WidgetHtmlType = "text/html;profile=mcp-app";

    [GeneratedRegex(@"[^A-Za-z0-9._+\- ]")] private static partial Regex Odd();
    static string Clean(string? text) { var t = Regex.Replace(Odd().Replace(text ?? "", ""), @"\s+", " ").Trim(); return t.Length > 60 ? t[..60].Trim() : t; }

    /// <summary>The name a saved report shows as its author.</summary>
    public static string ClientLabel(string agent, string? title) =>
        agent.StartsWith("claude-code/", StringComparison.OrdinalIgnoreCase) ? "Claude Code" : agent.StartsWith("codex-mcp-client/", StringComparison.OrdinalIgnoreCase) ? "Codex"
        : Clean(title) is { Length: > 0 } t ? t : Clean(agent.Split(' ', '/')[0]) is { Length: > 0 } product ? product : "API key";

    static bool ShowsWidgets(JsonObject? meta) => (meta?["io.modelcontextprotocol/clientCapabilities"]?["extensions"]?["io.modelcontextprotocol/ui"]?["mimeTypes"] as JsonArray)?.Any(m => (string?)m == WidgetHtmlType) == true;
    static bool IsWidgetTool(string name) => name.StartsWith("show_");

    public static void AddSeoMcp(this IServiceCollection services)
    {
        services.AddTools();
        services.AddScoped<OAuth>();
        services.AddHttpContextAccessor();
        services.AddMcpServer(o => { o.ServerInfo = new() { Name = "seo", Title = "SEO Center", Version = "1.0.0" }; o.ServerInstructions = Instructions; })
            .WithHttpTransport(o => o.SessionMode = HttpServerSessionMode.Stateless)
            .WithListToolsHandler((request, _) => { var widgets = ShowsWidgets(request.Params?.Meta); return ValueTask.FromResult(new ListToolsResult { Tools = [.. ToolHost.Tools.Where(t => widgets || !IsWidgetTool(t.Tool.Name)).Select(t => t.Tool)] }); })
            .WithCallToolHandler(async (request, stop) =>
            {
                var http = request.Services!.GetRequiredService<IHttpContextAccessor>().HttpContext!;
                var widgets = ShowsWidgets(request.Params?.Meta);
                if (ToolHost.Find(request.Params!.Name) is not { } tool || IsWidgetTool(tool.Tool.Name) && !widgets) throw new McpProtocolException($"Unknown tool: {request.Params.Name}", McpErrorCode.InvalidParams);
                var caller = (OAuth.Caller)http.Items["mcp"]!;
                var args = new JsonObject((request.Params.Arguments ?? new Dictionary<string, JsonElement>()).Select(a => KeyValuePair.Create(a.Key, a.Value.ValueKind == JsonValueKind.Null ? null : JsonNode.Parse(a.Value.GetRawText()))));
                var asked = args.DeepClone().AsObject();
                var label = ClientLabel(http.Request.Headers.UserAgent.ToString(), (string?)request.Params.Meta?["io.modelcontextprotocol/clientInfo"]?["title"]);
                var done = await ToolHost.Run(tool, args, caller.Ctx, http.RequestServices, ReportPages.PublicUrl(http.RequestServices.GetRequiredService<IConfiguration>(), http.Request), label, stop);
                await Seen(http.RequestServices.GetRequiredService<SeoDb>(), caller);
                if (widgets && !done.Failed && tool.Tool.Name is "get_serp_results" or "get_search_console_performance" && done.Data is not null)
                    done = await http.RequestServices.GetRequiredService<Widgets>().Keep(caller.Ctx, tool.Tool.Name, asked, done);
                var result = new CallToolResult { Content = [new TextContentBlock { Text = done.Text }], IsError = done.Failed, Meta = done.Meta };
                if (done.Data is not null) result.StructuredContent = JsonSerializer.SerializeToElement(done.Data);
                if (done.Image is not null) result.Content.Add(ImageContentBlock.FromBytes(done.Image, done.ImageType!));
                return result;
            })
            .WithListResourcesHandler((request, _) => ValueTask.FromResult(new ListResourcesResult { Resources = ShowsWidgets(request.Params?.Meta) ? [new() { Uri = WidgetUri, Name = "research", Title = "Research results", MimeType = WidgetHtmlType }] : [] }))
            .WithReadResourceHandler((request, _) => request.Params?.Uri != WidgetUri ? throw new McpProtocolException("Unknown resource", McpErrorCode.InvalidParams) : ValueTask.FromResult(new ReadResourceResult
            {
                Contents = [new TextResourceContents
                {
                    Uri = WidgetUri, MimeType = WidgetHtmlType, Text = Widgets.Page.Value,
                    Meta = new() { ["ui"] = new JsonObject { ["prefersBorder"] = true, ["csp"] = new JsonObject { ["connectDomains"] = new JsonArray(), ["resourceDomains"] = new JsonArray() } }, ["openai/widgetDescription"] = "Shows search results or Search Console performance as a table the user can explore." },
                }],
            }));
    }

    static Task Seen(SeoDb db, OAuth.Caller caller)
    {
        var now = Clock.NowIso();
        return db.Database.ExecuteSqlAsync($"insert into organization_activation_state (organization_id, first_mcp_authorized_at, first_mcp_tool_call_at, updated_at) values ({caller.Ctx.OrganizationId}, {now}, {now}, {now}) on conflict (organization_id) do update set first_mcp_authorized_at = coalesce(organization_activation_state.first_mcp_authorized_at, excluded.first_mcp_authorized_at), first_mcp_tool_call_at = excluded.first_mcp_tool_call_at where organization_activation_state.first_mcp_tool_call_at is null");
    }

    public static void UseSeoMcp(this WebApplication app)
    {
        app.UseWhen(http => http.Request.Path == "/mcp", branch => branch.Use(async (http, next) =>
        {
            var (request, headers) = (http.Request, http.Response.Headers);
            var url = ReportPages.PublicUrl(app.Configuration, request);
            headers.AccessControlAllowOrigin = "*";
            headers.AccessControlAllowMethods = "GET, POST, DELETE, OPTIONS";
            headers.AccessControlAllowHeaders = "Content-Type, Accept, Authorization, x-api-key, mcp-session-id, MCP-Protocol-Version, Mcp-Method, Mcp-Name";
            headers.AccessControlExposeHeaders = "mcp-session-id, WWW-Authenticate";
            if (request.Method == "OPTIONS") { http.Response.StatusCode = 204; return; }
            async Task Refuse(int status, string error, string text) { http.Response.StatusCode = status; await http.Response.WriteAsJsonAsync(new { error, error_description = text }); }
            if (request.Headers.Origin.ToString() is { Length: > 0 } origin && origin != url && !(Uri.TryCreate(origin, UriKind.Absolute, out var from) && from.IsLoopback)) { await Refuse(403, "invalid_origin", "This origin can't call the server."); return; }
            try { http.Items["mcp"] = await http.RequestServices.GetRequiredService<OAuth>().Authenticate(request); }
            catch (OAuth.Refused e)
            {
                if (e.Status == 401 && e.Error != "invalid_api_key") headers.WWWAuthenticate = $"Bearer resource_metadata=\"{url}/.well-known/oauth-protected-resource/mcp\", error=\"invalid_token\"";
                await Refuse(e.Status, e.Error, e.Message);
                return;
            }
            // Every request stands alone, so there is no stream to open.
            if (request.Method != "POST") { headers.Allow = "POST"; await Refuse(405, "method_not_allowed", "Use POST."); return; }
            await next(http);
        }));
        OAuth.Map(app);
        app.MapMcp("/mcp");
    }
}

/// <summary>Keeps a result for an hour so the client can show it to the person as a table.</summary>
public class Widgets(Cache cache)
{
    public static readonly Lazy<string> Page = new(() => File.ReadAllText(Path.Combine(AppContext.BaseDirectory, "Assets", "widget.html")));
    static string Key(Ctx ctx, string projectId, string id) => Cache.Key("mcp-widget", new { ctx.OrganizationId, ctx.UserId, projectId, id });

    public async Task<Outcome> Keep(Ctx ctx, string tool, JsonObject args, Outcome done)
    {
        var id = Guid.NewGuid().ToString();
        await cache.Set(Key(ctx, (string)args["projectId"]!, id), new JsonObject { ["context"] = new JsonObject { ["tool"] = tool, ["arguments"] = args }, ["data"] = done.Data!.DeepClone(), ["text"] = done.Text }, TimeSpan.FromHours(1));
        done.Data["resultId"] = id;
        return done with { Text = $"{done.Text}\nresultId: {id} (pass it to {(tool == "get_serp_results" ? "show_serp_results" : "show_search_console_performance")} to show this to the user)" };
    }

    [Tool("show_serp_results", "show_search_console_performance")]
    public async Task<Answer> Show(Call call)
    {
        var id = call.Need("resultId");
        var kept = await cache.Get<JsonObject>(Key(call.Ctx, call.ProjectId, id)) ?? throw new AppError("NOT_FOUND", "This result is no longer available. Run the research again and use the new resultId.");
        if ((string?)kept["context"]?["tool"] != (call.Tool == "show_serp_results" ? "get_serp_results" : "get_search_console_performance")) throw AppError.Invalid("This resultId came from a different tool.");
        return new(new { displayed = true, resultId = id }, Say: "Shown to the user.", Meta: new() { ["openSeoWidget"] = kept });
    }
}
