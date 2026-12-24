using System.Net.Http.Json;
using System.Text.Json.Nodes;
using Seo.Api.Providers;

namespace Seo.Api.Integrations;

public class GoogleSignIn(IHttpClientFactory http) : IIntegration
{
    public Integration Info { get; } = new("google-signin", "Google Search Console and Analytics", "google", 10,
        "Your real clicks, impressions, positions and visitors, straight from Google.",
        ["Which searches bring people to you", "Free daily rankings for your own website", "Pages that lost or gained clicks", "Visitors and sales from Google Analytics"],
        Cost.Free, "Free. Set up once for everyone; it takes about ten minutes.",
        [
            new("Open Google Cloud and create a project. Any name works.", "https://console.cloud.google.com/projectcreate", "Create a project"),
            new("Turn on the Search Console service: press Enable.", "https://console.cloud.google.com/apis/library/searchconsole.googleapis.com", "Search Console"),
            new("Turn on both Analytics services: press Enable on each.", "https://console.cloud.google.com/apis/library/analyticsdata.googleapis.com", "Analytics data"),
            new("The second Analytics service.", "https://console.cloud.google.com/apis/library/analyticsadmin.googleapis.com", "Analytics admin"),
            new("Fill in the app name and your email, choose External, then press Publish app. Without publishing, Google signs you out every 7 days.", "https://console.cloud.google.com/auth/overview", "Set up the sign-in screen"),
            new("Create a client of type Web application. Under Authorized redirect URIs, add all the addresses shown below.", "https://console.cloud.google.com/auth/clients", "Create the client"),
            new("Copy the Client ID and Client secret into the boxes here."),
            new("Later, when you connect your account, Google may say the app is not verified. It is your own app: choose Advanced, then Continue."),
        ],
        [
            new("Google:ClientId", "Client ID", "text", "123456-abc.apps.googleusercontent.com", Pattern: @"^[\w-]+\.apps\.googleusercontent\.com$", PatternHelp: "A client ID ends with .apps.googleusercontent.com."),
            new("Google:ClientSecret", "Client secret", Placeholder: "GOCSPX-..."),
        ]) { Recommended = true, Rank = 3, Minutes = 10, KeyPage = "https://console.cloud.google.com/auth/clients" };

    // A made-up code: Google checks the client first, so the kind of refusal tells whether the client is right.
    public async Task<Check> Test(Values values, CancellationToken stop)
    {
        using var response = await http.CreateClient("google").PostAsync("https://oauth2.googleapis.com/token", new FormUrlEncodedContent(new Dictionary<string, string>
        {
            ["grant_type"] = "authorization_code", ["code"] = "connection-test", ["redirect_uri"] = "http://localhost/api/gsc/oauth/callback",
            ["client_id"] = values["Google:ClientId"] ?? "", ["client_secret"] = values["Google:ClientSecret"] ?? "",
        }), stop);
        var error = (await response.Content.ReadFromJsonAsync<JsonNode>(stop))?["error"].Text();
        return error switch
        {
            "invalid_client" or "unauthorized_client" => Check.Bad("Google does not know this client ID and secret.", "Copy both again from the client you created. Look for extra spaces."),
            "invalid_grant" or "redirect_uri_mismatch" or "invalid_request" => Check.Good("Google accepted the client. Now connect your Google account under This website."),
            _ => Check.Bad("Google gave an answer we didn't expect.", "Wait a minute and try again. New clients can take a few minutes to start working."),
        };
    }
}
