using System.Net;
using System.Net.Http.Json;
using System.Text.Json.Nodes;
using Seo.Api.Providers;

namespace Seo.Api.Integrations;

public class SerpApi(IHttpClientFactory http) : IIntegration
{
    public const int FreeSearches = 250;

    public Integration Info { get; } = new("serpapi", "SerpApi (live Google checks)", "data", 20,
        "Look up where your website stands on Google right now, from a chosen country or city, on a phone or a computer.",
        ["A \"Check live now\" button on the Rankings page"],
        Cost.FreeTier, "Free plan: 250 searches a month, no more than 50 an hour. SerpApi is a separate company that reads Google's results for you.",
        [
            new("Create a free account at SerpApi and confirm your email.", "https://serpapi.com/users/sign_up", "Create an account"),
            new("Open the API key page and copy your private API key.", "https://serpapi.com/manage-api-key", "Open the API key page"),
            new("Paste it here. The app counts every check and stops at your monthly limit."),
        ],
        [
            new("SerpApi:ApiKey", "API key", Placeholder: "The long code from SerpApi"),
            new("SerpApi:MonthlyBudget", "Most checks per month", "text", "250", "Leave empty for 250, the size of the free plan.", false, @"^\d{1,6}$", "A whole number, such as 250."),
        ]) { Rank = 9, Minutes = 3, KeyPage = "https://serpapi.com/manage-api-key" };

    // The account page costs no searches.
    public async Task<Check> Test(Values values, CancellationToken stop)
    {
        if (values["SerpApi:ApiKey"] is not { } key) return Check.Bad("The API key is needed.");
        using var response = await http.CreateClient("serpapi").GetAsync("https://serpapi.com/account.json?api_key=" + Uri.EscapeDataString(key), stop);
        if (response.StatusCode is HttpStatusCode.Unauthorized or HttpStatusCode.Forbidden)
            return Check.Bad("SerpApi did not accept this key.", "Copy it again from the API key page.");
        if (!response.IsSuccessStatusCode) return Check.Bad("SerpApi is not answering properly.", "Try again in a few minutes.");
        JsonNode? answer;
        try { answer = await response.Content.ReadFromJsonAsync<JsonNode>(stop); }
        catch (System.Text.Json.JsonException) { return Check.Bad("SerpApi sent an answer the app could not read.", "Try again in a few minutes."); }
        var left = (answer?["total_searches_left"] ?? answer?["plan_searches_left"]).Number();
        return Check.Good(left is null ? "Connected." : FormattableString.Invariant($"Connected. {left:0} searches left at SerpApi this month."));
    }
}
