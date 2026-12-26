using System.Net.Http.Json;
using System.Text.Json;
using System.Text.Json.Nodes;
using Seo.Api.Core;

namespace Seo.Api.Providers;

/// <summary>Small builders for the JSON schemas models are asked to answer in.</summary>
public static class Shape
{
    public static JsonObject Text(string? description = null) => With(new() { ["type"] = "string" }, description);
    public static JsonObject Number(string? description = null) => With(new() { ["type"] = "integer" }, description);
    public static JsonObject List(JsonObject of, int? min = null, int? max = null)
    {
        var list = new JsonObject { ["type"] = "array", ["items"] = of };
        if (min is not null) list["minItems"] = min;
        if (max is not null) list["maxItems"] = max;
        return list;
    }
    public static JsonObject Of(params (string Name, JsonObject Type)[] fields) => new()
    {
        ["type"] = "object", ["properties"] = new JsonObject(fields.Select(f => KeyValuePair.Create(f.Name, (JsonNode?)f.Type))),
        ["required"] = new JsonArray(fields.Select(f => (JsonNode?)f.Name).ToArray()), ["additionalProperties"] = false,
    };
    static JsonObject With(JsonObject type, string? description) { if (description is not null) type["description"] = description; return type; }
}

/// <summary>Something the model may call while it works. A thrown AppError is told to the model, not to the user.</summary>
/// <param name="First">The answer needs this one, so a small model that would skip it is made to start with it.</param>
public record ModelTool(string Name, string Description, JsonObject Input, Func<JsonNode, CancellationToken, Task<object?>> Run, bool First = false);

/// <summary>Language models, from whichever AI helper is connected. The key "sample" answers with made-up text and calls nobody.</summary>
public class OpenRouter(IHttpClientFactory clients, IConfiguration config, Cache cache, ILogger<OpenRouter> log)
{
    AiSetup Setup => AiSetup.From(k => config[k]);
    public bool Configured => Setup.Configured;
    public bool Sample => Setup.Sample;
    public bool Slow => Setup.Provider.Slow;
    /// <summary>How long to wait for work that usually takes this long. The longest, 2 minutes, stays under the 5 at which nginx gives up.</summary>
    public TimeSpan Allow(TimeSpan usual) => Setup.Provider.Slow ? usual * 2.4 : usual;
    public string Model => Setup.Model ?? "";

    AiSetup Ready() => Setup is { Configured: true } setup ? setup : throw new AppError("AUTH_CONFIG_MISSING", "Connect an AI helper on the Integrations page to use this.");

    /// <summary>One chat request. The body has everything but the model.</summary>
    public async Task<JsonNode> Chat(JsonObject body, string operation, CancellationToken stop = default)
    {
        var setup = Ready();
        using var response = await Send(setup, body, false, stop);
        var text = await Read(response, stop);
        JsonNode? answer = null;
        try { answer = JsonNode.Parse(text); } catch (JsonException) { }
        await Charge(Cost(answer), operation);
        if (answer is JsonObject && answer["error"] is null && answer["choices"].List().FirstOrDefault()?["message"] is JsonObject message) return Clean(setup, message);
        var reason = AiErrors.Reason(text);
        log.LogWarning("{Provider} gave no answer: {Message}", setup.Provider.Id, reason);
        throw AiErrors.Refusal(setup, body["model"].Text(), ((answer as JsonObject)?["error"] as JsonObject)?["code"].Int() ?? (int)response.StatusCode, reason);
    }

    static double? Cost(JsonNode? answer) => ((answer as JsonObject)?["usage"] as JsonObject)?["cost"].Number();
    async Task Charge(double? cost, string operation)
    {
        if (cost is > 0 and var usd) await cache.RecordCost("openrouter", operation, usd, CostScope.Current?.OrganizationId, CostScope.Current?.OpenProject?.Id);
    }

    async Task<string> Read(HttpResponseMessage response, CancellationToken stop)
    {
        try { return await response.Content.ReadAsStringAsync(stop); }
        catch (Exception e) when (Broken(e, stop)) { throw Unreachable(Setup, e); }
    }

    static bool Broken(Exception e, CancellationToken stop) => e is HttpRequestException or JsonException or IOException || e is OperationCanceledException && !stop.IsCancellationRequested;
    AppError Unreachable(AiSetup setup, Exception e)
    {
        log.LogWarning("{Provider} could not be reached: {Message}", setup.Provider.Id, e.Message);
        return new("UPSTREAM_UNAVAILABLE", e is OperationCanceledException ? $"{setup.Provider.Name} took too long to answer. Try again in a moment."
            : setup.Provider.Local ? $"{setup.Provider.Name} is not answering on this computer. Start it, then try again."
            : $"{setup.Provider.Name} could not be reached. Check the internet connection and try again.");
    }

    async Task<string> FirstModel(AiSetup setup, CancellationToken stop)
    {
        try
        {
            using var request = Request(setup, HttpMethod.Get, "/models");
            using var response = await clients.CreateClient("openrouter").SendAsync(request, stop);
            var body = await response.Content.ReadAsStringAsync(stop);
            if (!response.IsSuccessStatusCode) throw AiErrors.Refusal(setup, null, (int)response.StatusCode, AiErrors.Reason(body));
            return JsonNode.Parse(body)?["data"].List().Select(m => m["id"].Text()).FirstOrDefault(id => id is not null && !id.Contains("embed"))
                ?? throw new AppError("UPSTREAM_UNAVAILABLE", $"{setup.Provider.Name} has no model ready. Download one, then try again.");
        }
        catch (Exception e) when (Broken(e, stop)) { throw Unreachable(setup, e); }
    }

    static HttpRequestMessage Request(AiSetup setup, HttpMethod method, string path)
    {
        if (!Uri.TryCreate(setup.Url + path, UriKind.Absolute, out var url) || url.Scheme is not ("http" or "https")) throw new AppError("AUTH_CONFIG_MISSING", "The address of the AI helper is not a web address.");
        var request = new HttpRequestMessage(method, url);
        if (setup.Provider.Id == "other") request.Options.Set(Crawl.PublicWeb.OnlyPublic, true);
        // A key saved for another choice must not go to a program on this computer.
        if (setup.Key is { } key && !setup.Provider.Local) request.Headers.TryAddWithoutValidation("Authorization", "Bearer " + key);
        return request;
    }

    /// <summary>Rewrites a request so it holds only what this provider accepts. Callers say "reasoning_effort" and "max_tokens".</summary>
    static void Fit(AiSetup setup, JsonObject body)
    {
        var effort = body["reasoning_effort"].Text();
        body.Remove("reasoning_effort");
        if (effort is not null && setup.Provider.Id == "openrouter") body["reasoning"] = new JsonObject { ["effort"] = effort };
        if (setup.Provider.Id == "gemini")
        {
            if (effort is not null) body["reasoning_effort"] = effort;
            // Gemini's thinking is counted against the limit, so a small one leaves no room to answer.
            if (body["max_tokens"].Int() is < 2048) body["max_tokens"] = 2048;
            foreach (var tool in body["tools"].List()) Loosen(tool["function"]?["parameters"]);
        }
        // An answer without a limit could outlast the wait for it.
        if (setup.Provider.Slow) body["max_tokens"] = Math.Min(body["max_tokens"].Int() ?? int.MaxValue, 2500);
        if (setup.Provider.Id == "groq" && body["max_tokens"] is { } most) { body.Remove("max_tokens"); body["max_completion_tokens"] = most.DeepClone(); }
    }

    static void Loosen(JsonNode? schema)
    {
        if (schema is JsonObject map) { map.Remove("additionalProperties"); map.Remove("$schema"); }
        foreach (var child in schema switch { JsonObject o => o.Select(p => p.Value), JsonArray a => a, _ => [] }) Loosen(child);
    }

    /// <summary>Drops one thing a model may not take, so the request can be tried again. False when there is nothing left to drop.</summary>
    static bool Simplify(JsonObject body)
    {
        if (body.Remove("response_format")) return true;
        if (body.Remove("reasoning") | body.Remove("reasoning_effort")) return true;
        var dropped = false;
        foreach (var message in body["messages"].List().OfType<JsonObject>())
            if (message["content"] is JsonArray parts && parts.Any(p => p?["type"].Text() == "image_url"))
            {
                message["content"] = string.Join('\n', parts.Select(p => p?["text"].Text()).OfType<string>().Append("(The pictures were left out: this model cannot see them.)"));
                dropped = true;
            }
        return dropped;
    }

    /// <summary>Posts to chat/completions. Returns only a successful answer; anything else is thrown as a sentence.</summary>
    async Task<HttpResponseMessage> Send(AiSetup setup, JsonObject body, bool streaming, CancellationToken stop)
    {
        body["model"] ??= setup.Model ?? await FirstModel(setup, stop);
        if (streaming) body["stream"] = true;
        Fit(setup, body);
        while (true)
        {
            using var request = Request(setup, HttpMethod.Post, "/chat/completions");
            request.Content = JsonContent.Create(body);
            HttpResponseMessage response;
            try { response = await clients.CreateClient("openrouter").SendAsync(request, streaming ? HttpCompletionOption.ResponseHeadersRead : HttpCompletionOption.ResponseContentRead, stop); }
            catch (Exception e) when (Broken(e, stop)) { throw Unreachable(setup, e); }
            if (response.IsSuccessStatusCode) return response;
            using (response)
            {
                var (status, reason) = ((int)response.StatusCode, AiErrors.Reason(await Read(response, stop)));
                log.LogWarning("{Provider} refused ({Status}): {Message}", setup.Provider.Id, status, reason);
                var unfit = status is 400 or 422 && !AiErrors.BadKey(status, reason) || status == 404 && reason?.Contains("support", StringComparison.OrdinalIgnoreCase) == true;
                if (unfit && Simplify(body)) continue;
                throw AiErrors.Refusal(setup, body["model"].Text(), status, reason, response.Headers.RetryAfter?.Delta);
            }
        }
    }

    /// <summary>Keeps what may be sent back in the next request. Extra fields are refused by some providers.</summary>
    static JsonObject Clean(AiSetup setup, JsonObject message)
    {
        var content = message["content"] is JsonArray parts ? string.Concat(parts.Select(p => p?["type"].Text() == "text" ? p["text"].Text() : null)) : message["content"].Text();
        var clean = new JsonObject { ["role"] = "assistant", ["content"] = content ?? "" };
        if (setup.Provider.Id == "openrouter" && message["reasoning_details"] is JsonArray thinking) clean["reasoning_details"] = thinking.DeepClone();
        var calls = message["tool_calls"].List().Select(c => (JsonNode?)Wanted(c["id"].Text(), c["function"]?["name"].Text() ?? "",
            c["function"]?["arguments"] is JsonObject args ? args.ToJsonString() : c["function"]?["arguments"].Text() ?? "", c["extra_content"])).ToArray();
        if (calls.Length > 0) clean["tool_calls"] = new JsonArray(calls);
        return clean;
    }

    class Call { public string? Id; public int? Index; public string Name = ""; public JsonNode? Extra; public System.Text.StringBuilder Arguments = new(); }

    /// <summary>One chat request, handing over the text as it is written. Returns the whole message, with any tool calls.</summary>
    public async Task<JsonObject> Stream(JsonObject body, string operation, Action<string> onText, CancellationToken stop)
    {
        if (Sample) return await SampleStream(body, onText, stop);
        var setup = Ready();
        using var response = await Send(setup, body, true, stop);
        // Some servers ignore "stream" and answer in one piece.
        if (response.Content.Headers.ContentType?.MediaType is "application/json" or "text/html")
        {
            var whole = await Read(response, stop);
            JsonNode? answer = null;
            try { answer = JsonNode.Parse(whole); } catch (JsonException) { }
            await Charge(Cost(answer), operation);
            if (answer is not JsonObject || answer["choices"].List().FirstOrDefault()?["message"] is not JsonObject one) throw AiErrors.Refusal(setup, body["model"].Text(), 200, AiErrors.Reason(whole));
            var clean = Clean(setup, one);
            if (clean["content"].Text() is { Length: > 0 } all) onText(all);
            return clean;
        }
        var text = new System.Text.StringBuilder();
        var calls = new List<Call>();
        var thinking = new JsonArray();
        string? finish = null;
        var (usd, done) = (0.0, false);
        try
        {
            await using var stream = await response.Content.ReadAsStreamAsync(stop);
            await foreach (var item in System.Net.ServerSentEvents.SseParser.Create(stream).EnumerateAsync(stop))
            {
                if (item.Data == "[DONE]") { done = true; break; }
                var part = JsonNode.Parse(item.Data);
                if (part is not JsonObject || part["error"] is not null) throw AiErrors.Refusal(setup, body["model"].Text(), ((part as JsonObject)?["error"] as JsonObject)?["code"].Int() ?? 502, AiErrors.Reason(item.Data));
                usd = Cost(part) ?? usd;
                if (part["choices"].List().FirstOrDefault() is not { } choice) continue;
                finish = choice["finish_reason"].Text() ?? finish;
                var delta = choice["delta"];
                if (delta?["content"].Text() is { Length: > 0 } piece) { text.Append(piece); onText(piece); }
                foreach (var detail in delta?["reasoning_details"].List() ?? []) thinking.Add(detail.DeepClone());
                foreach (var call in delta?["tool_calls"].List() ?? [])
                {
                    // Not every server numbers parallel calls; then a new id starts a new one.
                    var (index, id) = (call["index"].Int(), call["id"].Text() is { Length: > 0 } given ? given : null);
                    var had = index is not null ? calls.FirstOrDefault(c => c.Index == index) : calls.LastOrDefault() is { } last && (id is null || id == last.Id) ? last : null;
                    if (had is null) calls.Add(had = new() { Index = index });
                    had.Id ??= id;
                    had.Extra ??= call["extra_content"]?.DeepClone();
                    var name = call["function"]?["name"].Text();
                    if (name is not null && name != had.Name) had.Name += name;
                    had.Arguments.Append(call["function"]?["arguments"].Text());
                }
            }
        }
        catch (Exception e) when (Broken(e, stop)) { throw Unreachable(setup, e); }
        finally { await Charge(usd, operation); }
        if (finish is null && !done || finish is "error" or "length") throw new AppError("UPSTREAM_UNAVAILABLE", finish == "length" ? "The AI model ran out of room before it was done. Ask for something shorter." : "The AI model stopped before it was done. Try again.");
        var message = new JsonObject { ["role"] = "assistant", ["content"] = text.ToString() };
        // Reasoning models want their own notes back between tool calls.
        if (thinking.Count > 0) message["reasoning_details"] = thinking;
        if (calls.Count > 0) message["tool_calls"] = new JsonArray(calls.Select(c => (JsonNode?)Wanted(c.Id, c.Name, c.Arguments.ToString(), c.Extra)).ToArray());
        return message;
    }

    // Gemini puts its thought signature in extra_content and refuses the next request without it.
    static JsonObject Wanted(string? id, string name, string arguments, JsonNode? extra = null)
    {
        var call = new JsonObject { ["id"] = id is { Length: > 0 } ? id : Guid.NewGuid().ToString("N")[..9], ["type"] = "function", ["function"] = new JsonObject { ["name"] = name, ["arguments"] = arguments } };
        if (extra is not null) call["extra_content"] = extra.DeepClone();
        return call;
    }

    // Looks up a tool, uses it, then answers: the same path a real reply takes.
    static async Task<JsonObject> SampleStream(JsonObject body, Action<string> onText, CancellationToken stop)
    {
        var done = body["messages"].List().Reverse().TakeWhile(m => m["role"].Text() != "user").Count(m => m["role"].Text() == "tool");
        if (done == 0) return new() { ["role"] = "assistant", ["content"] = "", ["tool_calls"] = new JsonArray(Wanted("call_1", "search_tools", """{"query":"saved keywords"}""")) };
        if (done == 1) return new() { ["role"] = "assistant", ["content"] = "", ["tool_calls"] = new JsonArray(Wanted("call_2", "list_saved_keywords", """{"limit":50}""")) };
        const string answer = "This is a **sample answer**. It read your saved keywords, but no AI model was asked. Connect an AI helper on the Integrations page for real answers.";
        foreach (var word in answer.Split(' ')) { onText(word + " "); await Task.Delay(30, stop); }
        return new() { ["role"] = "assistant", ["content"] = answer };
    }

    /// <summary>Asks for an answer in the given shape, letting the model use tools first. Null when it answered something else.</summary>
    public async Task<T?> Ask<T>(string operation, string system, object input, JsonObject shape, string effort, int maxTokens, CancellationToken stop, ModelTool[]? tools = null, int steps = 7) where T : class
    {
        tools ??= [];
        if (Sample)
        {
            foreach (var tool in tools) await tool.Run(Fill(tool.Input), stop);
            return Fill(shape).Deserialize<T>(Json.Options);
        }
        var setup = Ready();
        // Asked for in words too: not every provider can be held to a schema.
        var messages = new JsonArray(Said("system", $"{system}\nAnswer with only a JSON object, with no other text, that matches this JSON schema:\n{shape.ToJsonString()}"), Said("user", Json.Write(input)));
        var repaired = false;
        for (var step = 1; step <= steps; step++)
        {
            var body = new JsonObject { ["messages"] = messages.DeepClone(), ["max_tokens"] = maxTokens, ["reasoning_effort"] = effort };
            // The last step has no tools left, so it must answer.
            var offered = tools.Length > 0 && step < steps && !repaired;
            if (offered) body["tools"] = Describe(tools);
            if (offered && step == 1 && setup.Provider.Slow && tools.FirstOrDefault(t => t.First) is { } first)
                body["tool_choice"] = new JsonObject { ["type"] = "function", ["function"] = new JsonObject { ["name"] = first.Name } };
            if (!offered || setup.Provider.SchemaWithTools)
            {
                var format = new JsonObject { ["name"] = "answer", ["schema"] = shape.DeepClone() };
                if (setup.Provider.Strict) format["strict"] = true;
                body["response_format"] = new JsonObject { ["type"] = "json_schema", ["json_schema"] = format };
            }
            var message = await Chat(body, operation, stop);
            var calls = message["tool_calls"].List().ToList();
            messages.Add(message.DeepClone());
            if (calls.Count == 0)
            {
                if (Parse<T>(message["content"].Text(), shape) is { } made) return made;
                if (repaired) return null;
                repaired = true;
                messages.Add(Said("user", "That was not the JSON object asked for. Reply again with only the JSON object, matching the schema."));
                // The repair is extra: it must not be lost to the step limit.
                if (step == steps) steps++;
                continue;
            }
            foreach (var call in calls) messages.Add(await Run(tools, call, stop));
        }
        return null;
    }

    /// <summary>Reads JSON a model wrote, which may sit in a code block or after some words.</summary>
    static T? Parse<T>(string? text, JsonObject shape) where T : class
    {
        var (from, to) = (text?.IndexOf('{') ?? -1, text?.LastIndexOf('}') ?? -1);
        if (from < 0 || to <= from) return null;
        try
        {
            var node = JsonNode.Parse(text![from..(to + 1)]);
            return Fits(node, shape) ? node.Deserialize<T>(Json.Options) : null;
        }
        catch (JsonException) { return null; }
    }

    // Without an enforced schema a field can be missing, and callers count on all of them.
    static bool Fits(JsonNode? node, JsonNode shape) => shape["type"].Text() switch
    {
        "object" => node is JsonObject map && shape["properties"]!.AsObject().All(p => Fits(map[p.Key], p.Value!)),
        "array" => node is JsonArray list && list.All(item => Fits(item, shape["items"]!)),
        "integer" => node?.GetValueKind() == JsonValueKind.Number,
        _ => node?.GetValueKind() == JsonValueKind.String && (shape["enum"] is not JsonArray allowed || allowed.Any(a => a.Text() == node.Text())),
    };

    public static JsonObject Said(string role, string content) => new() { ["role"] = role, ["content"] = content };
    public static JsonArray Describe(IEnumerable<ModelTool> tools) => new(tools.Select(t => (JsonNode?)new JsonObject
    {
        ["type"] = "function", ["function"] = new JsonObject { ["name"] = t.Name, ["description"] = t.Description, ["parameters"] = t.Input.DeepClone() },
    }).ToArray());

    /// <summary>Runs one requested call and returns the message that answers it.</summary>
    public async Task<JsonObject> Run(IEnumerable<ModelTool> tools, JsonNode call, CancellationToken stop)
    {
        string result;
        try
        {
            var tool = tools.FirstOrDefault(t => t.Name == call["function"]?["name"].Text()) ?? throw AppError.Invalid("There is no such tool.");
            var output = await tool.Run(JsonNode.Parse(call["function"]?["arguments"].Text() is { Length: > 0 } text ? text : "{}")!, stop);
            result = output as string ?? Json.Write(output ?? new { });
        }
        catch (Exception e) when (e is AppError or JsonException) { result = Json.Write(new { error = e.Message }); }
        return new() { ["role"] = "tool", ["tool_call_id"] = call["id"].Text(), ["content"] = result };
    }

    // Made-up content in the right shape. Numbers keep the strings apart.
    static JsonNode Fill(JsonObject shape) { var count = 0; return Fill(shape, "text", ref count); }
    static JsonNode Fill(JsonNode shape, string name, ref int count)
    {
        if (shape["enum"].List().FirstOrDefault() is { } first) return first.DeepClone();
        switch (shape["type"].Text())
        {
            case "object":
                var made = new JsonObject();
                foreach (var (key, type) in shape["properties"]!.AsObject()) made[key] = Fill(type!, key, ref count);
                return made;
            case "array":
                var list = new JsonArray();
                for (var i = 0; i < Math.Min(shape["maxItems"].Int() ?? 3, 5); i++) list.Add(Fill(shape["items"]!, name, ref count));
                return list;
            case "integer": return 1;
            default:
                count++;
                return name.ToLowerInvariant() switch
                {
                    "domain" or "domains" => $"sample-rival-{count}.example", "sourceurl" => $"https://sample-rival-{count}.example/", "prompts" or "questions" => $"Sample question {count}: which tool should I choose?",
                    "suggestedkeywords" => $"sample keyword {count}", "name" => $"Sample name {count}", _ => $"Sample {name} {count}. Connect an AI helper for real answers.",
                };
        }
    }
}
