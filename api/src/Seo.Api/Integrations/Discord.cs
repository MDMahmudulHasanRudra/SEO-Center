using Seo.Api.Alerts;

namespace Seo.Api.Integrations;

public class Discord(AlertWeb web, IConfiguration config) : IIntegration, IChannel
{
    public Integration Info { get; } = new("discord", "Discord", "alerts", 30, "Alerts in a Discord channel.",
        ["Website down and back up again", "Traffic drops and site check problems", "A short report every Monday"], Cost.Free, "Free.",
        [
            new("In Discord, point at the channel and open its settings (the gear)."),
            new("Open Integrations, then Webhooks, then New Webhook."),
            new("Press Copy Webhook URL and paste it here."),
        ],
        [new("Discord:WebhookUrl", "Webhook URL", Placeholder: "https://discord.com/api/webhooks/…", Pattern: @"^https://((ptb|canary)\.)?discord(app)?\.com/api/webhooks/\d+/[A-Za-z0-9_-]+$", PatternHelp: "It starts with https://discord.com/api/webhooks/")]);

    public string Channel => "discord";
    public string Label => "Discord";
    public bool Connected => config["Discord:WebhookUrl"] is { Length: > 0 };

    public async Task<Check> Test(Values values, CancellationToken stop)
    {
        // Reading a webhook describes it without posting.
        using var response = await web.Get(values["Discord:WebhookUrl"]!, stop);
        return response.IsSuccessStatusCode
            ? Check.Good($"Connected to the webhook \"{(await AlertWeb.Json(response, stop))?["name"]?.ToString()}\".")
            : Check.Bad("Discord does not know this webhook.", "Copy the webhook URL again; it may have been deleted.");
    }

    public async Task Send(Alert alert, string? email, CancellationToken stop)
    {
        using var response = await web.Post(config["Discord:WebhookUrl"]!, new { content = AlertWeb.Cut(AlertWeb.Plain(alert), 2000), allowed_mentions = new { parse = Array.Empty<string>() } }, stop);
        if (!response.IsSuccessStatusCode) throw new ChannelError($"Discord refused the message ({(int)response.StatusCode}).");
    }
}
