using System.Net;
using System.Net.Http.Json;
using System.Text.Json;
using System.Text.Json.Nodes;
using Seo.Api.Core;
using Seo.Api.Crawl;
using Seo.Api.Providers;

namespace Seo.Api.Integrations;

public record SearchHit(string Title, string Url, string Snippet, string? Content);
public record SearchAsk(string Query, int Count = 10, string[]? Include = null, string[]? Exclude = null, string? Freshness = null, bool Content = false);

/// <summary>Web search for the AI assistant, through Tavily or Exa: whichever the person connected.</summary>
public class WebSearch(IHttpClientFactory http) : IIntegration
{
    public Integration Info { get; } = new("web-search", "Web search", "ai", 20,
        "Lets the AI assistant search the web. Pick Tavily (easiest) or Exa.",
        ["The AI assistant can find current pages and sources", "Research competitors and topics without knowing the address"],
        Cost.FreeTier, "Both have a monthly free allowance without a card (Tavily about 1,000 searches). Your search words are sent to the service you pick.",
        [
            new("Tavily: create a free account and copy the API key shown on the first page.", "https://app.tavily.com", "Open Tavily"),
            new("Or Exa: create a free account and copy a key from API Keys.", "https://dashboard.exa.ai/api-keys", "Open Exa"),
            new("Choose the same service here, paste the key, and press Connect."),
        ],
        [
            new("WebSearch:Provider", "Search service", "select", Choices: [new("tavily", "Tavily"), new("exa", "Exa")], Default: "tavily"),
            new("WebSearch:ApiKey", "API key"),
        ]) { Rank = 8, Minutes = 3, KeyPage = "https://app.tavily.com" };

    static readonly Dictionary<string, int> Days = new() { ["last_24_hours"] = 1, ["last_week"] = 7, ["last_month"] = 31, ["last_year"] = 365 };

    public async Task<Check> Test(Values values, CancellationToken stop)
    {
        if (values["WebSearch:ApiKey"] is not { } key) return Check.Bad("Paste the API key first.");
        var exa = values["WebSearch:Provider"] == "exa";
        var name = exa ? "Exa" : "Tavily";
        // Neither request costs a search: Tavily has a usage page; Exa refuses an empty search after checking the key.
        using var request = exa ? new HttpRequestMessage(HttpMethod.Post, "https://api.exa.ai/search") { Content = JsonContent.Create(new { }) } : new HttpRequestMessage(HttpMethod.Get, "https://api.tavily.com/usage");
        if (!Authorize(request, exa, key)) return Check.Bad("That doesn't look like an API key.");
        using var response = await http.CreateClient("web-search").SendAsync(request, stop);
        return (int)response.StatusCode switch
        {
            >= 200 and < 300 => Check.Good($"{name} accepted the key."),
            400 or 422 when exa => Check.Good("Exa accepted the key."),
            401 or 403 => Check.Bad($"{name} did not accept this key.", "Copy it again, and check that the service chosen above matches the key."),
            402 or 432 or 433 => Check.Bad($"The key works, but the {name} allowance is used up.", "It refills next month, or add credit there."),
            429 => Check.Bad($"{name} is busy.", "Try again in a few minutes."),
            var status => Check.Bad($"{name} answered with an error ({status}).", "Try again in a minute."),
        };
    }

    static bool Authorize(HttpRequestMessage request, bool exa, string key) =>
        exa ? request.Headers.TryAddWithoutValidation("x-api-key", key) : request.Headers.TryAddWithoutValidation("Authorization", "Bearer " + key);

    public static async Task<List<SearchHit>> Find(HttpClient client, string? provider, string key, SearchAsk ask, CancellationToken stop)
    {
        var exa = provider == "exa";
        var name = exa ? "Exa" : "Tavily";
        var days = ask.Freshness is { } f && Days.TryGetValue(f, out var d) ? d : (int?)null;
        var body = new JsonObject { ["query"] = ask.Query };
        JsonArray? Domains(string[]? list) => list is { Length: > 0 } ? new(list.Select(x => (JsonNode?)x).ToArray()) : null;
        if (exa)
        {
            body["numResults"] = ask.Count; body["type"] = "auto";
            body["contents"] = ask.Content ? new JsonObject { ["highlights"] = true, ["text"] = new JsonObject { ["maxCharacters"] = 3000 } } : new JsonObject { ["highlights"] = true };
            if (Domains(ask.Include) is { } only) body["includeDomains"] = only;
            if (Domains(ask.Exclude) is { } not) body["excludeDomains"] = not;
            if (days is { } back) body["startPublishedDate"] = DateTime.UtcNow.AddDays(-back).ToString("yyyy-MM-dd'T'00:00:00'Z'", System.Globalization.CultureInfo.InvariantCulture);
        }
        else
        {
            body["max_results"] = ask.Count; body["search_depth"] = "basic";
            if (ask.Content) body["include_raw_content"] = "markdown";
            if (Domains(ask.Include) is { } only) body["include_domains"] = only;
            if (Domains(ask.Exclude) is { } not) body["exclude_domains"] = not;
            if (days is { } back) body["time_range"] = back switch { 1 => "day", 7 => "week", 31 => "month", _ => "year" };
        }
        using var request = new HttpRequestMessage(HttpMethod.Post, exa ? "https://api.exa.ai/search" : "https://api.tavily.com/search") { Content = JsonContent.Create(body) };
        if (!Authorize(request, exa, key)) throw AppError.Invalid("The web search key is not valid. Replace it on the Integrations page.");
        using var limit = CancellationTokenSource.CreateLinkedTokenSource(stop);
        limit.CancelAfter(TimeSpan.FromSeconds(45));
        try
        {
            using var response = await client.SendAsync(request, HttpCompletionOption.ResponseHeadersRead, limit.Token);
            if (!response.IsSuccessStatusCode)
                throw (int)response.StatusCode switch
                {
                    401 or 403 => AppError.Invalid($"{name} refused the web search key. Replace it on the Integrations page."),
                    402 or 432 or 433 => AppError.Invalid($"The {name} search allowance is used up. It refills next month."),
                    429 => new AppError("RATE_LIMITED", "Web search is busy right now. Retry in a few seconds."),
                    _ => new AppError("UPSTREAM_UNAVAILABLE", $"{name} search failed. Try again later."),
                };
            var found = JsonNode.Parse(await PublicWeb.Bytes(response, 4_000_000, stop: limit.Token) ?? []);
            return found?["results"].List().Select(r =>
            {
                var snippet = exa ? string.Join("\n…\n", r?["highlights"].List().Select(h => h.Text()).OfType<string>() ?? []) : r?["content"].Text();
                return new SearchHit(r?["title"].Text() ?? "", r?["url"].Text() ?? "", snippet ?? "", r?[exa ? "text" : "raw_content"].Text());
            }).Where(h => h.Url != "").Take(ask.Count).ToList() ?? [];
        }
        catch (JsonException) { throw new AppError("UPSTREAM_UNAVAILABLE", $"{name} sent an answer that could not be read."); }
        catch (OperationCanceledException) when (!stop.IsCancellationRequested) { throw new AppError("RATE_LIMITED", "Web search took too long. Retry."); }
        catch (HttpRequestException) { throw new AppError("UPSTREAM_UNAVAILABLE", $"{name} could not be reached. Try again later."); }
    }
}
