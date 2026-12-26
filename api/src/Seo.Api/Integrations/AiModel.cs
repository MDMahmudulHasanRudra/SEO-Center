using System.Text.Json;
using System.Text.Json.Nodes;
using Seo.Api.Crawl;
using Seo.Api.Providers;

namespace Seo.Api.Integrations;

public class AiModel(IHttpClientFactory http, PublicWeb web) : IIntegration
{
    public Integration Info { get; } = new("ai", "AI helper", "ai", 10,
        "Writes answers in the chat, researches your website and suggests what to track. Choose who provides it; Google Gemini has a free plan.",
        ["Chat that looks things up in your own data", "Website research and prompt ideas for AI visibility", "A suggested next question"],
        Cost.FreeTier, "Free plans have daily limits, and one check of this connection uses one small request. Google may use text sent on its free plan to improve its products, and people may read it, so send nothing private. In the EEA, Switzerland and the UK Google requires its paid plan.",
        [
            new("Choose a provider. To start free, keep Google Gemini."),
            new("Chithii AI: our own server, for people who have an account there. Create a key and copy it.", "https://ai.chithii.com/keys", "Get a Chithii AI key"),
            new("Gemini: sign in with Google, press Create API key and copy it.", "https://aistudio.google.com/apikey", "Get a Gemini key"),
            new("Or OpenRouter: create a key. Its free models are used unless you type another.", "https://openrouter.ai/settings/keys", "Get an OpenRouter key"),
            new("Or Groq: create a key.", "https://console.groq.com/keys", "Get a Groq key"),
            new("Or Mistral: choose the free plan, then create a key.", "https://console.mistral.ai/api-keys", "Get a Mistral key"),
            new("Or keep everything on your computer: install Ollama, download a model that can use tools, and leave the key empty.", "https://ollama.com/download", "Get Ollama", OnServer: true),
            new("Paste the key here and press Connect."),
        ],
        [
            new("Ai:Provider", "Provider", "select", Default: "gemini", Choices:
            [
                new("gemini", "Google Gemini (free plan)"), new("openrouter", "OpenRouter (free models)"), new("groq", "Groq (free plan)"), new("mistral", "Mistral (free plan)"), new("chithii", "Chithii AI (our own server)"),
                new("ollama", "Ollama on this computer", OnServer: true), new("lmstudio", "LM Studio on this computer", OnServer: true), new("other", "Other (OpenAI-compatible)"),
            ]),
            new("Ai:ApiKey", "API key", Required: false, Help: "Not needed for AI on this computer. After changing the provider, paste that provider's key."),
            new("Ai:Model", "Model (optional)", "text", "default", "Leave empty for the usual model. Type default to go back to it.", false),
            new("Ai:BaseUrl", "Server address", "text", "https://ai.example.com/v1", "Only needed for Other. Leave it empty for every other provider.", false,
                @"^https?://\S+$", "The address starts with http:// or https://."),
        ]) { Recommended = true, Rank = 1, Minutes = 2, KeyPage = "https://aistudio.google.com/apikey" };

    public string[] OlderKeys => ["OpenRouter:ApiKey", "OpenRouter:Model", "OpenRouter:BaseUrl"];

    public async Task<Check> Test(Values values, CancellationToken stop)
    {
        var setup = AiSetup.From(k => values[k]);
        var (provider, name) = (setup.Provider, setup.Provider.Name);
        if (setup.Sample) return Check.Good("Showing made-up sample answers. Connect a real provider for your own.");
        if (provider.Id == "other")
        {
            if (!Uri.TryCreate(setup.Url, UriKind.Absolute, out var address)) return Check.Bad("Type the server address of the AI service.", "It usually ends with /v1.");
            if (!web.AllowsPrivate && (address.Scheme != "https" || !(await System.Net.Dns.GetHostAddressesAsync(address.Host, stop)).All(PublicWeb.IsPublic)))
                return Check.Bad("This address must start with https:// and be on the internet.", "For AI on your own computer, choose Ollama or LM Studio.");
        }
        else if (!provider.Local && setup.Key is null) return Check.Bad($"Paste your {name} API key.", $"Create one at {provider.KeyUrl}.");
        if (LooksLike(setup.Key) is { } other && other != provider.Id && !provider.OwnAddress)
            return Check.Bad($"This looks like a key from {AiProvider.All.First(p => p.Id == other).Name}.", "Choose that provider above, or paste the key of the one you chose.");
        try
        {
            // Listing models costs nothing: used where a request could cost money, be slow to start or have to queue.
            var free = setup.Model is { } m && (m.EndsWith(":free") || m == "openrouter/free");
            if (provider.OwnAddress || provider.Slow || provider.Id == "openrouter" && !free)
            {
                var (status, body) = await Ask(setup, provider.Id == "openrouter" ? "/key" : "/models", null, stop);
                if (status != 200) return Failed(setup, status, body);
                var answer = Parse(body) as JsonObject;
                if (provider.Id == "openrouter") return answer?["data"] is JsonObject ? Check.Good($"Connected to {name}.") : Failed(setup, 200, body);
                if (answer?["data"] is not JsonArray list) return Check.Bad($"Something answered, but not like {name}.", "Check the server address. It usually ends with /v1.");
                var models = list.Select(x => x?["id"].Text()).OfType<string>().ToList();
                if (models.Count == 0) return Check.Bad($"{name} has no model yet.", "Download a model in it, then test again.");
                if (setup.Model is { } wanted && !models.Contains(wanted) && !models.Contains(wanted + ":latest")) return Check.Bad($"{name} does not have the model “{wanted}”.", $"It has: {string.Join(", ", models.Take(8))}.");
                return Check.Good($"Connected to {name}. Model: {setup.Model ?? models[0]}.");
            }
            var request = new JsonObject
            {
                ["model"] = setup.Model, [provider.Id == "groq" ? "max_completion_tokens" : "max_tokens"] = 512, ["messages"] = new JsonArray(OpenRouter.Said("user", "Call the ping tool.")),
                ["tools"] = OpenRouter.Describe([new ModelTool("ping", "Answers pong.", new() { ["type"] = "object", ["properties"] = new JsonObject() }, (_, _) => Task.FromResult<object?>("pong"))]),
            };
            var (code, said) = await Ask(setup, "/chat/completions", request, stop);
            // The key is fine when only the limit is in the way, so it is saved.
            if (code == 429) return Check.Good($"Connected. {AiErrors.Refusal(setup, setup.Model, code, AiErrors.Reason(said)).Message}");
            if (code != 200 || (Parse(said) as JsonObject)?["choices"].List().FirstOrDefault()?["message"] is not { } message) return Failed(setup, code, said);
            return Check.Good(message["tool_calls"].List().Any() ? $"Connected. {name} answers and can use tools." : $"Connected. {name} answers, but did not use a tool when asked, so the chat may not be able to look things up.");
        }
        catch (HttpRequestException) when (provider.Local)
        {
            return Check.Bad($"{name} is not answering.", "Start it on this computer. If SEO Center runs without Docker, use localhost in the server address instead of host.docker.internal.");
        }
    }

    static string? LooksLike(string? key) => key switch { null => null, _ when key.StartsWith("rudra_") => "chithii", _ when key.StartsWith("gsk_") => "groq", _ when key.StartsWith("sk-or-") => "openrouter", _ when key.StartsWith("AIza") => "gemini", _ => null };
    static JsonNode? Parse(string text) { try { return JsonNode.Parse(text); } catch (JsonException) { return null; } }

    static Check Failed(AiSetup setup, int status, string body)
    {
        var reason = AiErrors.Reason(body);
        return Check.Bad(AiErrors.Refusal(setup, setup.Model, status, reason).Message, AiErrors.BadKey(status, reason) ? $"Create or copy the key at {setup.Provider.KeyUrl}." : null);
    }

    async Task<(int, string)> Ask(AiSetup setup, string path, JsonObject? body, CancellationToken stop)
    {
        using var request = new HttpRequestMessage(body is null ? HttpMethod.Get : HttpMethod.Post, setup.Url + path);
        if (setup.Provider.Id == "other") request.Options.Set(PublicWeb.OnlyPublic, true);
        if (body is not null) request.Content = JsonContent.Create(body);
        if (setup.Key is { } key && !setup.Provider.Local) request.Headers.TryAddWithoutValidation("Authorization", "Bearer " + key);
        using var response = await http.CreateClient("openrouter").SendAsync(request, stop);
        return ((int)response.StatusCode, await response.Content.ReadAsStringAsync(stop));
    }
}
