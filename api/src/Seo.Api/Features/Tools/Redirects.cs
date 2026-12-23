using System.ComponentModel.DataAnnotations;
using System.Text.RegularExpressions;
using Seo.Api.Core;
using Seo.Api.Crawl;

namespace Seo.Api.Features.Tools;

public record RedirectCheckInput([property: Required, StringLength(2048)] string Url);
public record RedirectVariant(string Url, string? Final, int? Status, int Hops, string? Problem);
/// <summary>State is good, warn or info.</summary>
public record SafetyHeader(string Name, string State, string? Value, string Advice);
public record RedirectFinding(string State, string Text);

public partial class RedirectCheck(PublicWeb web, PageToolLimit limit)
{
    [GeneratedRegex(@"max-age\s*=\s*""?(\d+)", RegexOptions.IgnoreCase)] private static partial Regex MaxAge();
    [GeneratedRegex(@"\d+\.\d+")] private static partial Regex Version();

    /// <summary>The four spellings of one address: http and https, with and without www.</summary>
    public static string[] Variants(string url)
    {
        var uri = new Uri(url);
        var bare = Targets.WithoutWww(uri.IdnHost);
        // An IP address or a name without a dot has no www form.
        string[] hosts = uri.HostNameType == UriHostNameType.Dns && bare.Contains('.') ? [bare, "www." + bare] : [uri.Host];
        var port = uri.IsDefaultPort ? "" : ":" + uri.Port;
        return [.. from scheme in new[] { "http", "https" } from host in hosts select $"{scheme}://{host}{port}{uri.PathAndQuery}"];
    }

    public static List<RedirectFinding> Findings(IReadOnlyList<PageHop> hops, string? problem, IReadOnlyList<RedirectVariant> variants)
    {
        var found = new List<RedirectFinding>();
        void Add(string state, string text) => found.Add(new(state, text));
        if (problem is not null) Add("warn", PageFetch.Say(problem));
        else if (hops[^1].Status >= 400) Add("warn", $"The last address answers with error {hops[^1].Status}.");
        var redirects = hops.Count - 1;
        if (redirects > 1) Add("warn", $"It takes {redirects} redirects to get there. Point the first address straight at the last one.");
        if (hops.Any(h => h.Status is 302 or 303 or 307)) Add("warn", "A temporary redirect (302, 303 or 307) is used. If the move is for good, make it permanent (301 or 308) so Google follows it.");
        var answering = variants.Where(v => v.Problem is null && v.Status is >= 200 and < 300 && v.Final is not null).ToList();
        var ends = answering.Select(v => v.Final!).Distinct().ToList();
        if (ends.Count > 1) Add("warn", "The http, https, www and non-www versions end at different addresses. Google may treat them as copies. Redirect them all to one.");
        else if (ends.Count == 1 && !ends[0].StartsWith("https://")) Add("warn", "Visitors stay on http, which browsers mark as \"Not secure\". Turn on https and redirect http to it.");
        else if (ends.Count == 1 && answering.Count == variants.Count) Add("good", "Every version of the address ends at the same https address.");
        foreach (var v in variants.Where(v => v.Problem is not null || v.Status >= 400))
            Add("warn", $"{v.Url} doesn't work. Anyone who types it this way sees an error.");
        return found;
    }

    public static List<SafetyHeader> Headers(bool https, Func<string, string?> header)
    {
        var list = new List<SafetyHeader>();
        void Add(string name, bool good, string? value, string ok, string fix, string missing = "warn") => list.Add(new(name, good ? "good" : missing, value, good ? ok : fix));
        var hsts = header("Strict-Transport-Security");
        var age = hsts is not null && MaxAge().Match(hsts) is { Success: true } m && long.TryParse(m.Groups[1].Value, out var seconds) ? seconds : 0;
        Add("Strict-Transport-Security", https && age >= 31536000, hsts, "Browsers are told to always use https here.",
            !https ? "Turn on https first." : hsts is null ? "Add \"Strict-Transport-Security: max-age=31536000\" so browsers never try the unsafe http version." : "Raise max-age to at least 31536000 (one year).");
        var sniff = header("X-Content-Type-Options");
        Add("X-Content-Type-Options", sniff?.Trim().Equals("nosniff", StringComparison.OrdinalIgnoreCase) == true, sniff, "Browsers won't guess file types.", "Add \"X-Content-Type-Options: nosniff\".");
        var csp = header("Content-Security-Policy");
        var frame = header("X-Frame-Options");
        var framed = csp?.Contains("frame-ancestors", StringComparison.OrdinalIgnoreCase) == true;
        Add("Framing protection", framed || frame is not null, framed ? "frame-ancestors" : frame, "Other sites can't hide yours inside a frame.", "Add \"X-Frame-Options: SAMEORIGIN\" so other sites can't put yours in a hidden frame.");
        Add("Content-Security-Policy", csp is not null, csp is { Length: > 200 } ? csp[..200] + "…" : csp, "A rule limits where scripts may come from. We don't judge how strict it is.",
            "Optional but useful: it limits where scripts may load from. Ask a developer; a wrong rule can break the site.", "info");
        var referrer = header("Referrer-Policy");
        Add("Referrer-Policy", referrer is not null, referrer, "You chose what other sites learn when visitors click away.", "Browsers already use a safe default. Add \"Referrer-Policy: strict-origin-when-cross-origin\" to make it explicit.", "info");
        var software = string.Join(", ", new[] { header("Server"), header("X-Powered-By") }.Where(v => v is not null && Version().IsMatch(v)));
        if (software != "") list.Add(new("Software version", "info", software, "The server announces its version numbers. Hiding them gives attackers less to go on."));
        return list;
    }

    [Rpc("tools-page/checkRedirects")]
    public async Task<object> Check(Ctx ctx, RedirectCheckInput input)
    {
        if (!limit.Allow(ctx.UserId, "redirects", 15)) return new { Ok = false, Message = PageToolLimit.Wait };
        var (url, wrong) = await PageFetch.Typed(web, input.Url);
        if (url is null) return new { Ok = false, Message = wrong };
        using var all = new CancellationTokenSource(TimeSpan.FromSeconds(45));
        using var chain = await PageFetch.Chain(web, url, HttpMethod.Get, TimeSpan.FromSeconds(10), all.Token);
        var variants = await PageFetch.Gently(Variants(url), v => new Uri(v).Host, async v =>
        {
            using var end = await PageFetch.Chain(web, v, HttpMethod.Get, TimeSpan.FromSeconds(10), all.Token);
            return new RedirectVariant(v, end.Response is null ? null : end.Url, end.Response is null ? null : end.Status, end.Hops.Count - 1, end.Problem);
        });
        string? Header(string name) => chain.Response is { } r && (r.Headers.TryGetValues(name, out var values) || r.Content.Headers.TryGetValues(name, out values)) ? string.Join(", ", values) : null;
        return new
        {
            Ok = true, chain.Hops, Final = chain.Response is null ? null : chain.Url, Findings = Findings(chain.Hops, chain.Problem, variants), Variants = variants,
            Headers = chain.Response is null ? [] : Headers(chain.Url.StartsWith("https://"), Header),
        };
    }
}
