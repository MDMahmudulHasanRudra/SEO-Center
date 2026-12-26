using System.ComponentModel.DataAnnotations;
using System.Net.Http.Json;
using System.Security.Cryptography;
using System.Text;
using System.Text.Json;
using System.Text.Json.Nodes;
using System.Text.RegularExpressions;
using Microsoft.AspNetCore.WebUtilities;
using Microsoft.EntityFrameworkCore;
using Seo.Api.Auth;
using Seo.Api.Core;
using Seo.Api.Providers;

namespace Seo.Api.Integrations;

/// <summary>What a pasted text can be, from its shape alone. Nothing is sent anywhere to find out.</summary>
public static partial class KeyShapes
{
    /// <param name="Id">Names this one answer, so the person's choice can come back.</param>
    public record Guess(string Id, string Integration, string Label, Dictionary<string, string?> Values);

    static Guess Ai(string provider, string label, string key) =>
        new("ai:" + provider, "ai", label, new() { ["Ai:Provider"] = provider, ["Ai:ApiKey"] = key, ["Ai:Model"] = "", ["Ai:BaseUrl"] = "" });
    static Guess Search(string provider, string label, string key) =>
        new("web-search:" + provider, "web-search", label, new() { ["WebSearch:Provider"] = provider, ["WebSearch:ApiKey"] = key });
    static Guess One(string id, string label, string field, string value) => new(id, id, label, new() { [field] = value });
    static Guess Bot(string token) => new("telegram", "telegram", "Telegram alerts", new() { ["Telegram:BotToken"] = token, ["Telegram:ChatId"] = "" });

    [GeneratedRegex(@"^\d{5,}:[A-Za-z0-9_-]{30,}$")] private static partial Regex TelegramToken();
    [GeneratedRegex(@"^https://((ptb|canary)\.)?discord(app)?\.com/api/webhooks/\d+/[A-Za-z0-9_-]+$")] private static partial Regex DiscordHook();
    [GeneratedRegex(@"^https://hooks\.slack\.com/services/[A-Za-z0-9/_-]+$")] private static partial Regex SlackHook();
    [GeneratedRegex(@"^[\w-]+\.apps\.googleusercontent\.com$")] private static partial Regex GoogleClient();
    [GeneratedRegex(@"^[A-Za-z0-9_.\-]{16,200}$")] private static partial Regex LongWord();

    // Keys and passwords inside a longer text. Mirrors web/src/client/features/chat-box/secrets.ts: change both together.
    static readonly (string Label, Regex Shape)[] Inside =
    [
        ("Google file", Secret(@"^\s*\{(?=[\s\S]*""(client_secret|private_key)"")[\s\S]*$")),
        ("Private key", Secret(@"-----BEGIN [A-Z ]*PRIVATE KEY-----[\s\S]*?(-----END [A-Z ]*PRIVATE KEY-----|$)")),
        ("Discord webhook", Secret(@"https://(?:(?:ptb|canary)\.)?discord(?:app)?\.com/api/webhooks/\d+/[\w-]+")),
        ("Slack webhook", Secret(@"https://hooks\.slack\.com/services/[\w/-]+")),
        ("Telegram bot key", Secret(@"(?<![\w-])\d{5,}:[\w-]{30,}")),
        ("Google key", Secret(@"(?<![\w-])AIza[\w-]{30,}")),
        ("Google secret", Secret(@"(?<![\w-])GOCSPX-[\w-]{10,}")),
        ("OpenRouter key", Secret(@"(?<![\w-])sk-or-[\w-]{8,}")),
        ("AI key", Secret(@"(?<![\w-])sk-[A-Za-z0-9_-]{16,}")),
        ("Groq key", Secret(@"(?<![\w-])gsk_\w{8,}")),
        ("Chithii AI key", Secret(@"(?<![\w-])rudra_\w{8,}")),
        ("Chithii key", Secret(@"(?<![\w-])ga_[A-Za-z0-9_-]{16,}")),
        ("Tavily key", Secret(@"(?<![\w-])tvly-[\w-]{8,}")),
        ("Open PageRank key", Secret(@"(?<![\w-])opr_\w{8,}")),
        ("GitHub token", Secret(@"(?<![\w-])(gh[pousr]_\w{20,}|github_pat_\w{20,})")),
        ("Brevo key", Secret(@"(?<![\w-])x(keysib|smtpsib)-[\w-]{16,}")),
        ("SendGrid key", Secret(@"(?<![\w-])SG\.[\w-]{16,}\.[\w-]{16,}")),
        ("Service key", Secret(@"(?<![\w-])(shpat_|cfut_|whsec_)[\w-]{16,}")),
        // WordPress shows six groups of four; ordinary words never carry a digit or a capital inside.
        ("Password", Secret(@"(?<![\w-])(?=(?:[A-Za-z0-9]{4} ){0,5}[A-Za-z]{0,3}(?:\d|(?<=[A-Za-z0-9])[A-Z]))(?:[A-Za-z0-9]{4} ){5}[A-Za-z0-9]{4}(?![\w-])")),
        // "password: …": only the part after the words is hidden.
        ("Password", Secret(@"(?<=(?i:password|passwd|pwd|passcode|app password|secret|token|api[ _-]?key|পাসওয়ার্ড)\s{0,3}(?:[:=]|->)\s{0,3})((?:[a-z]{4} ){3}[a-z]{4}(?![\w])|[^\s\[\]]{6,})")),
        ("Password", Secret(@"(?<=(?i:password|passwd|pwd|passcode|api[ _-]?key|পাসওয়ার্ড)(?i:\s+is)?\s+)((?:[a-z]{4} ){3}[a-z]{4}(?![\w])|(?=[^\s]*[0-9!@#$%^&*])[^\s\[\]]{6,})")),
    ];
    static Regex Secret(string pattern) => new(pattern, RegexOptions.CultureInvariant, TimeSpan.FromSeconds(1));

    // One long word on its own, with letters and digits, that is no address and no ordinary slug.
    [GeneratedRegex(@"^(?![a-z]+(-[a-z0-9]+)+$)(?=.*[A-Za-z])(?=.*\d)[A-Za-z0-9_-]{24,200}$")] private static partial Regex LoneKey();

    /// <summary>The text with every key and password replaced by a label and its last four characters.</summary>
    public static (string Text, bool Found) Mask(string text)
    {
        var found = false;
        string Hide(string label, string value)
        {
            found = true;
            var tail = value.TrimEnd('"', '\'', '}', ' ', '\r', '\n', '-');
            return label is "Password" or "Google file" or "Private key" ? $"[{label} ••••]" : $"[{label} ••••{tail[^Math.Min(4, tail.Length)..]}]";
        }
        foreach (var (label, shape) in Inside) text = shape.Replace(text, m => Hide(label, m.Value));
        if (!found && LoneKey().IsMatch(Clean(text))) text = Hide("Key", Clean(text));
        return (text, found);
    }

    /// <summary>Takes off what gets copied along with a key: spaces, quotes, "NAME=" from a .env line.</summary>
    public static string Clean(string text)
    {
        var value = Regex.Replace(text.Trim(), @"^(export\s+)?[A-Z][A-Z0-9]*_[A-Z0-9_]*\s*=\s*", "");
        return value.Length > 1 && value[0] is '"' or '\'' or '`' && value[^1] == value[0] ? value[1..^1].Trim() : value;
    }

    /// <summary>
    /// Sure: the shape says which services it can be. Not sure: it looks like a key, and only the person knows whose.
    /// An empty list is not a key at all.
    /// </summary>
    public static (bool Sure, List<Guess> Guesses) Recognize(string key)
    {
        List<Guess> sure = key switch
        {
            _ when key.Any(char.IsWhiteSpace) => [],
            _ when key.StartsWith("sk-or-") => [Ai("openrouter", "OpenRouter (AI helper)", key)],
            _ when key.StartsWith("rudra_") => [Ai("chithii", "Chithii AI (AI helper)", key)],
            _ when key.StartsWith("gsk_") => [Ai("groq", "Groq (AI helper)", key)],
            _ when key.StartsWith("tvly-") => [Search("tavily", "Tavily (web search)", key)],
            _ when key.StartsWith("ga_") => [One("chithii", "Chithii (customer chat)", "Chithii:ApiKey", key)],
            _ when key.StartsWith("opr_") => [One("openpagerank", "Open PageRank", "OpenPageRank:ApiKey", key)],
            // One Google Cloud key can belong to any of these.
            _ when key.StartsWith("AIza") => [One("google-api", "Google speed tests", "Google:ApiKey", key), Ai("gemini", "Google Gemini (AI helper)", key), One("google-maps", "Google map pictures", "GoogleMaps:ApiKey", key)],
            _ when key.StartsWith("GOCSPX-") => [One("google-signin", "Google sign-in (client secret)", "Google:ClientSecret", key)],
            _ when GoogleClient().IsMatch(key) => [One("google-signin", "Google sign-in (client ID)", "Google:ClientId", key)],
            _ when TelegramToken().IsMatch(key) => [Bot(key)],
            _ when DiscordHook().IsMatch(key) => [One("discord", "Discord alerts", "Discord:WebhookUrl", key)],
            _ when SlackHook().IsMatch(key) => [One("slack", "Slack alerts", "Slack:WebhookUrl", key)],
            _ => [],
        };
        // OpenAI, Claude and DeepSeek keys: none of the services below can use them, so none is offered them.
        if (sure.Count == 0 && key.StartsWith("sk-")) return (false, []);
        if (sure.Count > 0 || !LongWord().IsMatch(key)) return (sure.Count > 0, sure);
        return (false,
        [
            Ai("gemini", "Google Gemini (AI helper)", key), Ai("mistral", "Mistral (AI helper)", key), One("google-api", "Google speed tests", "Google:ApiKey", key),
            One("bing", "Bing Webmaster Tools", "Bing:ApiKey", key), One("serpapi", "SerpApi", "SerpApi:ApiKey", key), Search("exa", "Exa (web search)", key),
            One("context-dev", "context.dev", "ContextDev:ApiKey", key),
        ]);
    }
}

public partial class IntegrationsPage
{
    public record QuickInput([Required] string Text, string? Choice = null);

    /// <summary>One box for any key: recognized, asked about when it could be several, tested with that one service, saved.</summary>
    [Rpc("integrations/quick", Scope.User)]
    public async Task<object> Quick(Ctx ctx, QuickInput input, CancellationToken stop)
    {
        MustManage(ctx);
        if (input.Text.Length > 2000) throw AppError.Invalid("That is too long to be a key.");
        var (sure, guesses) = KeyShapes.Recognize(KeyShapes.Clean(input.Text));
        if (KeyShapes.Clean(input.Text).StartsWith("sk-") && guesses.Count == 0)
            return Answer(false, "This looks like an OpenAI, Claude or DeepSeek key. Open the AI helper card, choose “Another service” and paste it there.");
        // The shared services are not this team's to change.
        guesses = guesses.Where(g => All.Any(i => i.Info.Id == g.Integration && MayManage(ctx, i.Info) && g.Values.Keys.All(k => i.Info.Fields.Any(f => f.Key == k)))).ToList();
        if (guesses.Count == 0) return Answer(false, "That doesn't look like a key we know. Copy only the key itself, or use the card of that service below.");
        KeyShapes.Guess? chosen;
        if (input.Choice is { } choice) chosen = guesses.FirstOrDefault(g => g.Id == choice) ?? throw AppError.Invalid("This key can't be used for that service.");
        // Replacing something that works is asked about first.
        else chosen = sure && guesses is [var only] && !On(Find(only.Integration)) ? only : null;
        if (chosen is null)
            return new
            {
                Ok = false, Message = "What is this key for?", Fix = (string?)null,
                Choices = guesses.Select(g => new { g.Id, g.Label, Replaces = On(Find(g.Integration)) }).ToList(),
            };
        // Half of the Google pair waits for the other half unless that one is saved already.
        if (chosen.Integration == "google-signin" && Find("google-signin").Info.Fields.Any(f => !chosen.Values.ContainsKey(f.Key) && !Has(f.Key)))
            return Answer(false, "This is half of Google sign-in. Drop the JSON file Google gives you onto this box, or open the card and fill in both.");
        return await Save(ctx, new SaveInput(chosen.Integration, chosen.Values), stop);
    }

    static object Answer(bool ok, string message) => new { Ok = ok, Message = message, Fix = (string?)null };

    /// <summary>Speed tests with the Google account this person connected, instead of an API key.</summary>
    [Rpc("integrations/speedSignIn", Scope.User)]
    public async Task<object> SpeedSignIn(Ctx ctx, CancellationToken stop)
    {
        MustManage(ctx);
        var integration = Find("google-api");
        if (!await db.Accounts.AnyAsync(a => a.UserId == ctx.UserId && (a.ProviderId == GoogleProduct.SearchConsole.ProviderId || a.ProviderId == GoogleProduct.Analytics.ProviderId)))
            return Answer(false, "First connect your Google account under This website, then press this again.");
        var check = await Try(integration, new Values(key => key == "Google:SpeedBySignIn" ? ctx.UserId : null), stop);
        if (!check.Ok) return new { check.Ok, check.Message, check.Fix };
        await store.Save(ctx.OrganizationId, new Dictionary<string, (string?, bool)> { ["Google:SpeedBySignIn"] = (ctx.UserId, false) }, ctx.UserEmail);
        await store.Record(ctx.OrganizationId, integration.Info.Id, check);
        return new { check.Ok, check.Message, check.Fix, Item = await One(ctx, integration.Info.Id) };
    }

    // OpenRouter's one-click connect: https://openrouter.ai/docs/use-cases/oauth-pkce
    const string StatePrefix = "openrouter-connect:", CallbackPath = "/api/openrouter/callback";
    record Pending(string SessionId, string Verifier, string Back);

    public record ConnectInput(string? Back = null);

    [Rpc("integrations/openrouter", Scope.User)]
    public async Task<object> StartOpenRouter(Ctx ctx, ConnectInput input, HttpContext http)
    {
        MustManage(ctx);
        var origin = config["PublicUrl"]?.TrimEnd('/') is { Length: > 0 } set ? set : $"{http.Request.Scheme}://{http.Request.Host}";
        if (!Uri.TryCreate(origin, UriKind.Absolute, out var address) || address.Scheme != "https" && !address.IsLoopback)
            return new { Ok = false, Message = "One-click connect needs this app to be opened on an https:// address or on localhost. Copy a key and paste it instead.", Url = (string?)null };
        var session = await services.GetRequiredService<CallerService>().CurrentSession(http) ?? throw new AppError("UNAUTHENTICATED");
        var state = WebEncoders.Base64UrlEncode(RandomNumberGenerator.GetBytes(32));
        var verifier = WebEncoders.Base64UrlEncode(RandomNumberGenerator.GetBytes(32));
        var back = input.Back is { Length: > 0 } path && path[0] == '/' && !path.StartsWith("//") && !path.Contains('\\') ? path.Split('?', '#')[0] : "/";
        var now = Clock.Now();
        await db.Verifications.Where(v => v.Identifier.StartsWith(StatePrefix) && v.ExpiresAt < now).ExecuteDeleteAsync();
        db.Verifications.Add(new() { Id = Guid.NewGuid().ToString(), Identifier = StatePrefix + state, Value = Json.Write(new Pending(session.Id, services.GetRequiredService<Secrets>().Seal(verifier), back)), ExpiresAt = now.AddMinutes(10), CreatedAt = now, UpdatedAt = now });
        await db.SaveChangesAsync();
        var url = QueryHelpers.AddQueryString("https://openrouter.ai/auth", new Dictionary<string, string?>
        {
            ["callback_url"] = origin + CallbackPath, ["code_challenge"] = WebEncoders.Base64UrlEncode(SHA256.HashData(Encoding.ASCII.GetBytes(verifier))),
            ["code_challenge_method"] = "S256", ["state"] = state, ["key_label"] = "SEO Center",
        });
        return new { Ok = true, Message = "", Url = (string?)url };
    }

    public static void Map(WebApplication app) =>
        // The token parameter matters: with HttpContext alone this would be a RequestDelegate and the redirect would be thrown away.
        app.MapGet(CallbackPath, async (HttpContext http, CancellationToken stop) =>
        Results.LocalRedirect(await ActivatorUtilities.CreateInstance<IntegrationsPage>(http.RequestServices).FinishOpenRouter(http, stop)));

    /// <summary>OpenRouter sends the person back here. The key goes straight into the encrypted store, never to the browser.</summary>
    async Task<string> FinishOpenRouter(HttpContext http, CancellationToken stop)
    {
        var caller = services.GetRequiredService<CallerService>();
        var session = await caller.CurrentSession(http);
        var id = StatePrefix + http.Request.Query["state"];
        var now = Clock.Now();
        var row = await db.Verifications.AsNoTracking().FirstOrDefaultAsync(v => v.Identifier == id && v.ExpiresAt > now);
        if (row is null || session is null || Json.Read<Pending>(row.Value) is not { } pending || pending.SessionId != session.Id) return "/?openrouter=expired";
        // Whoever deletes the row owns it, so a state works once.
        if (await db.Verifications.Where(v => v.Id == row.Id).ExecuteDeleteAsync() == 0) return "/?openrouter=expired";
        var ctx = await caller.Resolve(http, null, false);
        CostScope.Current = ctx;
        if (!MayManage(ctx)) return pending.Back + "?openrouter=forbidden";
        if (http.Request.Query["code"].ToString() is not { Length: > 0 } code) return pending.Back + "?openrouter=denied";
        string? key = null;
        try
        {
            using var limit = CancellationTokenSource.CreateLinkedTokenSource(stop);
            limit.CancelAfter(TestTime);
            using var response = await services.GetRequiredService<IHttpClientFactory>().CreateClient("openrouter").PostAsJsonAsync("https://openrouter.ai/api/v1/auth/keys",
                new { code, code_verifier = services.GetRequiredService<Secrets>().Open(pending.Verifier), code_challenge_method = "S256" }, limit.Token);
            if (response.IsSuccessStatusCode) key = (await response.Content.ReadFromJsonAsync<JsonNode>(limit.Token))?["key"].Text();
            else log.LogInformation("OpenRouter refused the code exchange with {Status}", (int)response.StatusCode);
        }
        catch (Exception e) when (e is HttpRequestException or OperationCanceledException or JsonException) { log.LogInformation("OpenRouter code exchange failed: {Kind}", e.GetType().Name); }
        if (string.IsNullOrWhiteSpace(key)) return pending.Back + "?openrouter=failed";
        // Saved even if the test fails: the key can't be fetched a second time, and the card shows what is wrong.
        await Save(ctx, new SaveInput("ai", new() { ["Ai:Provider"] = "openrouter", ["Ai:ApiKey"] = key, ["Ai:Model"] = "", ["Ai:BaseUrl"] = "" }, Anyway: true), stop);
        return pending.Back + "?openrouter=ok";
    }
}
