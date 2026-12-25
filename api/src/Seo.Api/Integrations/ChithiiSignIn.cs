using System.Text.RegularExpressions;

namespace Seo.Api.Integrations;

/// <summary>Lets people open SEO Center from their Chithii workspace without a second password. The sign-in is in Auth/ChithiiLogin.cs.</summary>
public partial class ChithiiSignIn : IIntegration
{
    public const string AppId = "Chithii:AppId", Secret = "Chithii:Secret", Address = "Chithii:Address", DefaultAddress = "https://app.chithii.com";

    [GeneratedRegex(@"\Ahttps://[A-Za-z0-9.-]+(:\d{1,5})?\z")] private static partial Regex Origin();

    public Integration Info { get; } = new("chithii", "Chithii", "start", 90,
        "Open SEO Center inside your Chithii workspace, already signed in.",
        ["SEO Center in your Chithii Apps menu", "One sign-in for your team"], Cost.Free, "Part of Chithii.",
        [
            new("In Chithii, open Apps and choose Connect your own software. Name it SEO Center, type this website's address, and choose to open it inside Chithii."),
            new("Copy the app ID and the secret Chithii shows. The secret is shown only once."),
            new("Paste both here and press Connect. Then open SEO Center from the Apps menu in Chithii."),
            new("Everyone allowed to open apps in that Chithii workspace can now sign in here. New people join your team as members and see a website only after you add them to it."),
        ],
        [
            new(AppId, "App ID", "text", Pattern: "^[A-Za-z0-9_-]{8,64}$", PatternHelp: "Copy the app ID from the app's setup page in Chithii."),
            new(Secret, "Secret", Placeholder: "cas_…", Pattern: "^cas_[A-Za-z0-9_-]{20,}$", PatternHelp: "The secret starts with cas_."),
            new(Address, "Your Chithii address", "text", DefaultAddress, "The address you open Chithii on.", false, "^https://[A-Za-z0-9.-]+(:[0-9]{1,5})?/?$", "Only the address, such as https://app.chithii.com.", Default: DefaultAddress),
        ]) { Minutes = 2 };

    // Nothing at Chithii can be asked whether a secret is right: only opening the app from there proves it.
    public Task<Check> Test(Values values, CancellationToken stop) => Task.FromResult(new Check(true,
        "Saved. Open SEO Center from the Apps menu in Chithii to try it.",
        Found: new() { [Address] = (values[Address] ?? DefaultAddress).TrimEnd('/') }));

    public static bool Connected(IConfiguration config) => !string.IsNullOrWhiteSpace(config[AppId]) && !string.IsNullOrWhiteSpace(config[Secret]);

    /// <summary>The one other website that may show SEO Center inside its own page. Null when Chithii is not connected.</summary>
    public static string? MayFrame(IConfiguration config)
    {
        if (!Connected(config)) return null;
        var address = config[Address]?.Trim().TrimEnd('/') is { Length: > 0 } typed ? typed : DefaultAddress;
        // It goes into a response header, so nothing but a plain address gets through, whatever .env says.
        return Origin().IsMatch(address) ? address : null;
    }
}
