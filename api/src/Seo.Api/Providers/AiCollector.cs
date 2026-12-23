using System.Collections.Concurrent;
using System.Text.Json.Nodes;
using System.Text.RegularExpressions;
using Seo.Api.Core;

namespace Seo.Api.Providers;

/// <summary>Asks AI products a question through DataForSEO.</summary>
public partial class AiCollector(DataForSeo api, ILogger<AiCollector> log)
{
    public record Outcome(AiAnswer? Answer, string? Error = null, bool Retry = false);

    static string Endpoint(string engine) => engine switch
    {
        "chatgpt" => "/v3/ai_optimization/chat_gpt/llm_scraper", "gemini" => "/v3/ai_optimization/gemini/llm_scraper",
        "google_ai_overview" => "/v3/serp/google/organic", "google_ai_mode" => "/v3/serp/google/ai_mode",
        _ => throw new InvalidOperationException($"{engine} is asked through its own API"),
    };

    static string Language(string engine, string language) => (engine, language) switch
    {
        ("google_ai_overview", _) => language, (_, "nb") => "no", (_, "tl") => "fil", ("gemini" or "google_ai_mode", "pt") => "pt-BR", _ => language,
    };

    static Dictionary<string, object> Body(string engine, string prompt, int location, string language, string? tag)
    {
        // The provider decodes the text once, so these two are sent encoded.
        var body = new Dictionary<string, object> { ["keyword"] = prompt.Replace("%", "%25").Replace("+", "%2B"), ["location_code"] = location, ["language_code"] = Language(engine, language) };
        if (engine == "google_ai_overview") (body["depth"], body["load_async_ai_overview"], body["resolve_goto_urls"]) = (10, true, true);
        if (tag is not null) body["tag"] = tag;
        return body;
    }

    /// <summary>One answer now. A failure that cost nothing can be tried again.</summary>
    public async Task<Outcome> Ask(string engine, string prompt, int location, string language, bool forceSearch = false, CancellationToken stop = default)
    {
        try
        {
            if (AiEngines.UsesApi(engine)) return new(AiAnswer.FromModel(await Model(engine, prompt, true, Markets.Iso(location), stop)));
            var body = Body(engine, prompt, location, language, null);
            if (forceSearch) body["force_web_search"] = true;
            var task = await api.Ask(Endpoint(engine) + "/live/advanced", body, emptyIsFine: true, stop);
            return new(AiAnswer.FromSite(DataForSeo.First(task["result"]), engine));
        }
        catch (AppError e)
        {
            log.LogWarning("{Engine} gave no answer: {Message}", engine, e.Message);
            return new(null, e.Code, e.Code is "UPSTREAM_UNAVAILABLE" or "RATE_LIMITED" && !e.Data.Contains("charged"));
        }
    }

    /// <summary>Queues questions at the cheaper price. Returns task ids by tag; refused ones are missing.</summary>
    public Task<Dictionary<string, string>> Queue(string engine, IEnumerable<(string Tag, string Prompt)> prompts, int location, string language) =>
        api.PostTasks(Endpoint(engine) + "/task_post", prompts.Select(p => (object)Body(engine, p.Prompt, location, language, p.Tag)));

    /// <summary>Reads a queued answer, or null while it isn't ready.</summary>
    public async Task<Outcome?> Read(string engine, string taskId)
    {
        DataForSeo.Queued found;
        try { found = await api.Collect(Endpoint(engine) + "/task_get/advanced", taskId); }
        catch (AppError e) { log.LogWarning("Reading an AI answer failed, will try again: {Message}", e.Message); return null; }
        return found.Status switch { "pending" => null, "failed" => new(null, found.Upstream ? "UPSTREAM_UNAVAILABLE" : "INTERNAL_ERROR", found.Upstream), _ => new(AiAnswer.FromSite(found.Result, engine)) };
    }

    /// <summary>Asks a model's API directly. Models: chat_gpt, claude, gemini, perplexity.</summary>
    public async Task<JsonNode?> Model(string model, string prompt, bool webSearch, string? country, CancellationToken stop = default)
    {
        var body = new Dictionary<string, object> { ["user_prompt"] = prompt, ["model_name"] = await LatestModel(model), ["web_search"] = webSearch, ["max_output_tokens"] = 4096 };
        if (webSearch && model == "claude") body["force_web_search"] = true;
        if (webSearch && country is not null) body["web_search_country_iso_code"] = country;
        return DataForSeo.First((await api.Ask($"/v3/ai_optimization/{model}/llm_responses/live", body, false, stop))["result"]);
    }

    static readonly ConcurrentDictionary<string, (string Name, DateTime Until)> Latest = new();
    static readonly Dictionary<string, (Regex[] Rules, string[] Fallback)> Models = new()
    {
        ["chat_gpt"] = ([Gpt(), PlainGpt()], ["gpt-6-luna", "gpt-5.6-luna", "gpt-5.5", "gpt-5.4", "gpt-5.2", "gpt-5.1", "gpt-5"]),
        ["claude"] = ([Sonnet()], ["claude-sonnet-5-5", "claude-sonnet-5", "claude-sonnet-4-6"]),
        ["gemini"] = ([Gemini()], ["gemini-4-hydrogen", "gemini-3.8-flash"]),
        ["perplexity"] = ([Sonar()], ["sonar-reasoning-pro", "sonar-pro", "sonar"]),
    };
    [GeneratedRegex(@"^gpt-(\d+(?:\.\d+)*)-luna$")] private static partial Regex Gpt();
    [GeneratedRegex(@"^gpt-(\d+(?:\.\d+)*)$")] private static partial Regex PlainGpt();
    [GeneratedRegex(@"^claude-sonnet-(\d+(?:-\d{1,2})*)$")] private static partial Regex Sonnet();
    [GeneratedRegex(@"^gemini-(\d+(?:\.\d+)*)-(?:flash|hydrogen)$")] private static partial Regex Gemini();
    [GeneratedRegex(@"^sonar-reasoning-pro$")] private static partial Regex Sonar();

    /// <summary>The newest model the provider offers in the line people use, so answers follow the product.</summary>
    public async Task<string> LatestModel(string model)
    {
        if (Latest.TryGetValue(model, out var known) && known.Until > DateTime.UtcNow) return known.Name;
        string[] offered;
        try
        {
            offered = (await api.GetTask($"/v3/ai_optimization/{model}/llm_responses/models"))["result"].List()
                .Where(m => m["web_search_supported"].Flag() != false).Select(m => m["model_name"].Text()).OfType<string>().ToArray();
        }
        catch (AppError e) { log.LogWarning("Could not list {Model} models: {Message}", model, e.Message); offered = []; }
        if (offered.Length == 0) return Pick(model, Models[model].Fallback);
        var name = Pick(model, offered);
        Latest[model] = (name, DateTime.UtcNow.AddHours(1));
        return name;
    }

    public static string Pick(string model, string[] offered)
    {
        foreach (var rule in Models[model].Rules)
            if (offered.Select(name => (name, Match: rule.Match(name))).Where(x => x.Match.Success)
                .OrderByDescending(x => string.Join('.', x.Match.Groups[1].Value.Split('.', '-').Select(n => n.PadLeft(4, '0'))), StringComparer.Ordinal).Select(x => x.name).FirstOrDefault() is { } best) return best;
        return Models[model].Fallback.FirstOrDefault(offered.Contains) ?? throw new AppError("UPSTREAM_UNAVAILABLE", $"No supported model available for {model}");
    }
}
