using System.Reflection;
using System.Runtime.ExceptionServices;
using System.Text.Json;
using System.Text.Json.Nodes;
using ModelContextProtocol;
using ModelContextProtocol.Protocol;
using Seo.Api.Auth;
using Seo.Api.Core;
using Seo.Api.Providers;

namespace Seo.Api.Mcp;

/// <summary>Marks a method that answers one or more tools from Resources/mcp-tools.json.</summary>
[AttributeUsage(AttributeTargets.Method)]
public class ToolAttribute(params string[] names) : Attribute { public string[] Names { get; } = names; }

/// <summary>One use of a tool: who asked, for which project, with which checked arguments.</summary>
public record Call(string Tool, Ctx Ctx, JsonObject Args, string BaseUrl, string Client, CancellationToken Stop)
{
    public string ProjectId => Ctx.ProjectId;
    public bool Has(string name) => Args[name] is not null;
    public string? Text(string name) => (string?)Args[name];
    public string Need(string name) => Text(name) ?? throw AppError.Invalid($"{name} is required");
    public int? Int(string name) => Args[name] is { } v ? (int)v.GetValue<double>() : null;
    public double? Number(string name) => Args[name]?.GetValue<double>();
    public bool? Flag(string name) => (bool?)Args[name];
    public string[]? List(string name) => (Args[name] as JsonArray)?.Select(x => (string)x!).ToArray();
    /// <summary>One argument, or all of them, as a typed value.</summary>
    public T As<T>(string? name = null)
    {
        try { return (name is null ? Args : Args[name]).Deserialize<T>(Json.Options)!; }
        catch (JsonException e) { throw AppError.Invalid(e.Message); }
    }
    public T Checked<T>() { var input = As<T>(); Guard.Validate(input); return input; }
    public string Page(string path = "") => $"{BaseUrl}/p/{ProjectId}{path}";
}

/// <summary>What a tool gives back. Say comes first in the text; Path is the app page showing the same thing.</summary>
public record Answer(object? Data, string? Path = null, string? Say = null, bool Failed = false, bool Whole = false, byte[]? Image = null, string ImageType = "image/jpeg", JsonObject? Meta = null);

/// <summary>A finished tool result, ready for an MCP client or for the chat.</summary>
public record Outcome(string Text, JsonObject? Data, bool Failed, byte[]? Image = null, string? ImageType = null, JsonObject? Meta = null);

public static class ToolHost
{
    public record Entry(Tool Tool, JsonObject Schema, MethodInfo Method, bool NeedsProject);
    const int TextBudget = 40_000;

    public static readonly IReadOnlyDictionary<string, MethodInfo> Methods = typeof(ToolHost).Assembly.GetTypes()
        .SelectMany(t => t.GetMethods(BindingFlags.Public | BindingFlags.Instance | BindingFlags.DeclaredOnly))
        .SelectMany(m => m.GetCustomAttribute<ToolAttribute>()?.Names.Select(n => (n, m)) ?? []).ToDictionary(x => x.n, x => x.m);

    /// <summary>Every tool in catalogue order. A catalogue entry with no method, or the reverse, stops the app from starting.</summary>
    public static readonly IReadOnlyList<Entry> Tools = Load();
    static readonly Dictionary<string, Entry> ByName = Tools.ToDictionary(t => t.Tool.Name);
    public static Entry? Find(string name) => ByName.GetValueOrDefault(name);

    static List<Entry> Load()
    {
        var catalogue = JsonNode.Parse(File.ReadAllText(Path.Combine(AppContext.BaseDirectory, "Resources", "mcp-tools.json")))!.AsArray().OfType<JsonObject>().ToList();
        var names = catalogue.Select(t => (string)t["name"]!).ToHashSet();
        var wrong = names.Except(Methods.Keys).Select(n => $"{n} has no method").Concat(Methods.Keys.Except(names).Select(n => $"{n} is not in the catalogue")).ToList();
        if (wrong.Count > 0) throw new InvalidOperationException("Tools: " + string.Join(", ", wrong));
        return catalogue.Select(t =>
        {
            var schema = t["inputSchema"]!.AsObject();
            return new Entry(t.Deserialize<Tool>(McpJsonUtilities.DefaultOptions)!, schema, Methods[(string)t["name"]!], (schema["required"] as JsonArray)?.Any(r => (string)r! == "projectId") == true);
        }).ToList();
    }

    public static void AddTools(this IServiceCollection services) { foreach (var type in Methods.Values.Select(m => m.DeclaringType!).Distinct()) services.AddScoped(type); }

    public static async Task<Outcome> Run(Entry tool, JsonObject args, Ctx caller, IServiceProvider services, string baseUrl, string client, CancellationToken stop)
    {
        var name = tool.Tool.Name;
        try
        {
            var problems = Schema.Check(tool.Schema, args);
            if (problems.Count > 0) throw AppError.Invalid(string.Join("; ", problems.Take(10)));
            var ctx = tool.NeedsProject ? caller with { OpenProject = await services.GetRequiredService<CallerService>().AccessibleProject(caller, (string)args["projectId"]!) ?? throw new AppError("NOT_FOUND", "Project not found. Call list_projects for the ids you can use.") } : caller;
            CostScope.Current = ctx;
            var call = new Call(name, ctx, args, baseUrl, client, stop);
            object? returned;
            try { returned = tool.Method.Invoke(services.GetRequiredService(tool.Method.DeclaringType!), [call]); }
            catch (TargetInvocationException e) when (e.InnerException is not null) { ExceptionDispatchInfo.Throw(e.InnerException); throw; }
            if (returned is Task task) { await task; returned = task.GetType().GetProperty("Result")!.GetValue(task); }
            return Finish(call, returned as Answer ?? new Answer(returned));
        }
        catch (OperationCanceledException) when (stop.IsCancellationRequested) { throw; }
        catch (Exception e)
        {
            if (e is not AppError) services.GetRequiredService<ILoggerFactory>().CreateLogger("Tools").LogError(e, "Tool {Tool} failed", name);
            return new(Explain(e), null, true);
        }
    }

    static string Explain(Exception e) => e is not AppError error ? "Something went wrong on the server. Try again; if it keeps failing, check the server log." : error.Code switch
    {
        "UNKNOWN_LOCATION" => $"{error.Message} Call search_serp_locations and pass the returned locationName exactly.",
        "UPSTREAM_UNAVAILABLE" => $"{(error.Message == error.Code ? "The request could not be completed." : error.Message)} The data provider is temporarily unavailable; this is not a problem with the request.",
        "DATAFORSEO_AUTH_FAILED" or "SEO_API_NOT_CONFIGURED" => "SEO data isn't set up on this server, or its DataForSEO key was refused. The person running it needs to check the key.",
        "FORBIDDEN" when error.Message == error.Code => "Your role in this organization doesn't allow this.",
        "NOT_FOUND" when error.Message == error.Code => "Nothing was found with that id in this project.",
        _ => error.Message,
    };

    static Outcome Finish(Call call, Answer answer)
    {
        var node = JsonSerializer.SerializeToNode(answer.Data, Json.Options);
        var data = node as JsonObject ?? new JsonObject { ["result"] = node };
        if (call.Ctx.OpenProject is not null)
        {
            var meta = new JsonObject { ["projectId"] = call.ProjectId };
            if (answer.Path is not null) meta["url"] = call.Page(answer.Path);
            data["meta"] = meta;
        }
        var json = Json.Write(data);
        if (!answer.Whole && json.Length > TextBudget) json = $"{json[..TextBudget]}…\n[Cut at {TextBudget} characters. Ask for fewer rows, or read the full structured result.]";
        return new(answer.Say is null ? json : $"{answer.Say}\n{json}", data, answer.Failed, answer.Image, answer.ImageType, answer.Meta);
    }
}
