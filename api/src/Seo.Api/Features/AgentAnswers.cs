using System.Text.Json.Nodes;
using System.Text.RegularExpressions;
using Microsoft.EntityFrameworkCore;
using Seo.Api.Core;
using Seo.Api.Data;
using Seo.Api.Mcp;

namespace Seo.Api.Features;

/// <summary>
/// What the chat answers without any model: connecting services, pausing and starting the autopilot, and what it did.
/// A small model, or none at all, must not be able to get these wrong.
/// </summary>
public static partial class AgentAnswers
{
    public record Ready(string Answer, JsonObject? Item = null);

    const RegexOptions Loose = RegexOptions.IgnoreCase | RegexOptions.CultureInvariant;

    // Whole messages only, so that an SEO question which merely uses these words still goes to the model.
    [GeneratedRegex(@"^(please )?(pause|stop)( the)? (autopilot|everything)( now)?( please)?$|^অটোপাইলট বন্ধ (কর|করো|করুন|রাখো|রাখুন)$|^autopilot (bondho|off) (koro|koren|korun)$", Loose)] private static partial Regex PauseIt();
    [GeneratedRegex(@"^(please )?(start|resume|unpause|turn on)( the)? autopilot( again)?( please)?$|^অটোপাইলট (আবার )?চালু (কর|করো|করুন)$|^autopilot (abar )?(chalu|on) (koro|koren|korun)$", Loose)] private static partial Regex StartIt();
    [GeneratedRegex(@"^(what (did|have) you (do|done)( today)?|what happened today|autopilot status|আজ (কী|কি) (করলে|করলেন|করেছ|করেছো|করেছেন)|aj ?ke? ki (korla|korle|korlen|korecho|korsen))$", Loose)] private static partial Regex Today();
    [GeneratedRegex(@"^(connect|connections?|connect (something|services?|accounts?)|what(('s| is) (left|missing|not connected)( to connect)?| (do|can|should) (i|we) (still )?(need to |have to )?connect| (else )?(is|needs) (left )?to (be )?connect(ed)?)|(কী|কি)( (কী|কি))? (কানেক্ট|যুক্ত|সংযোগ) (করা বাকি|করতে হবে)|ki( ki)? connect (korte hobe|kora baki|baki))$", Loose)] private static partial Regex WhatIsLeft();
    [GeneratedRegex(@"^(?:(?:please |can you |i want to |how (?:do|can) i )?(?:connect|set ?up|link|add|configure)(?: my| the| a| an)? (?<what>.+?)(?: account| key| api key)?(?: please)?|(?<what>.+?) (?:(?:কিভাবে|কীভাবে|kivabe) )?(?:কানেক্ট|যুক্ত|সংযোগ|connect)(?: (?:কর|করো|করুন|করব|করবো|koro|korbo|korte chai))?)$", Loose)] private static partial Regex ConnectOne();

    static readonly (string[] Words, string[] Ids)[] Services =
    [
        (["mail", "email", "e-mail", "mailbox", "my email", "inbox", "মেইল", "ইমেইল"], ["mailbox"]),
        (["ai", "ai helper", "gemini", "google gemini", "openrouter", "groq", "mistral", "chithii ai", "এআই"], ["ai"]),
        (["chithii", "chithii chat", "customer chat"], ["chithii"]),
        (["website", "my website", "site", "my site", "wordpress", "github", "ওয়েবসাইট"], ["website"]),
        (["search console", "google search console", "analytics", "google analytics"], ["search-console"]),
        (["google", "গুগল"], ["search-console", "google-signin", "google-api"]),
        (["maps", "google maps"], ["google-maps"]),
        (["alerts", "notifications"], ["telegram", "email", "slack", "discord"]),
        (["email alerts"], ["email"]), (["telegram"], ["telegram"]), (["discord"], ["discord"]), (["slack"], ["slack"]), (["ntfy"], ["ntfy"]),
        (["bing"], ["bing"]), (["serpapi"], ["serpapi"]), (["dataforseo"], ["dataforseo"]), (["web search"], ["web-search"]),
    ];
    static readonly string[] Important = ["ai", "mailbox", "website", "search-console", "chithii", "telegram", "email"];

    public static bool AsksToStart(string question) => Regex.IsMatch(question, "start|resume|unpause|turn (it )?on|again|চালু|আবার|chalu|abar", Loose);

    static JsonObject Cards(IEnumerable<string> ids, bool left = false) => new() { ["title"] = "Connections", ["connect"] = new JsonArray([.. ids.Select(i => (JsonNode?)i)]), ["left"] = left };

    // Services know themselves whether they are on; these two belong to the website and only the database knows.
    static async Task<IEnumerable<string>> Left(SeoDb db, string projectId)
    {
        var website = (await db.Database.SqlQuery<int>($"select count(*)::int as \"Value\" from site_connections where project_id = {projectId}").ToListAsync())[0] > 0;
        var google = await db.GscConnections.AnyAsync(c => c.ProjectId == projectId);
        return Important.Where(id => !(id == "website" && website) && !(id == "search-console" && google));
    }

    /// <summary>Null when the model should answer.</summary>
    /// <param name="secret">The message carried a key or password; <paramref name="text"/> is already masked.</param>
    public static async Task<Ready?> For(IServiceProvider services, Ctx ctx, string text, bool secret, bool ai)
    {
        var bangla = text.Any(c => c is >= '\u0980' and <= '\u09FF');
        string Say(string english, string bengali) => bangla ? bengali : english;
        if (secret)
            return new(Say("That looked like a key or password, so I hid it. I did not keep it or show it to the AI. Paste it in the card below and it connects by itself. Passwords go into the card of their service.",
                "এটা একটা কী বা পাসওয়ার্ড মনে হলো, তাই লুকিয়ে ফেলেছি। এটা রাখিনি, এআইকেও দেখাইনি। নিচের কার্ডে পেস্ট করুন, নিজে থেকেই যুক্ত হবে।"), Cards(["any"]));
        var asked = text.Trim().TrimEnd('.', '!', '?', '।', '？', ' ');
        var tools = services.GetRequiredService<AutopilotTools>();
        if (PauseIt().IsMatch(asked)) return new(await tools.Pause(ctx));
        if (StartIt().IsMatch(asked)) return new(await tools.Resume(ctx));
        if (WhatIsLeft().IsMatch(asked)) return new(Say("Here is what can still be connected. Paste the key in a card, or press “Show me where”.", "যা যা এখনো যুক্ত করা যায় তা নিচে। কার্ডে কী পেস্ট করুন, অথবা “Show me where” চাপুন।"), Cards(await Left(services.GetRequiredService<SeoDb>(), ctx.ProjectId), left: true));
        if (ConnectOne().Match(asked) is { Success: true } wanted
            && Services.FirstOrDefault(s => s.Words.Contains(wanted.Groups["what"].Value, StringComparer.OrdinalIgnoreCase)).Ids is { } ids)
            return new(Say("Here you go. Paste it in the card, or press “Show me where” for the steps.", "এই যে। কার্ডে পেস্ট করুন, অথবা ধাপগুলো দেখতে “Show me where” চাপুন।"), Cards(ids));
        if (ai) return null;
        if (Today().IsMatch(asked)) return new(await tools.Told(ctx.ProjectId));
        return new(Say("No AI helper is connected yet, so I can't answer questions. Connect one below: paste its key here and it connects by itself. I can already connect services, pause the autopilot and tell you what it did today.",
            "এখনো কোনো এআই যুক্ত নেই, তাই প্রশ্নের উত্তর দিতে পারছি না। নিচে যুক্ত করুন: কী এখানে পেস্ট করলেই হবে।"), Cards(["ai"]));
    }
}
