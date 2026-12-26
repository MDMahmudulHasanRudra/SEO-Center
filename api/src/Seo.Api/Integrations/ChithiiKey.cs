using System.Security.Cryptography;
using System.Text.RegularExpressions;
using Seo.Api.Crawl;

namespace Seo.Api.Integrations;

/// <summary>The team's Chithii account: interested leads go there, and won or lost comes back.</summary>
public partial class ChithiiKey(PublicWeb web, IConfiguration config) : IIntegration
{
    public const string Default = "https://chithii.com";
    const string Address = @"^(https://[^\s/?#@]+|http://(localhost|127\.0\.0\.1)(:\d+)?)/?$";

    public static string Base(string? typed) => (typed is { Length: > 0 } ? typed : Default).TrimEnd('/');

    [GeneratedRegex(@"(?:/c/|data-key=[""'])?([A-Za-z0-9_-]{4,100})[""']?/?$")] private static partial Regex ChatShape();
    /// <summary>The key of the website chat, from a key or a whole chat link. Null when it is neither.</summary>
    public static string? ChatKey(string? typed) => typed is null ? null : ChatShape().Match(typed.Trim().Split('?')[0]) is { Success: true } m && (m.Index == 0 || typed.Contains("/c/")) ? m.Groups[1].Value : null;

    // Built each time it is read, so the steps show this team's own webhook address and chat code.
    public Integration Info
    {
        get
        {
            var hook = config["Chithii:HookKey"] is { Length: > 0 } key ? HookAddress(key) : null;
            var chat = ChatKey(config["Chithii:ChatKey"]);
            return new("chithii", "Chithii", "customers", 20, "Interested people move to your Chithii inbox, and you see there who became a customer.",
                ["Interested leads appear in Chithii with a summary", "Won and lost come back by themselves", "A chat link for people who want to talk"], Cost.Free, "Uses your Chithii account.",
                [
                    new("In Chithii, make an API key that may add leads (leads:write), then paste it here and save.", Default, "Open Chithii"),
                    new(hook is null ? "After saving, this card shows your webhook address. Add it in Chithii, then paste the webhook's secret here."
                        : $"In Chithii, add a webhook for \"lead stage changed\" with this address: {hook} Then paste its secret here."),
                    new("To have interested people chat with you, paste your chat link or website chat key from Chithii. The chat's own link must be switched on there."),
                    new(chat is null ? "Chithii's chat can sit on your own website too: once the chat key is saved, the code to paste appears here."
                        : $"For a chat on your own website, paste this before </body> on every page: <script src=\"{Base(config["Chithii:Url"])}/api/webchat/widget.js\" data-key=\"{chat}\" async></script>"),
                ],
                [
                    new("Chithii:Url", "Chithii address", "text", Default, Required: false, Pattern: Address, PatternHelp: "An address such as https://chithii.com, with nothing after it.", Default: Default),
                    new("Chithii:ApiKey", "API key", Placeholder: "ga_…", Pattern: @"^ga_[A-Za-z0-9_-]{8,200}$", PatternHelp: "A Chithii API key starts with ga_."),
                    new("Chithii:ChatKey", "Chat link or chat key", "text", "https://chithii.com/c/…", Required: false),
                    new("Chithii:WebhookSecret", "Webhook secret", Required: false, Help: "Without it, won and lost don't come back."),
                ]) { Minutes = 4 };
        }
    }

    // Counted by the key that signs in: the webhook address alone connects nothing.
    public bool? Ready => config["Chithii:ApiKey"] is { Length: > 0 };
    public string[] OlderKeys => ["Chithii:HookKey"];

    string HookAddress(string key) => $"{config["PublicUrl"]?.TrimEnd('/') ?? "https://<the address of this app>"}/hooks/chithii/{key}";

    public async Task<Check> Test(Values values, CancellationToken stop)
    {
        if (values["Chithii:ApiKey"] is not { } apiKey) return Check.Bad("Paste an API key from Chithii.");
        var hookKey = values["Chithii:HookKey"] ?? Convert.ToHexStringLower(RandomNumberGenerator.GetBytes(24));
        var found = new Dictionary<string, string> { ["Chithii:HookKey"] = hookKey };
        Check No(string message, string fix) => new(false, message, fix, found);
        if (values["Chithii:ChatKey"] is { } chat && ChatKey(chat) is null) return No("The chat link doesn't look right.", "Paste the link that ends in /c/ and a key, or the key alone.");
        try
        {
            // An empty lead is refused for its missing name after the key was accepted, so nothing is created.
            using var response = await web.Send(Base(values["Chithii:Url"]) + "/api/public/v1/leads", new Dictionary<string, string> { ["Authorization"] = "Bearer " + apiKey },
                method: HttpMethod.Post, content: new StringContent("{}", System.Text.Encoding.UTF8, "application/json"), stop: stop);
            var status = (int)response.StatusCode;
            if (status is 401 or 403) return No("Chithii did not accept this key.", "Make a new API key that may add leads (leads:write).");
            if (status is not (400 or 422)) return No($"Chithii gave an unexpected answer ({status}).", "Check the Chithii address, then try again.");
        }
        catch (Core.AppError) { return No("This address is not on the public internet.", "Check the Chithii address."); }
        catch (Exception e) when (e is HttpRequestException or OperationCanceledException) { return No("Couldn't reach Chithii.", "Check the Chithii address, then try again."); }
        var message = "Connected. Interested leads will go to Chithii.";
        if (values["Chithii:WebhookSecret"] is null) message += $" To get won and lost back, add this webhook address in Chithii and paste its secret here: {HookAddress(hookKey)}";
        return new(true, message, Found: found);
    }
}
