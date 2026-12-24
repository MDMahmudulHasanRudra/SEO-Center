using System.Net.Http.Json;
using System.Text.Json.Nodes;
using Seo.Api.Core;

namespace Seo.Api.Providers;

/// <summary>Google's map pictures, fetched here so the key never reaches a browser. The key is `GoogleMaps:ApiKey`.</summary>
public class GoogleMaps(IConfiguration config, IHttpClientFactory http, ILogger<GoogleMaps> log)
{
    const string Api = "https://tile.googleapis.com";
    readonly SemaphoreSlim gate = new(1, 1);
    (string Id, DateTimeOffset Until)? session;

    public string? Key => config["GoogleMaps:ApiKey"] is { Length: > 0 } key ? key.Trim() : null;
    /// <summary>Used without a Google key. Configurable so the free server can be swapped without an update.</summary>
    public string OpenStreetMapTiles => config["OpenStreetMap:TileUrl"] is { Length: > 0 } url ? url : "https://tile.openstreetmap.org/{z}/{x}/{y}.png";
    string RequiredKey => Key ?? throw new AppError("google_maps_not_configured", "Google Maps is not configured.");
    static AppError Failed() => new("UPSTREAM_UNAVAILABLE", "Google Maps is unavailable. Try again shortly.");

    async Task<HttpResponseMessage> Send(HttpRequestMessage request)
    {
        try
        {
            var response = await http.CreateClient("google-maps").SendAsync(request);
            if (response.IsSuccessStatusCode) return response;
            log.LogWarning("Google Maps answered {Status}", (int)response.StatusCode);
            response.Dispose();
        }
        catch (Exception e) when (e is HttpRequestException or TaskCanceledException) { log.LogWarning("Google Maps did not answer: {Type}", e.GetType().Name); }
        throw Failed();
    }

    async Task<string> Session()
    {
        if (session is { } s && s.Until > DateTimeOffset.UtcNow.AddMinutes(5)) return s.Id;
        await gate.WaitAsync();
        try
        {
            if (session is { } other && other.Until > DateTimeOffset.UtcNow.AddMinutes(5)) return other.Id;
            using var response = await Send(new(HttpMethod.Post, $"{Api}/v1/createSession?key={Uri.EscapeDataString(RequiredKey)}") { Content = JsonContent.Create(new { mapType = "roadmap", language = "en-US", region = "US" }) });
            var body = await response.Content.ReadFromJsonAsync<JsonNode>();
            if (body?["session"].Text() is not { } id || !long.TryParse(body["expiry"].Text(), out var until)) throw Failed();
            session = (id, DateTimeOffset.FromUnixTimeSeconds(until));
            return id;
        }
        finally { gate.Release(); }
    }

    public async Task<string> Copyright(double zoom, double north, double south, double east, double west)
    {
        var key = RequiredKey;
        FormattableString url = $"{Api}/tile/v1/viewport?session={Uri.EscapeDataString(await Session())}&key={Uri.EscapeDataString(key)}&zoom={zoom}&north={north}&south={south}&east={east}&west={west}";
        using var response = await Send(new(HttpMethod.Get, FormattableString.Invariant(url)));
        return (await response.Content.ReadFromJsonAsync<JsonNode>())?["copyright"].Text() ?? throw Failed();
    }

    public async Task Tile(HttpContext http, int z, int x, int y)
    {
        var key = RequiredKey;
        using var response = await Send(new(HttpMethod.Get, $"{Api}/v1/2dtiles/{z}/{x}/{y}?session={Uri.EscapeDataString(await Session())}&key={Uri.EscapeDataString(key)}"));
        var type = response.Content.Headers.ContentType?.MediaType;
        if (type is not ("image/png" or "image/jpeg" or "image/webp")) throw Failed();
        http.Response.ContentType = type;
        // Google's terms allow keeping a tile only as long as it says.
        http.Response.Headers.CacheControl = response.Headers.CacheControl is { NoStore: false, MaxAge: { TotalSeconds: > 0 } age } ? $"private, max-age={(int)age.TotalSeconds}" : "private, no-store";
        await response.Content.CopyToAsync(http.Response.Body);
    }
}
