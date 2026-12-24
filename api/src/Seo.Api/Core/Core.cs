using System.ComponentModel.DataAnnotations;
using System.Reflection;
using System.Text.Encodings.Web;
using System.Text.Json;
using System.Text.Json.Serialization;
using Seo.Api.Data.Entities;

namespace Seo.Api.Core;

/// <summary>An expected failure. The UI maps <see cref="Code"/> to its own copy.</summary>
public class AppError(string code, string? message = null) : Exception(message ?? code)
{
    public string Code { get; } = code;

    public static AppError NotFound() => new("NOT_FOUND");
    public static AppError Invalid(string message) => new("VALIDATION_ERROR", message);

    public int Status => Code switch
    {
        "UNAUTHENTICATED" => 401,
        "PAYMENT_REQUIRED" or "INSUFFICIENT_CREDITS" => 402,
        "FORBIDDEN" or "NO_TEAM" => 403,
        "NOT_FOUND" => 404,
        "CONFLICT" or "AUDIT_ALREADY_RUNNING" => 409,
        "VALIDATION_ERROR" or "UNKNOWN_LOCATION" or "AI_VISIBILITY_ERROR" => 400,
        "RATE_LIMITED" => 429,
        "UPSTREAM_UNAVAILABLE" or "DATAFORSEO_AUTH_FAILED" => 502, "AUTH_CONFIG_MISSING" => 424,
        // Codes like gsc_reconnect_required or ga4_quota_exhausted: an outside service, not a fault here.
        [>= 'a' and <= 'z', ..] => 424,
        _ => 500,
    };
}

/// <summary>Who is calling, in which organization, and on which project.</summary>
public record Ctx(string UserId, string UserEmail, string OrganizationId, string Role, Project? OpenProject = null)
{
    public Project Project => OpenProject ?? throw new InvalidOperationException("No project in this call");
    public string ProjectId => Project.Id;
}

public enum Scope { Project, User, Public }

[AttributeUsage(AttributeTargets.Method)]
public class RpcAttribute(string path, Scope scope = Scope.Project) : Attribute
{
    public string Path { get; } = path;
    public Scope Scope { get; } = scope;
}

public static class Json
{
    public static readonly JsonSerializerOptions Options = new(JsonSerializerDefaults.Web)
    {
        Encoder = JavaScriptEncoder.UnsafeRelaxedJsonEscaping,
        NumberHandling = JsonNumberHandling.Strict,
        Converters = { new JsonStringEnumConverter(JsonNamingPolicy.CamelCase), new LooseNumber() },
    };

    public static string Write(object? value) => JsonSerializer.Serialize(value, Options);
    public static T? Read<T>(string? json) =>
        string.IsNullOrEmpty(json) ? default : JsonSerializer.Deserialize<T>(json, Options);
}

/// <summary>A number a form may send as text; an empty box is no number.</summary>
public class LooseNumber : JsonConverter<double?>
{
    public override double? Read(ref Utf8JsonReader reader, Type type, JsonSerializerOptions options) => reader.TokenType switch
    {
        JsonTokenType.Number => reader.GetDouble(),
        JsonTokenType.Null => null,
        JsonTokenType.String when string.IsNullOrWhiteSpace(reader.GetString()) => null,
        JsonTokenType.String when double.TryParse(reader.GetString(), System.Globalization.NumberStyles.Float, System.Globalization.CultureInfo.InvariantCulture, out var n) && double.IsFinite(n) => n,
        _ => throw new JsonException("Invalid number"),
    };
    public override void Write(Utf8JsonWriter writer, double? value, JsonSerializerOptions options) { if (value is { } n) writer.WriteNumberValue(n); else writer.WriteNullValue(); }
}

public static class Clock
{
    /// <summary>The ISO form JavaScript's toISOString writes; text columns compare by it.</summary>
    public static string Iso(DateTime utc) => utc.ToString("yyyy-MM-ddTHH:mm:ss.fffZ");
    public static string NowIso() => Iso(DateTime.UtcNow);
    public static DateTime Now() => DateTime.UtcNow;
}

/// <summary>Checks the attributes written on a record's constructor parameters, in nested records and lists too.</summary>
public static class Guard
{
    static readonly System.Collections.Concurrent.ConcurrentDictionary<Type, (PropertyInfo Property, ValidationAttribute[] Rules)[]> Known = new();

    static (PropertyInfo, ValidationAttribute[])[] Members(Type type)
    {
        var parameters = type.GetConstructors().SelectMany(c => c.GetParameters()).Where(p => p.Name is not null).ToLookup(p => p.Name!);
        return type.GetProperties(BindingFlags.Public | BindingFlags.Instance).Where(p => p.GetIndexParameters().Length == 0)
            .Select(p => (p, parameters[p.Name].SelectMany(x => x.GetCustomAttributes<ValidationAttribute>()).Concat(p.GetCustomAttributes<ValidationAttribute>()).ToArray())).ToArray();
    }

    public static void Validate(object? input)
    {
        if (input is null) throw AppError.Invalid("A request body is required.");
        var problems = new List<string>();
        Check(input, problems);
        if (problems.Count > 0) throw AppError.Invalid(string.Join("; ", problems));
    }

    static void Check(object? value, List<string> problems)
    {
        if (value is System.Collections.IEnumerable list and not string) { foreach (var item in list) Check(item, problems); return; }
        if (value is null || value.GetType().Assembly != typeof(Guard).Assembly || value.GetType().IsEnum) return;
        foreach (var (property, rules) in Known.GetOrAdd(value.GetType(), Members))
        {
            var held = property.GetValue(value);
            problems.AddRange(rules.Where(r => !r.IsValid(held)).Select(r => r.FormatErrorMessage(JsonNamingPolicy.CamelCase.ConvertName(property.Name))));
            Check(held, problems);
        }
    }
}

/// <summary>Finds every [Rpc] method and serves POST /api/rpc/{module}/{name}.</summary>
public static class RpcHost
{
    public record Entry(string Path, Scope Scope, MethodInfo Method, Type? Input);

    public static readonly IReadOnlyDictionary<string, Entry> Entries = typeof(RpcHost).Assembly.GetTypes()
        .SelectMany(t => t.GetMethods(BindingFlags.Public | BindingFlags.Instance | BindingFlags.DeclaredOnly))
        .Select(m => (Method: m, Rpc: m.GetCustomAttribute<RpcAttribute>()))
        .Where(x => x.Rpc is not null)
        .ToDictionary(x => x.Rpc!.Path, x => new Entry(x.Rpc!.Path, x.Rpc.Scope, x.Method,
            x.Method.GetParameters().Select(p => p.ParameterType)
                .FirstOrDefault(t => t != typeof(Ctx) && t != typeof(CancellationToken) && t != typeof(HttpContext))));

    public static void AddRpc(this IServiceCollection services)
    {
        foreach (var type in Entries.Values.Select(e => e.Method.DeclaringType!).Distinct())
            services.AddScoped(type);
    }

    public static void MapRpc(this WebApplication app) =>
        app.MapPost("/api/rpc/{module}/{name}", async (string module, string name, HttpContext http) =>
        {
            if (!Entries.TryGetValue($"{module}/{name}", out var entry)) throw AppError.NotFound();
            // Browsers cannot send JSON cross-site without a preflight, which this server never grants.
            if (!http.Request.HasJsonContentType()) throw AppError.Invalid("JSON body required");
            using var body = await JsonDocument.ParseAsync(http.Request.Body, cancellationToken: http.RequestAborted);

            Ctx? ctx = null;
            if (entry.Scope != Scope.Public)
            {
                var projectId = body.RootElement.TryGetProperty("projectId", out var id) ? id.GetString() : null;
                ctx = await http.RequestServices.GetRequiredService<Auth.CallerService>()
                    .Resolve(http, projectId, entry.Scope == Scope.Project);
                await http.RequestServices.GetRequiredService<AppAddress>().Remember(http, ctx.UserId);
            }
            Providers.CostScope.Current = ctx;
            var result = await Invoke(entry, http.RequestServices, ctx, body.RootElement, http, http.RequestAborted);
            return result as IResult ?? Results.Text(Json.Write(result), "application/json");
        });

    public static async Task<object?> Invoke(Entry entry, IServiceProvider services, Ctx? ctx, JsonElement data,
        HttpContext? http, CancellationToken ct)
    {
        object? input = null;
        if (entry.Input is not null)
        {
            try { input = data.Deserialize(entry.Input, Json.Options); }
            catch (JsonException e) { throw AppError.Invalid(e.Message); }
            Guard.Validate(input);
        }
        var arguments = entry.Method.GetParameters().Select(p =>
            p.ParameterType == typeof(Ctx) ? ctx :
            p.ParameterType == typeof(CancellationToken) ? ct :
            p.ParameterType == typeof(HttpContext) ? http : input).ToArray();
        object? returned;
        try { returned = entry.Method.Invoke(services.GetRequiredService(entry.Method.DeclaringType!), arguments); }
        catch (TargetInvocationException e) when (e.InnerException is not null)
        {
            System.Runtime.ExceptionServices.ExceptionDispatchInfo.Capture(e.InnerException).Throw();
            throw;
        }
        if (returned is not Task task) return returned;
        await task;
        return entry.Method.ReturnType.IsGenericType ? task.GetType().GetProperty("Result")!.GetValue(task) : null;
    }
}

/// <summary>Turns failures into {code}; details go to the log, never to the browser.</summary>
public class ErrorMiddleware(RequestDelegate next, ILogger<ErrorMiddleware> log)
{
    public async Task Invoke(HttpContext http)
    {
        try { await next(http); }
        catch (OperationCanceledException) when (http.RequestAborted.IsCancellationRequested) { }
        catch (Exception e) when (!http.Response.HasStarted)
        {
            var error = e as AppError ?? (e is JsonException or BadHttpRequestException ? AppError.Invalid(e.Message) : null);
            if (error is null) log.LogError(e, "Unhandled error on {Path}", WebSecurity.SafePath(http.Request.Path));
            else log.LogInformation("{Path} -> {Code}: {Message}", WebSecurity.SafePath(http.Request.Path), error.Code, error.Message);
            http.Response.StatusCode = error?.Status ?? 500;
            await http.Response.WriteAsJsonAsync(new { code = error?.Code ?? "INTERNAL_ERROR", message = error?.Message ?? "Something went wrong" });
        }
    }
}
