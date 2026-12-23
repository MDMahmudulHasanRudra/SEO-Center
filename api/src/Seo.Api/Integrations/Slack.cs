using Seo.Api.Alerts;

namespace Seo.Api.Integrations;

public class Slack(AlertWeb web, IConfiguration config) : IIntegration, IChannel
{
    public Integration Info { get; } = new("slack", "Slack", "alerts", 40, "Alerts in a Slack channel.",
        ["Website down and back up again", "Traffic drops and site check problems", "A short report every Monday"], Cost.Free, "Free.",
        [
            new("Open Slack's app page, press Create New App, then From scratch.", "https://api.slack.com/apps", "Open Slack apps"),
            new("Open Incoming Webhooks and switch it on."),
            new("Press Add New Webhook to Workspace, pick the channel, then copy the URL and paste it here."),
        ],
        [new("Slack:WebhookUrl", "Webhook URL", Placeholder: "https://hooks.slack.com/services/…", Pattern: @"^https://hooks\.slack\.com/services/[A-Za-z0-9/_-]+$", PatternHelp: "It starts with https://hooks.slack.com/services/")]);

    public string Channel => "slack";
    public string Label => "Slack";
    public bool Connected => config["Slack:WebhookUrl"] is { Length: > 0 };

    public async Task<Check> Test(Values values, CancellationToken stop)
    {
        // An empty message is never posted: a real webhook complains about the missing text, a dead one about itself.
        using var response = await web.Post(values["Slack:WebhookUrl"]!, new { }, stop);
        var said = await response.Content.ReadAsStringAsync(stop);
        return (int)response.StatusCode == 400 && (said.Contains("text") || said.Contains("payload"))
            ? Check.Good("Slack knows this webhook. Use \"Send a test\" to see a message arrive.")
            : Check.Bad("Slack did not accept this webhook.", "Copy the webhook URL again; the app or channel may have been removed.");
    }

    public async Task Send(Alert alert, string? email, CancellationToken stop)
    {
        static string Safe(string s) => s.Replace("&", "&amp;").Replace("<", "&lt;").Replace(">", "&gt;");
        using var response = await web.Post(config["Slack:WebhookUrl"]!, new { text = $"*{Safe(alert.Title)}*\n{Safe(AlertWeb.Cut(alert.Text, 3000))}" + (alert.Url is null ? "" : $"\n{Safe(alert.Url)}") }, stop);
        if (!response.IsSuccessStatusCode) throw new ChannelError($"Slack refused the message ({(int)response.StatusCode}).");
    }
}
