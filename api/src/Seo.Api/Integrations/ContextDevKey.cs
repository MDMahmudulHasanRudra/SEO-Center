using System.Net;
using System.Net.Http.Headers;

namespace Seo.Api.Integrations;

public class ContextDevKey(IHttpClientFactory http) : IIntegration
{
    public Integration Info { get; } = new("context-dev", "context.dev", "advanced", 20,
        "Optional. The AI assistant already reads web pages by itself; this adds news, company and people research, screenshots and harder-to-reach pages.",
        ["News, company and people research in the AI assistant", "Screenshots and ready-made readers for review and social sites", "A second way to search the web"],
        Cost.FreeTier, "context.dev has a free plan with limited credits; after that you pay them. Pages and search words you ask for are sent to them.",
        [
            new("Create an account at context.dev.", "https://context.dev", "Open context.dev"),
            new("Copy your API key from their dashboard and paste it here."),
        ],
        [new("ContextDev:ApiKey", "API key")]);

    // The usage page costs no credits.
    public async Task<Check> Test(Values values, CancellationToken stop)
    {
        if (values["ContextDev:ApiKey"] is not { } key) return Check.Bad("Paste the API key first.");
        using var request = new HttpRequestMessage(HttpMethod.Get, "https://api.context.dev/v1/org/usage");
        if (!request.Headers.TryAddWithoutValidation("Authorization", "Bearer " + key)) return Check.Bad("That doesn't look like an API key.");
        using var response = await http.CreateClient("context-dev").SendAsync(request, stop);
        return response.StatusCode switch
        {
            HttpStatusCode.OK or HttpStatusCode.Forbidden => Check.Good("context.dev accepted the key."),
            HttpStatusCode.PaymentRequired => Check.Bad("The key works, but your context.dev credits are used up.", "Wait for the monthly refill or add credits at context.dev."),
            HttpStatusCode.Unauthorized => Check.Bad("context.dev did not accept this key.", "Copy it again from their dashboard."),
            HttpStatusCode.TooManyRequests => Check.Bad("context.dev is busy.", "Try again in a minute."),
            _ => Check.Bad($"context.dev answered with an error ({(int)response.StatusCode}).", "Try again in a minute."),
        };
    }
}
