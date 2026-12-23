using System.Globalization;
using System.Text.Json;
using System.Text.Json.Nodes;
using System.Text.RegularExpressions;
using Seo.Api.Core;

namespace Seo.Api.Providers;

/// <summary>Bing Webmaster refused or failed. The message is a sentence a person can read and never holds the address asked.</summary>
public class BingError(int code, string message) : Exception(message)
{
    public int Code { get; } = code;
}

public record BingSite(string Url, bool Verified);

/// <summary>
/// Bing Webmaster's JSON API. The key travels in the query string, so the "bing" client logs no requests
/// and no failure here carries the address, or an inner exception that might.
/// </summary>
[Service(ServiceLifetime.Singleton)]
public partial class Bing(IHttpClientFactory http)
{
    const string Base = "https://ssl.bing.com/webmaster/api.svc/json/";

    /// <summary>The "d" of the answer.</summary>
    public async Task<JsonNode?> Get(string key, string method, CancellationToken stop, params (string Name, string Value)[] query)
    {
        var url = Base + method + "?" + string.Concat(query.Select(q => $"{q.Name}={Uri.EscapeDataString(q.Value)}&")) + "apikey=" + Uri.EscapeDataString(key);
        try
        {
            using var response = await http.CreateClient("bing").GetAsync(url, stop);
            var text = await response.Content.ReadAsStringAsync(stop);
            JsonObject? body = null;
            try { body = JsonNode.Parse(text) as JsonObject; }
            catch (JsonException) { }
            if (body?["ErrorCode"] is JsonValue value && value.TryGetValue(out int code) && code != 0) throw new BingError(code, Explain(code));
            if (!response.IsSuccessStatusCode) throw new BingError(0, $"Bing answered with an error (HTTP {(int)response.StatusCode}). Try again later.");
            if (body is null || !body.ContainsKey("d")) throw new BingError(0, "Bing sent an answer this app could not read. Try again later.");
            return body["d"];
        }
        catch (Exception e) when (e is HttpRequestException or OperationCanceledException or IOException)
        {
            throw new BingError(0, "Bing did not answer in time. Try again in a few minutes.");
        }
    }

    public static string Explain(int code) => code switch
    {
        3 => "Bing says this key is wrong or was deleted. Make a new one in Bing Webmaster Tools under Settings, API Access.",
        4 or 5 => "Bing is receiving too many questions right now. Try again in a little while.",
        6 => "Bing has blocked this account. Check it in Bing Webmaster Tools.",
        7 or 8 => "Bing did not accept the address that was asked about.",
        14 or 13 => "This site is not verified in your Bing account.",
        _ => $"Bing could not answer (its error {code}). Try again later.",
    };

    public async Task<List<BingSite>> Sites(string key, CancellationToken stop) =>
        await Get(key, "GetUserSites", stop) is JsonArray list
            ? list.OfType<JsonObject>().Select(s => new BingSite(Text(s["Url"]), s["IsVerified"] is JsonValue v && v.TryGetValue(out bool yes) && yes)).Where(s => s.Url != "").ToList()
            : throw new BingError(0, "Bing sent a list of websites this app could not read.");

    /// <summary>The account's entry for a project's website, a verified one first.</summary>
    public static BingSite? Match(IEnumerable<BingSite> sites, string domain) =>
        sites.Where(s => Uri.TryCreate(s.Url, UriKind.Absolute, out var u) && Bare(u.Host) == Bare(domain))
            .OrderByDescending(s => s.Verified).ThenByDescending(s => s.Url.StartsWith("https:")).FirstOrDefault();

    public static string Bare(string host) => host.ToLowerInvariant() is var h && h.StartsWith("www.") ? h[4..] : h;

    public static string Text(JsonNode? node) => node is JsonValue v && v.TryGetValue(out string? s) ? s ?? "" : "";
    public static double Number(JsonNode? node) => node is JsonValue v && v.TryGetValue(out double n) ? n : 0;

    [GeneratedRegex(@"^/Date\((-?\d{1,15})([+-]\d{4})?\)/$")]
    private static partial Regex DateShape();

    /// <summary>The calendar day of Bing's "/Date(ms-0700)/", in the offset it names.</summary>
    public static DateOnly? Day(string? value)
    {
        if (DateShape().Match(value ?? "") is not { Success: true } m) return null;
        var ms = long.Parse(m.Groups[1].Value, CultureInfo.InvariantCulture);
        var offset = m.Groups[2].Success ? int.Parse(m.Groups[2].Value, CultureInfo.InvariantCulture) : 0;
        if (ms is < 0 or > 4_000_000_000_000) return null;
        return DateOnly.FromDateTime(DateTime.UnixEpoch.AddMilliseconds(ms).AddMinutes(offset / 100 * 60 + offset % 100));
    }
}
