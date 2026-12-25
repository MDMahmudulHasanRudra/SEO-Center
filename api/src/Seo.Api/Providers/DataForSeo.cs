using System.Net;
using System.Text;
using System.Text.Json;
using System.Text.Json.Nodes;
using System.Text.RegularExpressions;
using Seo.Api.Core;

namespace Seo.Api.Providers;

/// <summary>Calls DataForSEO. Every feature that needs keyword, ranking or backlink data comes through here.</summary>
public partial class DataForSeo(IHttpClientFactory http, IConfiguration config, Cache cache, ILogger<DataForSeo> log)
{
    const string Live = "https://api.dataforseo.com", Sandbox = "https://sandbox.dataforseo.com";
    static readonly HashSet<int> UpstreamFailures = [40101, 40103, 50000, 50301, 50302, 50303, 50304, 50401, 50402];
    static readonly HashSet<int> InProgress = [20100, 40601, 40602];
    // DataForSEO refuses more than 30 requests at once.
    static readonly SemaphoreSlim Slots = new(20);

    public bool Configured => KeyFrom(k => config[k]) is not null;

    /// <summary>The login and password typed on the Integrations page, or the single key from .env.</summary>
    public static string? KeyFrom(Func<string, string?> read)
    {
        static string? Text(string? value) => string.IsNullOrWhiteSpace(value) ? null : value.Trim();
        return Text(read("DataForSeo:Login")) is { } login && Text(read("DataForSeo:Password")) is { } password ? $"{login}:{password}" : Text(read("DataForSeo:ApiKey"));
    }

    public Task<JsonNode> Post(string path, object[] tasks, CancellationToken stop = default) => Send(HttpMethod.Post, Live, path, tasks, stop);
    public Task<JsonNode> Get(string path, CancellationToken stop = default) => Send(HttpMethod.Get, Live, path, null, stop);

    /// <summary>One task, answered at once. Returns the task; a search with no results counts as an empty answer.</summary>
    public async Task<JsonNode> Ask(string path, object input, bool emptyIsFine = false, CancellationToken stop = default) =>
        Checked(await Post(path, [input], stop), emptyIsFine);

    public async Task<JsonNode> GetTask(string path) => Checked(await Get(path), false);

    /// <summary>The first result of a task, or null.</summary>
    public async Task<JsonNode?> Result(string path, object input, bool emptyIsFine = false) => First((await Ask(path, input, emptyIsFine))["result"]);

    public static JsonNode? First(JsonNode? list) => list is JsonArray { Count: > 0 } items ? items[0] : null;
    public static IEnumerable<JsonNode> Items(JsonNode? result) => ((result?["items"] as JsonArray) ?? []).OfType<JsonNode>();

    public static string? InvalidField(string? message) => message is null ? null : FieldPattern().Match(message) is { Success: true } m ? m.Groups[1].Value : null;
    [GeneratedRegex(@"Invalid Field:\s*'([^']+)'", RegexOptions.IgnoreCase)] private static partial Regex FieldPattern();

    static bool NoResults(JsonNode task) => task["status_message"].Text()?.Contains("no search results", StringComparison.OrdinalIgnoreCase) == true;

    static JsonNode Checked(JsonNode response, bool emptyIsFine)
    {
        if (response["status_code"].Int() != 20000) throw Failed(response["status_code"].Int(), response["status_message"].Text());
        var task = First(response["tasks"]) ?? throw new AppError("INTERNAL_ERROR", "DataForSEO response missing task");
        if (task["status_code"].Int() == 20000 || emptyIsFine && NoResults(task)) return task;
        var error = Failed(task["status_code"].Int(), task["status_message"].Text());
        // Callers must not repeat a question that failed but was paid for.
        if (response["cost"].Number() > 0) error.Data["charged"] = true;
        throw error;
    }

    static AppError Failed(int? status, string? message) =>
        new(status is { } s && UpstreamFailures.Contains(s) ? "UPSTREAM_UNAVAILABLE" : "INTERNAL_ERROR", message ?? "DataForSEO request failed");

    /// <summary>Upstream: the provider failed, so asking again may work.</summary>
    public record Queued(string Status, JsonNode? Result, string? Message, bool Upstream = false);

    /// <summary>Reads a posted task: pending, completed or failed.</summary>
    public async Task<Queued> Collect(string path, string taskId)
    {
        var response = await Get($"{path}/{Uri.EscapeDataString(taskId)}");
        var task = First(response["tasks"]);
        if (response["status_code"].Int() != 20000 || task is null) throw Failed(response["status_code"].Int(), response["status_message"].Text());
        var status = task["status_code"].Int();
        if (status is { } s && InProgress.Contains(s)) return new("pending", null, null);
        if (status == 20000 || NoResults(task)) return new("completed", First(task["result"]), null);
        return new("failed", null, task["status_message"].Text() ?? $"DataForSEO task failed ({status})", status is { } code && UpstreamFailures.Contains(code) && !(response["cost"].Number() > 0));
    }

    /// <summary>Posts up to 100 tasks and returns task ids by the tag each was sent with. Refused ones are left out.</summary>
    public async Task<Dictionary<string, string>> PostTasks(string path, IEnumerable<object> tasks)
    {
        var response = await Post(path, tasks.ToArray());
        if (response["status_code"].Int() != 20000) throw Failed(response["status_code"].Int(), response["status_message"].Text());
        var ids = new Dictionary<string, string>();
        foreach (var task in (response["tasks"] as JsonArray ?? []).OfType<JsonNode>())
        {
            var (tag, id) = (task["data"]?["tag"].Text(), task["id"].Text());
            if (task["status_code"].Int() == 20100 && tag is not null && id is not null) ids[tag] = id;
            else log.LogWarning("DataForSEO refused a task on {Path}: {Status} {Message}", path, task["status_code"].Int(), task["status_message"].Text());
        }
        return ids;
    }

    /// <summary>Asks the free sandbox whether a place name is one Google knows. Null when it can't tell.</summary>
    public async Task<string?> LocationProblem(string locationName, string language)
    {
        try
        {
            using var stop = new CancellationTokenSource(TimeSpan.FromSeconds(10));
            var response = await Send(HttpMethod.Post, Sandbox, "/v3/serp/google/organic/live/advanced",
                [new { keyword = "pizza", location_name = locationName, language_code = language, depth = 10 }], stop.Token);
            var task = First(response["tasks"]);
            return task?["status_code"].Int() is >= 40000 and < 50000 ? task["status_message"].Text() : null;
        }
        catch (Exception e) when (e is AppError or OperationCanceledException)
        {
            log.LogWarning(e, "Could not check the location name; continuing");
            return null;
        }
    }

    async Task<JsonNode> Send(HttpMethod method, string host, string path, object[]? tasks, CancellationToken stop)
    {
        var key = KeyFrom(k => config[k]);
        if (key is null) throw new AppError("DATAFORSEO_AUTH_FAILED", "Add your DataForSEO API key to use this feature.");
        if (key == "sample") return SampleData.Answer(path, tasks);
        // The dashboard shows a login and password; accept those as well as the ready-made base64 form.
        if (key.Contains(':')) key = Convert.ToBase64String(Encoding.UTF8.GetBytes(key));
        await Slots.WaitAsync(stop);
        try
        {
            for (var attempt = 0; ; attempt++)
            {
                using var request = new HttpRequestMessage(method, host + path) { Headers = { Authorization = new("Basic", key) } };
                if (tasks is not null) request.Content = new StringContent(JsonSerializer.Serialize(tasks, Wire), Encoding.UTF8, "application/json");
                HttpResponseMessage response;
                try { response = await http.CreateClient("dataforseo").SendAsync(request, stop); }
                catch (Exception e) when (e is HttpRequestException or TaskCanceledException && !stop.IsCancellationRequested)
                {
                    throw new AppError("UPSTREAM_UNAVAILABLE", $"DataForSEO could not be reached on {path}");
                }
                using (response)
                {
                    var text = await response.Content.ReadAsStringAsync(stop);
                    var body = Parse(text);
                    if (response.IsSuccessStatusCode && body is not null)
                    {
                        if (host == Live) await Charge(path, body);
                        // 40202: too many a minute. 40209: too many at once. Nothing was charged.
                        var status = First(body["tasks"])?["status_code"].Int() ?? body["status_code"].Int();
                        if (status is 40202 or 40209 && attempt < 4) { await Task.Delay(TimeSpan.FromSeconds(2 << attempt), stop); continue; }
                        return body;
                    }
                    // Never repeat a posted task: it may have been created and charged.
                    var retry = response.StatusCode == HttpStatusCode.TooManyRequests || (int)response.StatusCode >= 500 && !path.EndsWith("/task_post");
                    if (retry && attempt < 2) { await Task.Delay(500 << attempt, stop); continue; }
                    log.LogWarning("DataForSEO answered {Status} on {Path}: {Body}", (int)response.StatusCode, path, text.Length > 500 ? text[..500] : text);
                    throw new AppError((int)response.StatusCode switch
                    {
                        >= 500 => "UPSTREAM_UNAVAILABLE", 429 => "RATE_LIMITED", 401 or 403 => "DATAFORSEO_AUTH_FAILED", _ => "INTERNAL_ERROR",
                    }, $"DataForSEO HTTP {(int)response.StatusCode} on {path}");
                }
            }
        }
        finally { Slots.Release(); }
    }

    async Task Charge(string path, JsonNode body)
    {
        var usd = body["cost"].Number() ?? 0;
        if (usd <= 0) return;
        try { await cache.RecordCost("dataforseo", IdTail().Replace(path, ""), usd, CostScope.Current?.OrganizationId, CostScope.Current?.OpenProject?.Id); }
        catch (Exception e) { log.LogError(e, "Could not record a DataForSEO cost of {Usd}", usd); }
    }
    [GeneratedRegex(@"(?<=/(task_get/advanced|locations))/.*")] private static partial Regex IdTail();

    static JsonNode? Parse(string text) { try { return JsonNode.Parse(text); } catch (JsonException) { return null; } }
    static readonly JsonSerializerOptions Wire = new() { DefaultIgnoreCondition = System.Text.Json.Serialization.JsonIgnoreCondition.WhenWritingNull };
}

/// <summary>Who the current work is for, so spending can be shown per project.</summary>
public static class CostScope
{
    static readonly AsyncLocal<Ctx?> Holder = new();
    public static Ctx? Current { get => Holder.Value; set => Holder.Value = value; }
    /// <summary>For work nobody is waiting for. Set it in the method that does the work: a value set inside an awaited method is gone when that returns.</summary>
    public static Ctx For(string organizationId, Data.Entities.Project? project = null) => new("system", "", organizationId, "owner", project);

    /// <summary>Adds up what lookups cost while one chat reply is written.</summary>
    public class Meter { public double Usd; }
    static readonly AsyncLocal<Meter?> Counter = new();
    public static Meter? Spent { get => Counter.Value; set => Counter.Value = value; }
}

/// <summary>Reads loosely typed provider answers without throwing on a missing or odd field.</summary>
public static class NodeReading
{
    public static string? Text(this JsonNode? node) => node is JsonValue v && v.TryGetValue(out string? s) ? s : null;
    public static double? Number(this JsonNode? node) =>
        node is JsonValue v && v.GetValueKind() == JsonValueKind.Number && double.TryParse(v.ToJsonString(), System.Globalization.CultureInfo.InvariantCulture, out var d) ? d : null;
    public static int? Int(this JsonNode? node) => node.Number() is { } d ? (int)Math.Clamp(Math.Round(d), int.MinValue, int.MaxValue) : null;
    public static bool? Flag(this JsonNode? node) => node is JsonValue v && v.TryGetValue(out bool b) ? b : null;
    public static IEnumerable<JsonNode> List(this JsonNode? node) => ((node as JsonArray) ?? []).OfType<JsonNode>();
}
