using System.Net;
using System.Net.Http.Headers;
using System.Text.Json.Nodes;

namespace Seo.Api.Integrations;

public class OpenPageRank(IHttpClientFactory http) : IIntegration
{
    public const string Base = "https://openpagerank.keywordseverywhere.com/v1/";

    public Integration Info { get; } = new("openpagerank", "Open PageRank", "data", 40,
        "A free 0 to 10 score for how well linked-to any website is, with its history.",
        ["A link score and its history for your site and competitors", "How many other websites link to a site"],
        Cost.Free, "Free for 30,000 website lookups a month. A free key works from one internet address only.",
        [
            new("Sign in to Keywords Everywhere (the company that now runs Open PageRank), or create a free account.", "https://openpagerank.keywordseverywhere.com/dashboard", "Open the dashboard"),
            new("On your account page, put the public IPv4 address of the computer that runs this app in the IPv4 address box. Searching the web for \"what is my IP\" on that computer shows it."),
            new("On the Open Page Rank tab, create a key and copy it."),
            new("Paste it here and press Connect. A free key only works from that one address. If your internet address changes, update it on the account page (allowed once a week)."),
        ],
        [new("OpenPageRank:ApiKey", "API key", Placeholder: "opr_live_…", Pattern: "^opr_[A-Za-z0-9_-]{8,}$", PatternHelp: "An Open PageRank key starts with opr_. Keys from the old DomCop service no longer work.")]) { Rank = 4, Minutes = 5, KeyPage = "https://openpagerank.keywordseverywhere.com/dashboard" };

    public async Task<Check> Test(Values values, CancellationToken stop)
    {
        var client = http.CreateClient("domainfacts");
        using var request = Request(HttpMethod.Get, "usage", values["OpenPageRank:ApiKey"]!);
        using var response = await client.SendAsync(request, stop);
        if (!response.IsSuccessStatusCode) { var (message, fix) = await Refusal(client, response, stop); return Check.Bad(message, fix); }
        var left = JsonNode.Parse(await response.Content.ReadAsStringAsync(stop))?["domains_remaining"];
        return left is null ? Check.Bad("Open PageRank answered, but not with your account.", "Try again in a minute.")
            : Check.Good($"Connected. {left} website lookups left this month.");
    }

    public static HttpRequestMessage Request(HttpMethod method, string path, string key)
    {
        var request = new HttpRequestMessage(method, Base + path);
        request.Headers.Authorization = new AuthenticationHeaderValue("Bearer", key);
        request.Headers.TryAddWithoutValidation("User-Agent", Providers.DomainFacts.Agent);
        return request;
    }

    /// <summary>Why the service said no, as a sentence and what to do about it.</summary>
    public static async Task<(string Message, string Fix)> Refusal(HttpClient client, HttpResponseMessage response, CancellationToken stop)
    {
        var body = await response.Content.ReadAsStringAsync(stop);
        if (response.StatusCode == HttpStatusCode.Forbidden && body.Contains("address_error"))
        {
            var ip = await PublicIp(client, stop);
            return ("Open PageRank only accepts a free key from one internet address, and this app is calling from a different one.",
                $"On your Keywords Everywhere account page, set the IPv4 address to {ip ?? "this computer's current public address (search the web for \"what is my IP\")"}. It can be changed once a week. Then try again.");
        }
        return response.StatusCode switch
        {
            HttpStatusCode.Unauthorized or HttpStatusCode.Forbidden => ("Open PageRank did not accept this key.", "Create a new key on the Open Page Rank tab of your account and paste it again."),
            HttpStatusCode.TooManyRequests when body.Contains("quota_error") => ("This month's free Open PageRank lookups are used up.", "They start again next month."),
            HttpStatusCode.TooManyRequests => ("Open PageRank is asking us to slow down.", "Wait a minute, then try again."),
            _ => ("Open PageRank is not answering properly right now.", "Try again later."),
        };
    }

    /// <summary>Asked over IPv4 on purpose: that is the address the free key is tied to. Null when it can't be told.</summary>
    static async Task<string?> PublicIp(HttpClient client, CancellationToken stop)
    {
        try
        {
            using var limit = CancellationTokenSource.CreateLinkedTokenSource(stop);
            limit.CancelAfter(TimeSpan.FromSeconds(5));
            var text = await client.GetStringAsync("https://1.1.1.1/cdn-cgi/trace", limit.Token);
            var line = text.Split('\n').FirstOrDefault(l => l.StartsWith("ip="))?[3..].Trim();
            return IPAddress.TryParse(line, out var address) && address.AddressFamily == System.Net.Sockets.AddressFamily.InterNetwork ? address.ToString() : null;
        }
        catch (Exception e) when (e is HttpRequestException or OperationCanceledException) { return null; }
    }
}
