using System.Net;
using System.Net.Http.Json;

namespace Seo.Api.Integrations;

public class GoogleMapsKey(IHttpClientFactory http) : IIntegration
{
    public Integration Info { get; } = new("google-maps", "Google map pictures", "advanced", 10,
        "Optional. Maps already work with free OpenStreetMap; this draws them with Google's instead.",
        ["Google's map design on the Local SEO ranking maps"],
        Cost.FreeTier, "Google includes a monthly free allowance of map tiles, then charges. Google asks for a billing card even for the free allowance.",
        [
            new("Open Google Cloud and create a project, or pick the one you already have.", "https://console.cloud.google.com/projectcreate", "Create a project"),
            new("Add a billing account to the project. Google requires a card.", "https://console.cloud.google.com/billing", "Billing"),
            new("Turn on the Map Tiles API: press Enable.", "https://console.cloud.google.com/apis/library/tile.googleapis.com", "Map Tiles API"),
            new("Create an API key, restrict it to the Map Tiles API, and paste it here.", "https://console.cloud.google.com/apis/credentials", "Credentials"),
        ],
        [new("GoogleMaps:ApiKey", "API key", Placeholder: "AIza...")]);

    // Starting a tile session is how Google checks a key, and sessions are not billed.
    public async Task<Check> Test(Values values, CancellationToken stop)
    {
        if (values["GoogleMaps:ApiKey"] is not { } key) return Check.Bad("Paste the API key first.");
        using var response = await http.CreateClient("google-maps").PostAsJsonAsync($"https://tile.googleapis.com/v1/createSession?key={Uri.EscapeDataString(key)}", new { mapType = "roadmap", language = "en-US", region = "US" }, stop);
        return response.StatusCode switch
        {
            HttpStatusCode.OK => Check.Good("Google accepted the key. Maps now use Google."),
            HttpStatusCode.BadRequest or HttpStatusCode.Unauthorized or HttpStatusCode.Forbidden => Check.Bad("Google did not accept this key.", "Check that the Map Tiles API is enabled, billing is set up, and the key is not restricted to something else."),
            _ => Check.Bad($"Google answered with an error ({(int)response.StatusCode}).", "Try again in a minute."),
        };
    }
}
