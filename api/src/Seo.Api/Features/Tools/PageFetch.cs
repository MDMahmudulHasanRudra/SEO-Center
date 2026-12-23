using System.Collections.Concurrent;
using System.Diagnostics;
using System.Net;
using System.Net.Sockets;
using Seo.Api.Core;
using Seo.Api.Crawl;

namespace Seo.Api.Features.Tools;

/// <summary>One step on the way to an address: what answered, and where it pointed next.</summary>
public record PageHop(string Url, int Status, string? Location, int Ms);

/// <summary>Where a chain ended. Problem is null when something answered that wasn't another redirect.</summary>
public sealed record PageChain(List<PageHop> Hops, HttpResponseMessage? Response, string? Problem) : IDisposable
{
    public string Url => Hops.Count == 0 ? "" : Hops[^1].Url;
    public int Status => Response is null ? 0 : (int)Response.StatusCode;
    public void Dispose() => Response?.Dispose();
}

/// <summary>So one person can't turn these tools into a way of hammering other sites through our server.</summary>
[Service(ServiceLifetime.Singleton)]
public class PageToolLimit
{
    readonly ConcurrentDictionary<(string, string), Queue<DateTime>> used = new();

    public bool Allow(string userId, string kind, int perMinute)
    {
        var queue = used.GetOrAdd((userId, kind), _ => new());
        lock (queue)
        {
            var now = DateTime.UtcNow;
            while (queue.TryPeek(out var first) && now - first >= TimeSpan.FromMinutes(1)) queue.Dequeue();
            if (queue.Count >= perMinute) return false;
            queue.Enqueue(now);
            return true;
        }
    }

    public const string Wait = "That's a lot of checks in one minute. Wait a moment and try again.";
}

public static class PageFetch
{
    public const int MaxRedirects = 10;
    public const int MaxHtml = 5_000_000;

    /// <summary>Follows redirects one at a time through PublicWeb, so every hop is checked for private addresses.</summary>
    public static async Task<PageChain> Chain(PublicWeb web, string url, HttpMethod method, TimeSpan each, CancellationToken stop)
    {
        var hops = new List<PageHop>();
        var seen = new HashSet<string>();
        while (true)
        {
            seen.Add(url);
            var watch = Stopwatch.StartNew();
            HttpResponseMessage response;
            try { response = await web.Send(url, timeout: each, method: method, stop: stop); }
            catch (Exception e) when (e is HttpRequestException or OperationCanceledException or AppError or IOException or UriFormatException or InvalidOperationException)
            {
                hops.Add(new(url, 0, null, (int)watch.ElapsedMilliseconds));
                return new(hops, null, ProblemOf(e));
            }
            var status = (int)response.StatusCode;
            var location = status is >= 300 and < 400 ? response.Headers.Location : null;
            var next = location is not null && Uri.TryCreate(new Uri(url), location, out var to) && to.Scheme is "http" or "https" ? to.AbsoluteUri : null;
            hops.Add(new(url, status, next ?? location?.OriginalString, (int)watch.ElapsedMilliseconds));
            if (location is null) return new(hops, response, null);
            response.Dispose();
            if (next is null) return new(hops, null, "bad-location");
            if (seen.Contains(next)) return new(hops, null, "loop");
            if (hops.Count > MaxRedirects) return new(hops, null, "too-many");
            url = next;
        }
    }

    static string ProblemOf(Exception error)
    {
        for (var e = error; e is not null; e = e.InnerException)
        {
            if (e is AppError) return "private";
            if (e is SocketException { SocketErrorCode: SocketError.HostNotFound or SocketError.NoData or SocketError.TryAgain }) return "dns";
            if (e is System.Security.Authentication.AuthenticationException) return "tls";
            if (e is OperationCanceledException) return "timeout";
        }
        return error is HttpRequestException { HttpRequestError: HttpRequestError.NameResolutionError } ? "dns" : "connect";
    }

    public static string Say(string problem) => problem switch
    {
        "dns" => "We couldn't find that website. Check the spelling.",
        "tls" => "The site's security certificate is broken, so browsers will warn visitors too.",
        "timeout" => "The site took too long to answer. Try again in a moment.",
        "private" => "That address is not on the public internet, so we don't open it.",
        "loop" => "The address redirects in a circle, so no browser can open it.",
        "too-many" => $"The address redirects more than {MaxRedirects} times.",
        "bad-location" => "The site redirects to something that isn't a web address.",
        _ => "We couldn't connect to the site. It may be down.",
    };

    /// <summary>A typed address in full form, or a sentence saying what is wrong with it.</summary>
    public static async Task<(string? Url, string? Message)> Typed(PublicWeb web, string input)
    {
        try { return (await web.StartUrl(input), null); }
        catch (AppError e) { return (null, e.Code == "CRAWL_TARGET_BLOCKED" ? Say("private") : e.Message); }
        catch (ArgumentException) { return (null, "Enter a valid website address."); }
    }

    /// <summary>The HTML of one page, or the reason a person can't be shown a result for it.</summary>
    public static async Task<(PageChain? Chain, string Html, string? Message)> Html(PublicWeb web, string input, CancellationToken stop)
    {
        var (url, wrong) = await Typed(web, input);
        if (url is null) return (null, "", wrong);
        var chain = await Chain(web, url, HttpMethod.Get, TimeSpan.FromSeconds(15), stop);
        if (chain.Response is not { } response) { chain.Dispose(); return (null, "", Say(chain.Problem!)); }
        var type = response.Content.Headers.ContentType?.MediaType;
        string html;
        try { html = await PublicWeb.Text(response, MaxHtml); }
        catch (Exception e) when (e is HttpRequestException or OperationCanceledException or IOException)
        {
            chain.Dispose();
            return (null, "", "The page started to arrive but never finished.");
        }
        var mitigated = response.Headers.Contains("cf-mitigated");
        var message = PageReader.Classify(chain.Status, mitigated, html[..Math.Min(html.Length, 4000)]) switch
        {
            "blocked" => "This site blocked our check, so we can't judge the page. It may still work fine for visitors.",
            "rate_limited" => "This site asked us to slow down. Try again in a few minutes.",
            _ when chain.Status >= 400 => $"The page answers with error {chain.Status}, so there is nothing to check. Visitors see the same error.",
            _ when type is not null && !type.Contains("html", StringComparison.OrdinalIgnoreCase) => "This address is a file, not a web page.",
            _ => null,
        };
        if (message is null) return (chain, html, null);
        chain.Dispose();
        return (null, "", message);
    }

    /// <summary>Runs work over a list a few at a time, and gentler on any one host.</summary>
    public static async Task<TOut[]> Gently<TIn, TOut>(IReadOnlyList<TIn> items, Func<TIn, string> host, Func<TIn, Task<TOut>> work, int total = 6, int perHost = 2)
    {
        using var all = new SemaphoreSlim(total);
        var hosts = new ConcurrentDictionary<string, SemaphoreSlim>(StringComparer.OrdinalIgnoreCase);
        return await Task.WhenAll(items.Select(async item =>
        {
            var one = hosts.GetOrAdd(host(item), _ => new(perHost));
            await one.WaitAsync();
            try
            {
                await all.WaitAsync();
                try { return await work(item); }
                finally { all.Release(); }
            }
            finally { one.Release(); }
        }));
    }
}
