using System.Collections.Concurrent;
using System.Net;
using System.Text;
using System.Text.Json;
using Seo.Api.Core;

namespace Seo.Api.Providers;

/// <summary>A source that refused us, and when we may ask it again.</summary>
public record SourcePause(DateTime Until, int Strikes);

/// <summary>
/// Free search suggestions from Google, YouTube, Bing and DuckDuckGo. None of these is an offered API, so every host is asked one
/// question at a time, answers are kept for 14 days, and a host that refuses is left alone for a while.
/// </summary>
[Service(ServiceLifetime.Singleton)]
public class Suggest(IHttpClientFactory http, Cache cache, ILogger<Suggest> log)
{
    public static readonly IReadOnlyDictionary<string, string> Names = new Dictionary<string, string>
    {
        ["google"] = "Google", ["youtube"] = "YouTube", ["bing"] = "Bing", ["duckduckgo"] = "DuckDuckGo", ["wikimedia"] = "Wikipedia",
    };
    static readonly TimeSpan Keep = TimeSpan.FromDays(14);
    readonly ConcurrentDictionary<string, (SemaphoreSlim Gate, DateTime[] Last)> hosts = new();

    /// <summary>Scales the wait between requests; tests set it to zero.</summary>
    public double Pace { get; set; } = 1;

    // YouTube suggestions come from Google's own host, so they share its pace, budget and pauses.
    public static string Host(string source) => source == "youtube" ? "google" : source;
    static (int GapMs, int Daily) Limits(string host) => host switch { "google" => (1500, 500), "bing" => (1500, 500), "duckduckgo" => (3000, 100), _ => (500, 1000) };

    static string Url(string source, string query, string language, string country)
    {
        var (q, hl, cc) = (Uri.EscapeDataString(query), Uri.EscapeDataString(language), Uri.EscapeDataString(country));
        return source switch
        {
            "bing" => $"https://api.bing.com/osjson.aspx?query={q}&market={hl.Split('-')[0]}-{cc.ToUpperInvariant()}",
            "duckduckgo" => $"https://duckduckgo.com/ac/?q={q}&type=list&kl={cc}-{hl.Split('-')[0]}",
            _ => $"https://suggestqueries.google.com/complete/search?client=firefox&ie=utf-8&oe=utf-8&hl={hl}&gl={cc}&q={q}{(source == "youtube" ? "&ds=yt" : "")}",
        };
    }

    /// <summary>The phrases a source completes this query with, or null when the source can't be asked right now.</summary>
    public async Task<List<string>?> Ask(string source, string query, string language, string country, CancellationToken stop = default)
    {
        var key = Cache.Public("suggest", new { source, query, language, country });
        if (await cache.Get<List<string>>(key) is { } hit) return hit;
        if (await Fetch(Host(source), Url(source, query, language, country), stop) is not { } answer) return null;
        if (Parse(answer.Body) is not { } phrases)
        {
            await Refuse(Host(source), null);
            return null;
        }
        await cache.Set(key, phrases, Keep);
        return phrases;
    }

    /// <summary>The shared shape is <c>["query", ["first", "second"], ...]</c>. Null means it was something else, such as a block page.</summary>
    public static List<string>? Parse(string body)
    {
        try
        {
            using var json = JsonDocument.Parse(body);
            var root = json.RootElement;
            if (root.ValueKind != JsonValueKind.Array || root.GetArrayLength() < 2 || root[1].ValueKind != JsonValueKind.Array) return null;
            return root[1].EnumerateArray().Where(e => e.ValueKind == JsonValueKind.String).Select(e => KeywordData.Normalize(e.GetString()!))
                .Where(s => s.Length is > 0 and <= 200).ToList();
        }
        catch (JsonException) { return null; }
    }

    public async Task<SourcePause?> Paused(string host) =>
        await cache.Get<SourcePause>($"suggest:pause:{host}") is { } pause && pause.Until > DateTime.UtcNow ? pause : null;

    async Task Refuse(string host, TimeSpan? asked)
    {
        var strikes = (await cache.Get<SourcePause>($"suggest:pause:{host}"))?.Strikes + 1 ?? 1;
        var wait = strikes switch { 1 => TimeSpan.FromMinutes(30), 2 => TimeSpan.FromHours(2), _ => TimeSpan.FromHours(24) };
        if (asked > wait) wait = asked.Value;
        // Kept a day past its end so a second refusal counts as one.
        await cache.Set($"suggest:pause:{host}", new SourcePause(DateTime.UtcNow + wait, strikes), wait + TimeSpan.FromDays(1));
        log.LogWarning("{Host} refused a request; pausing it for {Wait}", host, wait);
    }

    record Used(int Count);
    public record Answer(HttpStatusCode Status, string Body);

    /// <summary>One polite request to a fixed host. Null when it is paused, over today's limit, refusing or not answering.</summary>
    public async Task<Answer?> Fetch(string host, string url, CancellationToken stop = default)
    {
        var (gap, daily) = Limits(host);
        var (gate, last) = hosts.GetOrAdd(host, _ => (new SemaphoreSlim(1), [DateTime.MinValue]));
        await gate.WaitAsync(stop);
        try
        {
            if (await Paused(host) is not null) return null;
            var counter = $"suggest:used:{host}:{DateTime.UtcNow:yyyy-MM-dd}";
            var used = (await cache.Get<Used>(counter))?.Count ?? 0;
            if (used >= daily) return null;
            var wait = last[0].AddMilliseconds((gap + Random.Shared.Next(gap / 2)) * Pace) - DateTime.UtcNow;
            if (wait > TimeSpan.Zero) await Task.Delay(wait, stop);
            await cache.Set(counter, new Used(used + 1), TimeSpan.FromDays(2));
            using var limit = CancellationTokenSource.CreateLinkedTokenSource(stop);
            limit.CancelAfter(TimeSpan.FromSeconds(10));
            try
            {
                using var request = new HttpRequestMessage(HttpMethod.Get, url);
                request.Headers.TryAddWithoutValidation("User-Agent", "SEO-Center/1.0");
                using var response = await http.CreateClient().SendAsync(request, limit.Token);
                var status = response.StatusCode;
                if (status is HttpStatusCode.TooManyRequests or HttpStatusCode.Forbidden or HttpStatusCode.ServiceUnavailable)
                {
                    await Refuse(host, response.Headers.RetryAfter?.Delta);
                    return null;
                }
                if (status == HttpStatusCode.NotFound) return new(status, "");
                if (!response.IsSuccessStatusCode) return null;
                var bytes = await response.Content.ReadAsByteArrayAsync(limit.Token);
                return new(status, Decode(bytes, response.Content.Headers.ContentType?.CharSet));
            }
            catch (Exception e) when (e is HttpRequestException || e is OperationCanceledException && !stop.IsCancellationRequested) { return null; }
            finally { last[0] = DateTime.UtcNow; }
        }
        finally { gate.Release(); }
    }

    // UTF-8 unless the answer clearly says otherwise, so Bangla letters stay whole.
    static string Decode(byte[] bytes, string? charset)
    {
        if (charset?.Trim('"') is { Length: > 0 } name && name.Equals("iso-8859-1", StringComparison.OrdinalIgnoreCase)) return Encoding.Latin1.GetString(bytes);
        return Encoding.UTF8.GetString(bytes).TrimStart('\uFEFF');
    }
}
