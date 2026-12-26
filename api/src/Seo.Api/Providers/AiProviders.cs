using System.Text.Json;
using System.Text.Json.Nodes;
using Seo.Api.Core;

namespace Seo.Api.Providers;

/// <summary>One place a language model can come from, and what its OpenAI-style API accepts.</summary>
/// <param name="Model">The model used when none is typed. Empty: the first one the server lists.</param>
/// <param name="Slow">Runs without a graphics card: it writes about ten words a second, one answer at a time.</param>
/// <param name="SchemaWithTools">Whether a schema for the answer may be sent together with tools.</param>
public record AiProvider(string Id, string Name, string Url, string Model, string KeyUrl, bool SchemaWithTools = false, bool Strict = false, bool Slow = false)
{
    public bool Local => Id is "ollama" or "lmstudio";
    /// <summary>Only here does the person say where the server is.</summary>
    public bool OwnAddress => Local || Id == "other";

    public static readonly AiProvider[] All =
    [
        new("chithii", "Chithii AI", "https://ai.chithii.com/v1", "", "https://ai.chithii.com/keys", Slow: true),
        new("gemini", "Google Gemini", "https://generativelanguage.googleapis.com/v1beta/openai", "gemini-3.5-flash-lite", "https://aistudio.google.com/apikey"),
        new("openrouter", "OpenRouter", "https://openrouter.ai/api/v1", "z-ai/glm-5.3:free", "https://openrouter.ai/settings/keys", SchemaWithTools: true, Strict: true),
        new("groq", "Groq", "https://api.groq.com/openai/v1", "openai/gpt-oss-120b", "https://console.groq.com/keys", Strict: true),
        new("mistral", "Mistral", "https://api.mistral.ai/v1", "mistral-small-latest", "https://console.mistral.ai/api-keys", Strict: true),
        new("ollama", "Ollama", "http://host.docker.internal:11434/v1", "", "https://ollama.com/download"),
        new("lmstudio", "LM Studio", "http://host.docker.internal:1234/v1", "", "https://lmstudio.ai"),
        new("other", "The AI service", "", "", ""),
    ];
}

/// <summary>Which model to ask and how, worked out from configuration each time.</summary>
public record AiSetup(AiProvider Provider, string? Key, string? Model, string Url)
{
    public bool Sample => Key == "sample";
    public bool Configured => Sample || (Provider.OwnAddress ? Url != "" : Key is not null);

    public static AiSetup From(Func<string, string?> read)
    {
        string? Get(string key) => read(key)?.Trim() is { Length: > 0 } value ? value : null;
        // Keys saved before there was a choice mean OpenRouter, and keep the model they had then.
        var (chosen, key, older) = (Get("Ai:Provider"), Get("Ai:ApiKey"), Get("OpenRouter:ApiKey"));
        var before = chosen is null && key is null && older is not null;
        var provider = AiProvider.All.FirstOrDefault(p => p.Id == (before ? "openrouter" : chosen ?? "gemini")) ?? AiProvider.All.First(p => p.Id == "gemini");
        var router = provider.Id == "openrouter";
        if (router) key ??= older;
        var model = Get("Ai:Model") is { } typed && !typed.Equals("default", StringComparison.OrdinalIgnoreCase) ? typed : router && key == older ? Get("OpenRouter:Model") : null;
        var url = (provider.OwnAddress ? Get("Ai:BaseUrl") : router ? Get("OpenRouter:BaseUrl") : null) ?? provider.Url;
        return new(provider, key, model ?? (before ? "~openai/gpt-luna-latest" : provider.Model is { Length: > 0 } usual ? usual : null), url.TrimEnd('/'));
    }
}

/// <summary>Turns whatever a server says when it refuses into a sentence for a person. Each one answers in its own shape.</summary>
public static class AiErrors
{
    /// <summary>The reason inside an error answer: an object, an array of objects, a string, "message" or "detail". Null for a web page or nothing.</summary>
    public static string? Reason(string body)
    {
        JsonNode? node;
        try { node = JsonNode.Parse(body); } catch (JsonException) { return null; }
        if (node is JsonArray list) node = list.FirstOrDefault();
        if (node is not JsonObject answer) return null;
        var error = answer["error"];
        if (error is JsonObject inner) return string.Join(' ', new[] { inner["message"].Text(), inner["status"].Text(), (inner["metadata"] as JsonObject)?["raw"].Text() }.OfType<string>()) is { Length: > 0 } said ? said : "Unknown error";
        return error.Text() ?? answer["message"].Text() ?? answer["detail"].Text() ?? (answer["detail"] as JsonArray)?.ToJsonString() ?? (answer["errors"] as JsonArray)?.ToJsonString();
    }

    public static bool BadKey(int status, string? reason) => status is 401 or 403
        || status == 400 && reason is not null && (reason.Contains("API key", StringComparison.OrdinalIgnoreCase) || reason.Contains("API_KEY", StringComparison.OrdinalIgnoreCase));

    public static AppError Refusal(AiSetup setup, string? model, int status, string? reason, TimeSpan? retry = null)
    {
        var name = setup.Provider.Name;
        // Some services repeat the key in their complaint.
        if (setup.Key is { Length: > 6 } key) reason = reason?.Replace(key, "(your key)");
        var detail = reason is null ? null : string.Join(' ', reason.Split((char[]?)null, StringSplitOptions.RemoveEmptyEntries));
        if (detail?.Length > 200) detail = detail[..200] + "…";
        if (BadKey(status, reason)) return new("AUTH_CONFIG_MISSING", $"{name} did not accept the API key. Copy it again and reconnect the AI helper on the Integrations page.");
        return status switch
        {
            402 => new("INSUFFICIENT_CREDITS", $"The {name} account is out of credit. Add credit there, or choose a free AI helper on the Integrations page."),
            413 => new("RATE_LIMITED", $"This request is too big for your {name} plan. Ask something shorter, or choose another AI helper on the Integrations page."),
            429 => new("RATE_LIMITED", $"The free limit of {name} is used up for now. " + (retry is { TotalSeconds: > 0 } wait
                ? $"Try again in {(wait.TotalMinutes < 2 ? $"{Math.Ceiling(wait.TotalSeconds)} seconds" : wait.TotalHours < 2 ? $"{Math.Ceiling(wait.TotalMinutes)} minutes" : $"{Math.Ceiling(wait.TotalHours)} hours")}."
                : setup.Provider.Id == "gemini" ? "Wait a minute. If it still says this, today's limit is used up; it starts again at midnight Pacific time." : "Wait a minute. If it still says this, today's limit is used up; try again tomorrow.")),
            404 => new("UPSTREAM_UNAVAILABLE", $"{name} does not have the model “{model}” at this address. Type default in the Model box, or another model name."),
            >= 500 => new("UPSTREAM_UNAVAILABLE", $"{name} is having trouble right now. Try again in a moment."),
            _ => new("UPSTREAM_UNAVAILABLE", detail is null ? $"{name} sent something that is not an AI answer. Check the settings of the AI helper." : $"{name} could not answer: {detail}"),
        };
    }
}
