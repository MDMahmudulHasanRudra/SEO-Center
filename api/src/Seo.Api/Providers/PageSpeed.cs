using System.Net;
using System.Net.Http.Json;
using System.Text.Json;
using System.Text.Json.Nodes;
using Seo.Api.Core;

namespace Seo.Api.Providers;

public enum GoogleRefusal { BadKey, NotEnabled, NotAllowed, Restricted, Quota, Other }

/// <summary>One real-visitor number. Rating is good, needs or poor.</summary>
public record Vital(string Key, double Value, string Rating, List<VitalPoint> History);
public record VitalPoint(string Date, double? Value);
/// <summary>Real visitors over the last 28 days. Scope is "page" or "site".</summary>
public record FieldData(string Scope, string? LastDate, List<Vital> Vitals);
public record FieldAnswer(FieldData? Data);

/// <summary>Google's free PageSpeed Insights (lab test) and Chrome UX Report (real visitors), with one API key.</summary>
[Service(ServiceLifetime.Singleton)]
public class PageSpeed(IHttpClientFactory http, IConfiguration config, Cache cache, IServiceScopeFactory scopes)
{
    public const string Psi = "PageSpeed Insights API", Crux = "Chrome UX Report API";
    public const string PsiUrl = "https://www.googleapis.com/pagespeedonline/v5/runPagespeed";
    const string CruxUrl = "https://chromeuxreport.googleapis.com/v1/records:";
    static readonly (string Key, double Good, double Poor)[] Limits =
    [
        ("largest_contentful_paint", 2500, 4000), ("interaction_to_next_paint", 200, 500), ("cumulative_layout_shift", 0.1, 0.25),
        ("first_contentful_paint", 1800, 3000), ("experimental_time_to_first_byte", 800, 1800),
    ];

    string? Key => config["Google:ApiKey"]?.Trim() is { Length: > 0 } key ? key : null;
    /// <summary>Whose Google sign-in runs speed tests when there is no key; chosen on the Integrations page.</summary>
    string? SignedIn => config["Google:SpeedBySignIn"]?.Trim() is { Length: > 0 } user ? user : null;
    public bool Configured => Key is not null || SignedIn is not null;
    /// <summary>Real-visitor data (Chrome UX Report) takes only an API key.</summary>
    public bool HasKey => Key is not null;

    /// <summary>"Bearer …" for this person's connected Google account, or null when it no longer works.</summary>
    public async Task<string?> SignInCredential(string userId)
    {
        using var scope = scopes.CreateScope();
        var google = scope.ServiceProvider.GetRequiredService<GoogleAuth>();
        foreach (var product in new[] { GoogleProduct.SearchConsole, GoogleProduct.Analytics })
            try { return "Bearer " + await google.AccessToken(product, userId, null); }
            catch (Exception e) when (e is GoogleTokenException or AppError) { }
        return null;
    }

    public static string EnableUrl(string api) => $"https://console.cloud.google.com/apis/library/{(api == Psi ? "pagespeedonline" : "chromeuxreport")}.googleapis.com";

    /// <summary>One request. The key travels in a header so it never appears in a logged address.</summary>
    public async Task<(HttpStatusCode Status, JsonNode? Body)> Send(string key, string url, object? body, TimeSpan limit, CancellationToken stop)
    {
        var client = http.CreateClient("google");
        client.Timeout = limit;
        using var request = new HttpRequestMessage(body is null ? HttpMethod.Get : HttpMethod.Post, url);
        if (key.StartsWith("Bearer ")) request.Headers.TryAddWithoutValidation("Authorization", key);
        else request.Headers.TryAddWithoutValidation("X-Goog-Api-Key", key);
        if (body is not null) request.Content = JsonContent.Create(body);
        using var response = await client.SendAsync(request, stop);
        var text = await response.Content.ReadAsStringAsync(stop);
        try { return (response.StatusCode, JsonNode.Parse(text)); }
        catch (JsonException) { return (response.StatusCode, null); }
    }

    public static GoogleRefusal Why(HttpStatusCode status, JsonNode? body)
    {
        var error = body?["error"];
        var message = error?["message"].Text() ?? "";
        var reasons = string.Join(' ', (error?["details"].List() ?? []).Concat(error?["errors"].List() ?? []).Select(d => d["reason"].Text()));
        bool Says(string text) => reasons.Contains(text, StringComparison.OrdinalIgnoreCase) || message.Contains(text, StringComparison.OrdinalIgnoreCase);
        if (Says("API_KEY_INVALID") || Says("API key not valid") || Says("API key expired") || Says("keyInvalid")) return GoogleRefusal.BadKey;
        if (Says("SERVICE_DISABLED") || Says("accessNotConfigured") || Says("has not been used") || Says("it is disabled")) return GoogleRefusal.NotEnabled;
        if (Says("API_KEY_SERVICE_BLOCKED") || Says("are blocked")) return GoogleRefusal.NotAllowed;
        if (Says("REFERRER_BLOCKED") || Says("IP_ADDRESS_BLOCKED") || Says("referer") || Says("IP address restriction")) return GoogleRefusal.Restricted;
        if (status == HttpStatusCode.TooManyRequests || Says("RESOURCE_EXHAUSTED") || Says("rateLimitExceeded") || Says("quotaExceeded")) return GoogleRefusal.Quota;
        return GoogleRefusal.Other;
    }

    /// <summary>A sentence for a refused key, or null when Google's complaint is about something else.</summary>
    public static (string Message, string Fix)? Refusal(HttpStatusCode status, JsonNode? body, string api) => Why(status, body) switch
    {
        GoogleRefusal.BadKey => ("Google says this API key is not valid.", "Copy it again from the Credentials page in Google Cloud. A new key can take a few minutes to start working."),
        GoogleRefusal.NotEnabled => ($"The {api} is not turned on for this key.", $"Open {EnableUrl(api)}, press Enable, wait a few minutes and test again."),
        GoogleRefusal.NotAllowed => ($"This key is not allowed to use the {api}.", $"Edit the key in Google Cloud and tick the {api} under API restrictions."),
        GoogleRefusal.Restricted => ("This key only works from certain websites or addresses.", "Edit the key in Google Cloud and set Application restrictions to None."),
        GoogleRefusal.Quota => ($"Google's free allowance for the {api} is used up for now.", "Wait a few minutes. If it still fails, it resets tomorrow."),
        _ => null,
    };

    /// <summary>Runs Google's test on one public page. Takes 10 to 60 seconds.</summary>
    public async Task<JsonReport> Fetch(string url, string strategy, CancellationToken stop = default)
    {
        var key = Key ?? (SignedIn is { } user ? await SignInCredential(user) ?? throw Failed("Google sign-in no longer works for speed tests. Connect Google again, or add an API key on the Integrations page.") : null)
            ?? throw Failed("Connect a Google API key to run speed tests.");
        var address = $"{PsiUrl}?url={Uri.EscapeDataString(url)}&strategy={strategy.ToUpperInvariant()}&category=PERFORMANCE&category=ACCESSIBILITY&category=BEST_PRACTICES&category=SEO";
        for (var attempt = 0; ; attempt++)
        {
            (HttpStatusCode Status, JsonNode? Body) answer;
            try { answer = await Send(key, address, null, TimeSpan.FromSeconds(120), stop); }
            catch (HttpRequestException) { throw Failed("Couldn't reach Google. Check the internet connection and try again."); }
            catch (OperationCanceledException) when (!stop.IsCancellationRequested) { throw Failed("Google took too long to test this page. Try again."); }
            var (status, body) = answer;
            var lighthouse = body?["lighthouseResult"];
            var trouble = lighthouse?["runtimeError"]?["code"].Text() is { } code && code != "NO_ERROR" ? code : null;
            if (status == HttpStatusCode.OK && lighthouse is not null)
            {
                if (trouble is not null && lighthouse["categories"]?["performance"]?["score"].Number() is null) throw Failed(PageProblem(trouble));
                return LighthouseReport.Parse(lighthouse, url, strategy, "pagespeed-insights", null, null);
            }
            if (Refusal(status, body, Psi) is { } refused) throw Failed($"{refused.Message} {refused.Fix}");
            var message = body?["error"]?["message"].Text() ?? "";
            // Google's own hiccups usually pass on a second try; a page that won't load doesn't.
            if ((int)status >= 500 && !message.Contains("Lighthouse returned error") && attempt == 0)
            {
                await Task.Delay(TimeSpan.FromSeconds(3), stop);
                continue;
            }
            throw Failed(PageProblem(message));
        }
    }

    static AppError Failed(string message) => new("UPSTREAM_UNAVAILABLE", message);

    public static string PageProblem(string code)
    {
        bool Has(string text) => code.Contains(text, StringComparison.OrdinalIgnoreCase);
        if (Has("DNS_FAILURE")) return "Google could not find this address. Check the spelling.";
        if (Has("DOCUMENT_REQUEST")) return "Google could not load this page. Check that it opens in a private browser window and does not show an error or a block.";
        if (Has("NOT_HTML")) return "This address is not a web page.";
        if (Has("NO_FCP") || Has("NO_LCP")) return "The page showed nothing while Google was watching it. A splash screen or a script error can cause this.";
        if (Has("PAGE_HUNG") || Has("TIMEOUT")) return "The page took too long to load for Google to test it.";
        return "Google could not test this page. Try again in a minute.";
    }

    /// <summary>What real visitors saw, for this page or else the whole site. Data is null for sites with few visitors.</summary>
    public async Task<FieldAnswer> Visitors(string url, string formFactor, CancellationToken stop)
    {
        var key = Key ?? throw Failed("Connect a Google API key to see real-visitor data.");
        var cacheKey = Cache.Key("crux", new { url, formFactor });
        if (await cache.Get<FieldAnswer>(cacheKey) is { } hit) return hit;
        var answer = new FieldAnswer(null);
        foreach (var (scope, field, value) in new[] { ("page", "url", url), ("site", "origin", new Uri(url).GetLeftPart(UriPartial.Authority)) })
        {
            var query = new Dictionary<string, string> { [field] = value, ["formFactor"] = formFactor };
            var (status, body) = await Send(key, CruxUrl + "queryRecord", query, TimeSpan.FromSeconds(20), stop);
            if (status == HttpStatusCode.NotFound) continue;
            if (status != HttpStatusCode.OK) throw Failed(Refusal(status, body, Crux) is { } r ? $"{r.Message} {r.Fix}" : "Google's visitor data is not answering. Try again later.");
            var (past, pastBody) = await Send(key, CruxUrl + "queryHistoryRecord", query, TimeSpan.FromSeconds(20), stop);
            answer = new(ReadVitals(scope, body, past == HttpStatusCode.OK ? pastBody : null));
            break;
        }
        await cache.Set(cacheKey, answer, TimeSpan.FromHours(12));
        return answer;
    }

    static double? Real(JsonNode? node) => (node.Number() ?? (double.TryParse(node.Text(), System.Globalization.CultureInfo.InvariantCulture, out var n) ? n : null)) is { } v && double.IsFinite(v) ? v : null;

    static string? Day(JsonNode? d) => d?["year"].Number() is { } y && d["month"].Number() is { } m && d["day"].Number() is { } day ? $"{y:0000}-{m:00}-{day:00}" : null;

    public static FieldData ReadVitals(string scope, JsonNode? current, JsonNode? history)
    {
        var record = current?["record"];
        var dates = history?["record"]?["collectionPeriods"].List().Select(p => Day(p["lastDate"])).ToList() ?? [];
        var vitals = new List<Vital>();
        foreach (var (key, good, poor) in Limits)
        {
            if (Real(record?["metrics"]?[key]?["percentiles"]?["p75"]) is not { } value) continue;
            var past = history?["record"]?["metrics"]?[key]?["percentilesTimeseries"]?["p75s"] as JsonArray;
            var points = past?.Zip(dates, (v, date) => new VitalPoint(date ?? "", Real(v))).ToList() ?? [];
            vitals.Add(new(key, value, value <= good ? "good" : value <= poor ? "needs" : "poor", points));
        }
        return new(scope, Day(record?["collectionPeriod"]?["lastDate"]), vitals);
    }
}

/// <summary>Which tester to use. Paid DataForSEO when a real account is connected, else Google's free one.</summary>
[Service(ServiceLifetime.Singleton)]
public class SpeedTest(DataForSeo dataForSeo, PageSpeed google, IConfiguration config)
{
    string? DataForSeoKey => DataForSeo.KeyFrom(k => config[k]);
    public bool Available => google.Configured || DataForSeoKey is not null;

    /// <param name="freeFirst">The Speed page spends nothing when it can; audits keep using a connected DataForSEO.</param>
    public string? Source(bool freeFirst = false) =>
        google.Configured && (freeFirst || DataForSeoKey is null or "sample") ? "google" : DataForSeoKey switch { null => null, "sample" => "sample", _ => "dataforseo" };

    public Task<JsonReport> Run(string url, string strategy, bool freeFirst = false) =>
        Source(freeFirst) == "google" ? google.Fetch(url, strategy) : LighthouseReport.Fetch(dataForSeo, url, strategy);
}
