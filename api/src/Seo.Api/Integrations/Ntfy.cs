using System.Security.Cryptography;
using Seo.Api.Alerts;

namespace Seo.Api.Integrations;

public class Ntfy(AlertWeb web, IConfiguration config) : IIntegration, IChannel
{
    public Integration Info { get; } = new("ntfy", "ntfy phone notifications", "alerts", 50,
        "Push notifications on your phone with the free ntfy app. No account.",
        ["Website down and back up again", "Traffic drops and site check problems", "A short report every Monday"], Cost.Free,
        "Free on ntfy.sh. Anyone who knows the topic name can read the messages.",
        [
            new("Install the ntfy app on your phone.", "https://ntfy.sh/", "Get ntfy"),
            new("Press Connect with the box empty: a secret topic name is made for you. (Or type your own long one.)"),
            new("In the app press + and type the same topic name."),
        ],
        [new("Ntfy:Topic", "Topic name", "text", "seocenter-…", "Treat it like a password.", false, @"^[A-Za-z0-9_-]{12,64}$", "Use 12 to 64 letters, digits, - or _.")]);

    public string Channel => "ntfy";
    public string Label => "ntfy";
    public bool Connected => config["Ntfy:Topic"] is { Length: > 0 };

    public async Task<Check> Test(Values values, CancellationToken stop)
    {
        var topic = values["Ntfy:Topic"] ?? "seocenter-" + RandomNumberGenerator.GetString("abcdefghijkmnpqrstuvwxyz23456789", 20);
        // Reads the topic; sends nothing.
        using var response = await web.Get($"https://ntfy.sh/{Uri.EscapeDataString(topic)}/json?poll=1", stop);
        var message = $"In the ntfy app, subscribe to: {topic}";
        return new Check(response.IsSuccessStatusCode, response.IsSuccessStatusCode ? message : "ntfy.sh did not answer properly. Try again in a minute.", Found: new() { ["Ntfy:Topic"] = topic });
    }

    public async Task Send(Alert alert, string? email, CancellationToken stop)
    {
        using var response = await web.Post("https://ntfy.sh/", new { topic = config["Ntfy:Topic"], title = AlertWeb.Cut(alert.Title, 200), message = AlertWeb.Cut(alert.Text, 1000), click = alert.Url }, stop);
        if (!response.IsSuccessStatusCode) throw new ChannelError($"ntfy refused the message ({(int)response.StatusCode}).");
    }
}
