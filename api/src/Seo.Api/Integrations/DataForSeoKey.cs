using System.Net;
using System.Net.Http.Headers;
using System.Net.Http.Json;
using System.Text;
using System.Text.Json.Nodes;
using Seo.Api.Providers;

namespace Seo.Api.Integrations;

public class DataForSeoKey(IHttpClientFactory http) : IIntegration
{
    public Integration Info { get; } = new("dataforseo", "DataForSEO", "data", 10,
        "Exact search volumes, live Google rankings, competitors' keywords and backlinks for any website.",
        ["Monthly searches, difficulty and cost per click", "Live rankings in any city", "Every backlink of any website", "What people ask ChatGPT and Google AI about you"],
        Cost.Paid, "You pay DataForSEO for what you use. New accounts start with a small free balance.",
        [
            new("Create an account at DataForSEO and confirm your email.", "https://app.dataforseo.com/register", "Open DataForSEO"),
            new("Open API Access. It shows your API login and API password.", "https://app.dataforseo.com/api-access", "Open API Access"),
            new("Copy both into the boxes here. The API password is not the one you sign in with."),
        ],
        [
            new("DataForSeo:Login", "API login", "text", "you@example.com"),
            new("DataForSeo:Password", "API password", Placeholder: "The password from the API Access page"),
        ]);

    public string[] OlderKeys => ["DataForSeo:ApiKey"];

    public async Task<Check> Test(Values values, CancellationToken stop)
    {
        var key = DataForSeo.KeyFrom(k => values[k]);
        if (key is null) return Check.Bad("The login and password are both needed.");
        if (key == "sample") return Check.Good("Showing made-up sample numbers. Connect a real account for your own.");
        using var request = new HttpRequestMessage(HttpMethod.Get, "https://api.dataforseo.com/v3/appendix/user_data");
        request.Headers.Authorization = new AuthenticationHeaderValue("Basic", key.Contains(':') ? Convert.ToBase64String(Encoding.UTF8.GetBytes(key)) : key);
        using var response = await http.CreateClient("dataforseo").SendAsync(request, stop);
        if (response.StatusCode is HttpStatusCode.Unauthorized or HttpStatusCode.Forbidden)
            return Check.Bad("DataForSEO did not accept this login and password.", "Copy both again from the API Access page. The API password is different from your account password.");
        var answer = await response.Content.ReadFromJsonAsync<JsonNode>(stop);
        var balance = DataForSeo.First(DataForSeo.First(answer?["tasks"])?["result"])?["money"]?["balance"].Number();
        if (balance is null) return Check.Bad("DataForSEO answered, but not with your account.", "Check that your email is confirmed at DataForSEO, then try again.");
        return balance <= 0 ? Check.Bad("The login works, but the balance is empty.", "Add money on DataForSEO's billing page.") : Check.Good(FormattableString.Invariant($"Connected. Balance: ${balance:0.00}."));
    }
}
