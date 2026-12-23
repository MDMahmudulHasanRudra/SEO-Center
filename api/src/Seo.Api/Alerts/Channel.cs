using System.Net.Http.Json;
using System.Text.Json.Nodes;
using Seo.Api.Core;

namespace Seo.Api.Alerts;

/// <param name="Kind">monitor, audit, search, weekly or test.</param>
public record Alert(string Kind, string Title, string Text, string? Url = null);

/// <summary>A place alerts can be sent. The integration that connects it also sends through it.</summary>
public interface IChannel
{
    string Channel { get; }
    string Label { get; }
    bool Connected { get; }
    /// <param name="email">The person's address; only the email channel uses it.</param>
    Task Send(Alert alert, string? email, CancellationToken stop);
}

/// <summary>A delivery problem in words safe to show and log: never an address that holds a secret.</summary>
public class ChannelError(string message) : Exception(message);

/// <summary>
/// The web client for alert services and the monitor's lookups. Not from IHttpClientFactory, whose logging would write
/// webhook addresses and bot tokens into the log.
/// </summary>
[Service(ServiceLifetime.Singleton)]
public class AlertWeb
{
    HttpClient client = Over(new SocketsHttpHandler { AllowAutoRedirect = false, UseCookies = false, PooledConnectionLifetime = TimeSpan.FromMinutes(2) });
    // The domain registry service refuses a client that gives no name.
    static HttpClient Over(HttpMessageHandler handler) => new(handler) { Timeout = TimeSpan.FromSeconds(20), DefaultRequestHeaders = { { "User-Agent", Providers.DomainFacts.Agent } } };
    /// <summary>Tests put their own network here, so nothing real is ever sent.</summary>
    public HttpMessageHandler Network { set => client = Over(value); }

    public Task<HttpResponseMessage> Get(string url, CancellationToken stop) => client.GetAsync(url, stop);
    public Task<HttpResponseMessage> Post(string url, object body, CancellationToken stop) => client.PostAsJsonAsync(url, body, stop);

    /// <summary>The body as JSON, or null when the service answered with something else.</summary>
    public static async Task<JsonNode?> Json(HttpResponseMessage response, CancellationToken stop)
    {
        try { return JsonNode.Parse(await response.Content.ReadAsStringAsync(stop)); }
        catch (System.Text.Json.JsonException) { return null; }
    }

    public static string Cut(string text, int max) => text.Length <= max ? text : text[..(max - 1)] + "…";
    public static string Plain(Alert a) => $"{a.Title}\n{a.Text}" + (a.Url is null ? "" : $"\n{a.Url}");
}
