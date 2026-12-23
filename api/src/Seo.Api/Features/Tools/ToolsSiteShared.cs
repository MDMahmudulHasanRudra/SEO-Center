using System.Net.Sockets;
using System.Text;
using Seo.Api.Core;
using Seo.Api.Crawl;

namespace Seo.Api.Features.Tools;

/// <summary>So one person can't turn the site tools into a hammer against somebody's website.</summary>
[Service(ServiceLifetime.Singleton)]
public class ToolsSiteLimit
{
    public const int PerMinute = 20;
    readonly Dictionary<string, Queue<DateTime>> runs = [];

    public bool Take(string userId)
    {
        lock (runs)
        {
            if (!runs.TryGetValue(userId, out var mine)) runs[userId] = mine = new();
            while (mine.Count > 0 && mine.Peek() < DateTime.UtcNow.AddMinutes(-1)) mine.Dequeue();
            if (mine.Count >= PerMinute) return false;
            mine.Enqueue(DateTime.UtcNow);
            return true;
        }
    }
}

/// <summary>A reason a person should read, instead of an error code.</summary>
public class ToolsSiteProblem(string message) : Exception(message);

/// <summary>What the site tools answer when they can't run at all.</summary>
public record ToolsSiteFail(string Message) { public bool Ok => false; }

public record Fetched(int Status, string Url, byte[] Body, bool Cut, string ContentType, string? CharSet, string? RobotsHeader, string? LinkHeader, DateTimeOffset? LastModified, string? Location, bool Challenged, string? Error)
{
    public bool Good => Error is null && Status is >= 200 and < 300;
    public bool Blocked => PageReader.Classify(Status, Challenged, Text[..Math.Min(Text.Length, 4000)]) == "blocked";
    public bool Html => ContentType.Contains("html", StringComparison.OrdinalIgnoreCase);
    string? text;
    public string Text
    {
        get
        {
            if (text is not null) return text;
            var encoding = Encoding.UTF8;
            try { if (CharSet is { Length: > 0 } name) encoding = Encoding.GetEncoding(name); }
            catch (ArgumentException) { }
            return text = encoding.GetString(Body).TrimStart('\uFEFF');
        }
    }
}

/// <summary>The one way these tools reach the web: public addresses only, with a time and a size limit.</summary>
[Service]
public class ToolsSiteFetch(PublicWeb web, ToolsSiteLimit limit)
{
    public const int Page = 3 * 1024 * 1024;

    /// <summary>Counts one run against the person, then checks what they typed.</summary>
    public async Task<string> Start(Ctx ctx, string input)
    {
        Count(ctx);
        try { return await web.StartUrl(input); }
        catch (AppError e) { throw new ToolsSiteProblem(e.Code == "CRAWL_TARGET_BLOCKED" ? "That address is not on the public internet, so we can't check it." : e.Message); }
        catch (ArgumentException) { throw new ToolsSiteProblem("Enter a valid website address."); }
    }

    public void Count(Ctx ctx)
    {
        if (!limit.Take(ctx.UserId)) throw new ToolsSiteProblem("That is a lot of checks in one minute. Wait a moment and try again.");
    }

    public async Task<Fetched> Get(string url, int max = Page, bool follow = true, CancellationToken stop = default)
    {
        Fetched Failed(string why) => new(0, url, [], false, "", null, null, null, null, null, false, why);
        try
        {
            HttpResponseMessage response;
            var final = url;
            if (follow)
            {
                if (await web.Follow(url, TimeSpan.FromSeconds(10)).WaitAsync(stop) is not { } got) return Failed("It redirects in a loop, or too many times.");
                (response, final) = got;
            }
            else response = await web.Send(url, timeout: TimeSpan.FromSeconds(10), stop: stop);
            using var held = response;
            var body = await PublicWeb.Bytes(response, max + 1, stop: stop) ?? [];
            string? Header(string name) => response.Headers.TryGetValues(name, out var v) ? string.Join(", ", v) : null;
            return new((int)response.StatusCode, final, body.Length > max ? body[..max] : body, body.Length > max,
                response.Content.Headers.ContentType?.MediaType ?? "", response.Content.Headers.ContentType?.CharSet?.Trim('"'), Header("X-Robots-Tag"), Header("Link"),
                response.Content.Headers.LastModified, response.Headers.Location is { } to && Uri.TryCreate(new Uri(final), to, out var next) ? next.AbsoluteUri : null, Header("cf-mitigated") is not null, null);
        }
        catch (OperationCanceledException) { return Failed("The site took too long to answer."); }
        catch (Exception e) when (e is HttpRequestException or IOException or SocketException or AppError or InvalidDataException or UriFormatException)
        {
            return Failed(e is AppError || e.InnerException is AppError ? "That address is not on the public internet." : "We couldn't connect to the site.");
        }
    }

    /// <summary>A page to read, or the reason there is none.</summary>
    public async Task<Fetched> ReadPage(string url)
    {
        var page = await Get(url);
        if (page.Error is { } why) throw new ToolsSiteProblem(why);
        if (page.Blocked) throw new ToolsSiteProblem($"The site blocked our check (answer {page.Status}). Its firewall may also block search and AI bots.");
        if (!page.Good) throw new ToolsSiteProblem($"That page answered with error {page.Status}, so there is nothing to check.");
        return page;
    }

    public static string Origin(string url) => new Uri(url).GetLeftPart(UriPartial.Authority);
}
