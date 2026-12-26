using System.ComponentModel.DataAnnotations;
using System.Globalization;
using System.Text.Json;
using System.Text.Json.Nodes;
using Seo.Api.Core;
using Seo.Api.Crawl;
using Seo.Api.Providers;

namespace Seo.Api.Features;

public record FoundPlace(string Name, string Address, double Latitude, double Longitude, string? Phone, string? Website, string? Hours, string MapUrl);
public record NearbyBusiness(string Name, string? Address, string? Phone, string? Website, string? Hours, int Meters, string MapUrl);
public record PlacesFound(List<FoundPlace> Places);
public record NearbyFound(List<NearbyBusiness> Businesses);

/// <summary>
/// Local SEO with no paid data: places by name (Nominatim) and businesses of one type around a point (Overpass),
/// both from OpenStreetMap. It is a list of who is there, never a ranking.
/// </summary>
public class NearbyBusinesses(IHttpClientFactory http, IConfiguration config, Cache cache)
{
    public const string Agent = "SeoCenter/1.0";
    public static readonly Dictionary<string, string> Types = new()
    {
        ["restaurant"] = "amenity=restaurant", ["cafe"] = "amenity=cafe", ["fast_food"] = "amenity=fast_food", ["bar"] = "amenity~^(bar|pub)$", ["bakery"] = "shop=bakery",
        ["dentist"] = "amenity=dentist", ["doctor"] = "amenity~^(doctors|clinic)$", ["pharmacy"] = "amenity=pharmacy", ["vet"] = "amenity=veterinary",
        ["hairdresser"] = "shop=hairdresser", ["beauty"] = "shop=beauty", ["gym"] = "leisure=fitness_centre", ["hotel"] = "tourism~^(hotel|guest_house)$",
        ["supermarket"] = "shop~^(supermarket|convenience)$", ["clothes"] = "shop=clothes", ["florist"] = "shop=florist", ["car_repair"] = "shop=car_repair",
        ["estate_agent"] = "office=estate_agent", ["lawyer"] = "office=lawyer", ["accountant"] = "office=accountant", ["plumber"] = "craft=plumber", ["electrician"] = "craft=electrician",
    };

    public record SearchInput([Required, MaxLength(150)] string Query);
    public record AroundInput([Range(-90, 90)] double Latitude, [Range(-180, 180)] double Longitude, [Required] string Type, [Range(100, 5000)] int Meters);

    // The free servers ask for one request at a time, and Nominatim for at most one a second from the whole app.
    static readonly SemaphoreSlim names = new(1, 1), areas = new(1, 1);
    static DateTime lastName;

    [Rpc("nearby/findPlaces")]
    public async Task<object> Find(SearchInput input)
    {
        var query = input.Query.Trim();
        try
        {
            var found = await cache.GetOrSet(Cache.Public("osm-places", query.ToLowerInvariant()), TimeSpan.FromDays(7), async () =>
            {
                return new PlacesFound(ReadPlaces(await Name("limit=5&addressdetails=1&extratags=1", query)));
            });
            return new { Ok = true, Message = (string?)null, found.Places };
        }
        catch (AppError e) { return new { Ok = false, Message = (string?)e.Message, Places = new List<FoundPlace>() }; }
    }

    /// <summary>A name looked up on Nominatim. The one door to it, so the whole app keeps to one request a second.</summary>
    public async Task<JsonNode> Name(string parameters, string query)
    {
        await names.WaitAsync();
        try
        {
            var wait = lastName.AddSeconds(1.1) - DateTime.UtcNow;
            if (wait > TimeSpan.Zero) await Task.Delay(wait);
            var url = (config["OpenStreetMap:NominatimUrl"] ?? "https://nominatim.openstreetmap.org/search") + $"?format=jsonv2&{parameters}&q=" + Uri.EscapeDataString(query);
            try { return await Get(new(HttpMethod.Get, url)); }
            finally { lastName = DateTime.UtcNow; }
        }
        finally { names.Release(); }
    }

    [Rpc("nearby/listNearby")]
    public async Task<object> Around(AroundInput input)
    {
        if (!Types.TryGetValue(input.Type, out var tag)) throw AppError.Invalid("Choose a kind of business from the list.");
        try
        {
            var query = Query(tag, input.Latitude, input.Longitude, input.Meters);
            var found = await cache.GetOrSet(Cache.Public("osm-nearby", query), TimeSpan.FromDays(1), async () =>
            {
                await areas.WaitAsync();
                try
                {
                    var request = new HttpRequestMessage(HttpMethod.Post, config["OpenStreetMap:OverpassUrl"] ?? "https://overpass-api.de/api/interpreter") { Content = new FormUrlEncodedContent([new("data", query)]) };
                    return new NearbyFound(ReadNearby(await Get(request), input.Latitude, input.Longitude));
                }
                finally { areas.Release(); }
            });
            return new { Ok = true, Message = (string?)null, found.Businesses };
        }
        catch (AppError e) { return new { Ok = false, Message = (string?)e.Message, Businesses = new List<NearbyBusiness>() }; }
    }

    async Task<JsonNode> Get(HttpRequestMessage request)
    {
        using var _ = request;
        request.Headers.TryAddWithoutValidation("User-Agent", Agent);
        using var limit = new CancellationTokenSource(TimeSpan.FromSeconds(30));
        try
        {
            using var response = await http.CreateClient("openstreetmap").SendAsync(request, HttpCompletionOption.ResponseHeadersRead, limit.Token);
            if (response.IsSuccessStatusCode && JsonNode.Parse(await PublicWeb.Bytes(response, 6_000_000, stop: limit.Token) ?? []) is { } body) return body;
            throw new AppError("UPSTREAM_UNAVAILABLE", (int)response.StatusCode == 429 ? "The free OpenStreetMap server is busy. Wait a minute and try again." : "OpenStreetMap did not answer properly. Try again in a minute.");
        }
        catch (Exception e) when (e is HttpRequestException or OperationCanceledException or JsonException or IOException) { throw new AppError("UPSTREAM_UNAVAILABLE", "OpenStreetMap could not be reached. Try again in a minute."); }
    }

    public static string Query(string tag, double latitude, double longitude, int meters)
    {
        var regex = tag.Contains('~');
        var parts = tag.Split(regex ? '~' : '=', 2);
        return FormattableString.Invariant($"[out:json][timeout:25];nwr[\"{parts[0]}\"{(regex ? "~" : "=")}\"{parts[1]}\"][\"name\"](around:{meters},{latitude:0.#####},{longitude:0.#####});out center tags 200;");
    }

    static string? Value(JsonNode? tags, params string[] keys) => keys.Select(k => tags?[k].Text()?.Trim()).FirstOrDefault(v => v is { Length: > 0 });
    // Anyone can edit the map: only web addresses become links.
    static string? Website(JsonNode? tags) => Value(tags, "website", "contact:website", "url") is { } w && Uri.TryCreate(w.Contains("://") ? w : "https://" + w, UriKind.Absolute, out var u) && u.Scheme is "http" or "https" ? u.AbsoluteUri : null;
    static string MapUrl(string? type, JsonNode? id) => type is "node" or "way" or "relation" && id is JsonValue v && v.ToString() is var n && n.All(char.IsAsciiDigit) ? $"https://www.openstreetmap.org/{type}/{n}" : "https://www.openstreetmap.org";

    public static List<FoundPlace> ReadPlaces(JsonNode body) => (body as JsonArray)?.Select(p =>
    {
        if (!double.TryParse(p?["lat"].Text(), CultureInfo.InvariantCulture, out var lat) || !double.TryParse(p?["lon"].Text(), CultureInfo.InvariantCulture, out var lon)) return null;
        var full = p["display_name"].Text() ?? "";
        var extra = p["extratags"];
        return new FoundPlace(Value(p, "name") ?? full.Split(',')[0], full, lat, lon, Value(extra, "phone", "contact:phone"), Website(extra), Value(extra, "opening_hours"), MapUrl(p["osm_type"].Text(), p["osm_id"]));
    }).OfType<FoundPlace>().ToList() ?? [];

    public static List<NearbyBusiness> ReadNearby(JsonNode body, double latitude, double longitude) => body["elements"].List().Select(e =>
    {
        var tags = e?["tags"];
        var at = e?["center"] ?? e;
        if (Value(tags, "name") is not { } name || at?["lat"].Number() is not { } lat || at["lon"].Number() is not { } lon) return null;
        var street = string.Join(" ", new[] { Value(tags, "addr:housenumber"), Value(tags, "addr:street") }.OfType<string>());
        var address = string.Join(", ", new[] { street, Value(tags, "addr:city"), Value(tags, "addr:postcode") }.Where(x => !string.IsNullOrEmpty(x)));
        // Flat-earth distance is exact enough within a few kilometres.
        var meters = 111_320 * Math.Sqrt(Math.Pow(lat - latitude, 2) + Math.Pow((lon - longitude) * Math.Cos(latitude * Math.PI / 180), 2));
        return new NearbyBusiness(name, address == "" ? null : address, Value(tags, "phone", "contact:phone"), Website(tags), Value(tags, "opening_hours"), (int)Math.Round(meters), MapUrl(e!["type"].Text(), e["id"]));
    }).OfType<NearbyBusiness>().OrderBy(b => b.Meters).ToList();
}
