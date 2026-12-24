using System.Net;
using System.Text.Json.Nodes;
using Seo.Api.Alerts;

namespace Seo.Api.Integrations;

public class Telegram(AlertWeb web, IConfiguration config) : IIntegration, IChannel
{
    public Integration Info { get; } = new("telegram", "Telegram", "alerts", 20,
        "Alerts on your phone, through your own Telegram bot.",
        ["Website down and back up again", "Traffic drops and site check problems", "A short report every Monday"],
        Cost.Free, "Free.",
        [
            new("In Telegram, open the chat with BotFather (it has a blue tick) and press Start.", "https://t.me/BotFather", "Open BotFather"),
            new("Send /newbot. Give it a name, then a username that ends in \"bot\"."),
            new("BotFather answers with a long token. Copy it into the box here."),
            new("Open your new bot (BotFather links to it), press Start and write any message. For a group, add the bot and send /start there."),
            new("Press Connect. The chat is found by itself."),
        ],
        [
            new("Telegram:BotToken", "Bot token", Placeholder: "123456789:AA…", Pattern: @"^\d{5,}:[A-Za-z0-9_-]{30,}$", PatternHelp: "A bot token looks like 123456789:AAH… Copy the whole line from BotFather."),
            new("Telegram:ChatId", "Chat number", "text", Required: false, Help: "Leave empty: it is found for you.", Pattern: @"^-?\d{3,20}$", PatternHelp: "Only digits, sometimes with a minus sign in front."),
        ]) { Rank = 7, Minutes = 3, KeyPage = "https://t.me/BotFather" };

    public string Channel => "telegram";
    public string Label => "Telegram";
    public bool Connected => config["Telegram:BotToken"] is { Length: > 0 } && config["Telegram:ChatId"] is { Length: > 0 };

    static string Api(string? token, string method) => $"https://api.telegram.org/bot{token}/{method}";

    async Task<JsonNode?> Ask(string? token, string method, CancellationToken stop)
    {
        using var response = await web.Get(Api(token, method), stop);
        return await AlertWeb.Json(response, stop);
    }

    public async Task<Check> Test(Values values, CancellationToken stop)
    {
        var token = values["Telegram:BotToken"];
        if (token is null) return Check.Bad("Paste the bot token first.");
        var me = await Ask(token, "getMe", stop);
        if (me?["ok"]?.ToString() != "true") return Check.Bad("Telegram did not accept this token.", "Copy it again from BotFather.");
        var bot = me["result"]?["username"]?.ToString();
        if (values["Telegram:ChatId"] is { } id && (await Ask(token, $"getChat?chat_id={Uri.EscapeDataString(id)}", stop))?["ok"]?.ToString() == "true")
            return Check.Good($"Connected. @{bot} can write to your chat.");
        var updates = await Ask(token, "getUpdates?timeout=0", stop);
        // The newest first: that is the person who just wrote.
        var chat = (updates?["result"] as JsonArray)?.Reverse().Select(u => (u?["message"] ?? u?["my_chat_member"])?["chat"]).FirstOrDefault(c => c?["id"] is not null);
        if (chat is null)
            return Check.Bad($"Nobody has written to your bot yet.", $"Open https://t.me/{bot}, press Start, send any message, then press Connect again.");
        var name = chat["title"]?.ToString() ?? chat["first_name"]?.ToString() ?? "your chat";
        return new Check(true, $"Connected. Alerts go to {name}, through @{bot}.", Found: new() { ["Telegram:ChatId"] = chat["id"]!.ToString() });
    }

    public async Task Send(Alert alert, string? email, CancellationToken stop)
    {
        var text = $"<b>{WebUtility.HtmlEncode(AlertWeb.Cut(alert.Title, 200))}</b>\n{WebUtility.HtmlEncode(AlertWeb.Cut(alert.Text, 3000))}" + (alert.Url is null ? "" : $"\n{WebUtility.HtmlEncode(alert.Url)}");
        using var response = await web.Post(Api(config["Telegram:BotToken"], "sendMessage"), new { chat_id = config["Telegram:ChatId"], text, parse_mode = "HTML" }, stop);
        if (!response.IsSuccessStatusCode) throw new ChannelError($"Telegram refused the message: {(await AlertWeb.Json(response, stop))?["description"]?.ToString() ?? ((int)response.StatusCode).ToString()}");
    }
}
