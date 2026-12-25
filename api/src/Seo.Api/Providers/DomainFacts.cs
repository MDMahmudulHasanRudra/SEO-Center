using System.Collections.Concurrent;
using System.Globalization;
using System.Net;
using System.Text.Json;
using System.Text.Json.Nodes;
using Seo.Api.Core;
using Seo.Api.Crawl;
using Seo.Api.Integrations;

namespace Seo.Api.Providers;

/// <summary>One card's answer. A failure is a sentence, never an exception, so cards stand or fall alone.</summary>
public record Card<T>(bool Ok, string? Message, T? Data, DateTime? CheckedAt) where T : class;

public record DomainRecord(string Domain, bool Found, string? Registrar, string? Registered, string? Expires, string? Changed);
/// <param name="Spf">Null when the lookup failed; false when there is no record.</param>
public record DnsFacts(string Domain, bool Exists, List<string>? Addresses, List<string>? NameServers, string? DnsHost, string? Network, List<string>? Mail, string? MailProvider, bool? Spf, bool? Dmarc, string? DmarcPolicy);
public record Point(string Date, double Value);
public record Popularity(int? Rank, List<Point> History);
public record PageRank(string Site, string Domain, bool Found, double? Score, long? Position, long? ReferringDomains, List<Point> History);
public record Archive(string? FirstSeen, int Years, string? Url);
public record Subdomains(List<string> Names, int Total, bool Partial);
public record Technology(string Url, int Status, List<SiteTool> Tools);

/// <summary>
/// Free public facts about any website. Each answer is kept a day or more, and calls to one service are spaced out.
/// </summary>
[Service(ServiceLifetime.Singleton)]
public class DomainFacts(IHttpClientFactory http, PublicWeb web, Cache cache, IConfiguration config, ILogger<DomainFacts> log)
{
    public const string Agent = "SeoCenter/1.0";
    static readonly TimeSpan Day = TimeSpan.FromDays(1), Week = TimeSpan.FromDays(7);

    /// <summary>What a person should read when a source can't answer.</summary>
    class SourceError(string message) : Exception(message);

    async Task<Card<T>> Answer<T>(string area, string source, string domain, TimeSpan keep, Func<Task<T>> load) where T : class
    {
        var key = Cache.Public("domain-" + area, domain);
        if (await cache.Get<Card<T>>(key) is { } hit) return hit;
        var card = await Try(source, async () => new Card<T>(true, null, await load(), DateTime.UtcNow));
        if (card.Ok) await cache.Set(key, card, keep);
        return card;
    }

    async Task<Card<T>> Try<T>(string source, Func<Task<Card<T>>> load) where T : class
    {
        try { return await load(); }
        catch (SourceError e) { return new(false, e.Message, null, null); }
        catch (AppError e) { return new(false, e.Message, null, null); }
        catch (OperationCanceledException) { return new(false, $"{source} took too long to answer. Try again in a minute.", null, null); }
        catch (Exception e) when (e is HttpRequestException or IOException) { return new(false, $"Couldn't reach {source} just now. Try again in a minute.", null, null); }
        catch (Exception e)
        {
            log.LogWarning(e, "Unreadable answer from {Source}", source);
            return new(false, $"{source} gave an answer we didn't understand. Try again later.", null, null);
        }
    }

    // ---- Pacing: requests to one host start a minimum time apart; a host that says "slow down" is left alone. Hosts don't wait on each other.
    readonly ConcurrentDictionary<string, (DateTime Next, DateTime Paused)> pace = new();

    async Task Turn(string host, string source)
    {
        var gap = TimeSpan.FromMilliseconds(host switch { "api.certspotter.com" => 2000, "tranco-list.eu" => 1100, "web.archive.org" or "rdap.org" => 1000, "openpagerank.keywordseverywhere.com" => 500, _ => 0 });
        DateTime start;
        lock (pace)
        {
            var (next, paused) = pace.GetValueOrDefault(host);
            var now = DateTime.UtcNow;
            if (paused > now) throw new SourceError($"{source} asked us to slow down. Try again in {Math.Ceiling((paused - now).TotalMinutes)} minutes.");
            start = next > now ? next : now;
            if (start - now > TimeSpan.FromSeconds(20)) throw new SourceError($"Too many lookups are waiting for {source}. Try again in a minute.");
            pace[host] = (start + gap, paused);
        }
        if (start - DateTime.UtcNow is var wait && wait > TimeSpan.Zero) await Task.Delay(wait);
    }

    async Task<HttpResponseMessage> Get(string source, string url, int seconds = 12, string? accept = null)
    {
        var host = new Uri(url).Host;
        await Turn(host, source);
        using var request = new HttpRequestMessage(HttpMethod.Get, url);
        request.Headers.TryAddWithoutValidation("User-Agent", Agent);
        if (accept is not null) request.Headers.TryAddWithoutValidation("Accept", accept);
        using var limit = new CancellationTokenSource(TimeSpan.FromSeconds(seconds));
        var response = await http.CreateClient("domainfacts").SendAsync(request, limit.Token);
        if (response.StatusCode == HttpStatusCode.TooManyRequests)
        {
            var back = response.Headers.RetryAfter?.Delta ?? TimeSpan.FromMinutes(host == "api.certspotter.com" ? 60 : 2);
            lock (pace) pace[host] = (default, DateTime.UtcNow + back);
            response.Dispose();
            throw new SourceError($"{source} allows only a few free lookups and we've reached the limit. Try again later.");
        }
        return response;
    }

    async Task<JsonNode> Json(string source, string url, int seconds = 12, string? accept = null)
    {
        using var response = await Get(source, url, seconds, accept);
        if (!response.IsSuccessStatusCode) throw new SourceError($"{source} is not answering properly right now. Try again later.");
        return JsonNode.Parse(await response.Content.ReadAsStringAsync()) ?? throw new SourceError($"{source} sent an empty answer. Try again later.");
    }

    static string? Str(JsonNode? node) => node is JsonValue v && v.TryGetValue(out string? s) ? s : null;

    // ---- Domain names

    /// <summary>The part someone registers: example.co.uk for blog.example.co.uk.</summary>
    // shortcut: knows the common two-part endings, not the whole public suffix list; a rare one reads as "not registered".
    public static string Registrable(string host)
    {
        var parts = host.Split('.');
        var take = parts.Length >= 3 && parts[^1].Length == 2 && parts[^2] is "co" or "com" or "org" or "net" or "gov" or "ac" or "edu" ? 3 : 2;
        return string.Join('.', parts.TakeLast(take));
    }

    // ---- Registration (RDAP)

    public Task<Card<DomainRecord>> Registration(string host)
    {
        var domain = Registrable(host);
        return Answer("rdap", "The domain registry", domain, Week, async () =>
        {
            using var response = await Get("The domain registry", $"https://rdap.org/domain/{domain}", accept: "application/rdap+json");
            if (response.StatusCode == HttpStatusCode.NotFound) return new DomainRecord(domain, false, null, null, null, null);
            if (!response.IsSuccessStatusCode) throw new SourceError("The domain registry is not answering right now. Try again later.");
            return ReadRdap(domain, JsonNode.Parse(await response.Content.ReadAsStringAsync())!);
        });
    }

    public static DomainRecord ReadRdap(string domain, JsonNode body)
    {
        string? Event(string action) => (body["events"] as JsonArray)?.FirstOrDefault(e => Str(e?["eventAction"]) == action) is { } found && Str(found["eventDate"]) is { Length: >= 10 } date ? date[..10] : null;
        var registrar = (body["entities"] as JsonArray)?.FirstOrDefault(e => (e?["roles"] as JsonArray)?.Any(r => Str(r) == "registrar") == true);
        // The name is in a vCard: ["vcard", [["fn", {}, "text", "Name"], ...]]
        var name = ((registrar?["vcardArray"] as JsonArray)?.ElementAtOrDefault(1) as JsonArray)?.OfType<JsonArray>().FirstOrDefault(p => p.Count > 3 && Str(p[0]) == "fn")?[3];
        return new(domain, true, Str(name), Event("registration"), Event("expiration"), Event("last changed"));
    }

    // ---- DNS over HTTPS

    public Task<Card<DnsFacts>> Dns(string host)
    {
        var domain = Registrable(host);
        return Answer("dns", "The DNS service", host, Day, async () =>
        {
            // Null: that one question failed. The rest still count.
            async Task<(int Status, List<string> Data)?> Ask(string name, string type, int number)
            {
                try
                {
                    var body = await Json("The DNS service", $"https://cloudflare-dns.com/dns-query?name={name}&type={type}", 8, "application/dns-json");
                    var status = (int)body["Status"]!;
                    if (status is not (0 or 3)) return null;
                    return (status, (body["Answer"] as JsonArray)?.Where(a => (int?)a?["type"] == number).Select(a => Str(a!["data"]) ?? "").ToList() ?? []);
                }
                catch (Exception e) when (e is SourceError or HttpRequestException or OperationCanceledException or JsonException) { return null; }
            }
            var a = Ask(host, "A", 1);
            var aaaa = Ask(host, "AAAA", 28);
            var ns = Ask(domain, "NS", 2);
            var mx = Ask(domain, "MX", 15);
            var txt = Ask(domain, "TXT", 16);
            var dmarc = Ask("_dmarc." + domain, "TXT", 16);
            await Task.WhenAll(a, aaaa, ns, mx, txt, dmarc);
            if (a.Result is null && ns.Result is null) throw new SourceError("The DNS service is not answering right now. Try again later.");
            if (a.Result is { Status: 3 }) return new DnsFacts(host, false, null, null, null, null, null, null, null, null, null);

            var addresses = a.Result?.Data.Concat(aaaa.Result?.Data ?? []).ToList();
            var servers = ns.Result?.Data.Select(Name).Order().ToList();
            var mail = mx.Result?.Data.Select(r => Name(r.Split(' ')[^1])).Where(n => n != "").ToList();
            var spf = txt.Result?.Data.Select(Text).Any(t => t.StartsWith("v=spf1", StringComparison.OrdinalIgnoreCase));
            var policy = dmarc.Result?.Data.Select(Text).FirstOrDefault(t => t.StartsWith("v=DMARC1", StringComparison.OrdinalIgnoreCase));
            string? network = null;
            // Who owns the address is a bonus: a failure here leaves it blank.
            if (a.Result?.Data.FirstOrDefault() is { } first && IPAddress.TryParse(first, out var ip) && PublicWeb.IsPublic(ip))
                try { network = Str((await Json("The address registry", $"https://rdap.org/ip/{ip}", 6, "application/rdap+json"))["name"]); }
                catch (Exception e) when (e is SourceError or HttpRequestException or OperationCanceledException or JsonException) { }
            return new DnsFacts(host, true, addresses, servers, DnsHost(servers), network, mail, MailProvider(mail), spf,
                dmarc.Result is null ? null : policy is not null,
                policy?.Split(';').Select(p => p.Trim()).FirstOrDefault(p => p.StartsWith("p=", StringComparison.OrdinalIgnoreCase))?[2..].ToLowerInvariant());
        });
        static string Name(string record) => record.TrimEnd('.').ToLowerInvariant();
        static string Text(string record) => record.Replace("\" \"", "").Trim('"');
    }

    static string? Known(IEnumerable<string>? names, (string Part, string Name)[] table) =>
        names is null ? null : table.FirstOrDefault(t => names.Any(n => n.Contains(t.Part))).Name;

    static string? DnsHost(List<string>? servers) => Known(servers,
    [
        (".ns.cloudflare.com", "Cloudflare"), ("awsdns", "Amazon Route 53"), (".googledomains.com", "Google"), (".google.com", "Google"), ("azure-dns", "Microsoft Azure"),
        ("domaincontrol.com", "GoDaddy"), ("registrar-servers.com", "Namecheap"), ("dns-parking.com", "Hostinger"), ("digitalocean.com", "DigitalOcean"), ("vercel-dns", "Vercel"),
        ("nsone.net", "NS1"), ("wixdns.net", "Wix"), ("bluehost.com", "Bluehost"), ("hostgator.com", "HostGator"), ("ovh.net", "OVH"), ("hetzner", "Hetzner"),
    ]);

    static string? MailProvider(List<string>? mail) => Known(mail,
    [
        ("google.com", "Google Workspace (Gmail)"), ("googlemail.com", "Google Workspace (Gmail)"), ("outlook.com", "Microsoft 365"), ("zoho", "Zoho Mail"), ("protonmail", "Proton Mail"),
        ("secureserver.net", "GoDaddy"), ("privateemail.com", "Namecheap"), ("hostinger", "Hostinger"), ("yandex", "Yandex"), ("messagingengine.com", "Fastmail"),
        ("pphosted.com", "Proofpoint"), ("mimecast", "Mimecast"), ("mx.cloudflare.net", "Cloudflare forwarding"),
    ]);

    // ---- Popularity (Tranco)

    public Task<Card<Popularity>> Popular(string host) => Answer("tranco", "Tranco", host, Day, async () =>
        ReadTranco(await Json("Tranco", $"https://tranco-list.eu/api/ranks/domain/{host}")));

    public static Popularity ReadTranco(JsonNode body)
    {
        var history = (body["ranks"] as JsonArray ?? throw new SourceError("Tranco gave an answer we didn't understand."))
            .Select(r => new Point(Str(r!["date"])!, (double)r["rank"]!)).OrderBy(p => p.Date, StringComparer.Ordinal).ToList();
        return new(history.Count == 0 ? null : (int)history[^1].Value, history);
    }

    // ---- First seen (Wayback Machine)

    public Task<Card<Archive>> FirstSeen(string host) => Answer("wayback", "The Internet Archive", host, Week, async () =>
    {
        var url = $"https://web.archive.org/cdx/search/cdx?url={host}&output=json&fl=timestamp&collapse=timestamp:4&limit=60";
        var response = await Get("The Internet Archive", url, 20);
        // It is often briefly offline; one more try usually works.
        if (response.StatusCode >= HttpStatusCode.InternalServerError) { response.Dispose(); response = await Get("The Internet Archive", url, 20); }
        using (response)
        {
            if (!response.IsSuccessStatusCode) throw new SourceError("The Internet Archive is busy or offline right now. Try again later.");
            var text = await response.Content.ReadAsStringAsync();
            return ReadWayback(host, string.IsNullOrWhiteSpace(text) ? new JsonArray() : JsonNode.Parse(text)!.AsArray());
        }
    });

    public static Archive ReadWayback(string host, JsonArray rows)
    {
        var stamps = rows.Skip(1).Select(r => Str(r![0])!).Order(StringComparer.Ordinal).ToList();
        if (stamps.Count == 0) return new(null, 0, null);
        var first = DateTime.ParseExact(stamps[0][..8], "yyyyMMdd", CultureInfo.InvariantCulture).ToString("yyyy-MM-dd", CultureInfo.InvariantCulture);
        return new(first, stamps.Count, $"https://web.archive.org/web/{stamps[0]}/{host}");
    }

    // ---- Subdomains (Cert Spotter)

    public Task<Card<Subdomains>> Subdomains(string host) => Answer("certspotter", "Cert Spotter", host, Week, async () =>
    {
        var names = new SortedSet<string>(StringComparer.Ordinal);
        var after = "";
        // The free allowance is small: three pages, then say the list is partial.
        for (var page = 0; page < 3; page++)
        {
            JsonArray items;
            try { items = (await Json("Cert Spotter", $"https://api.certspotter.com/v1/issuances?domain={host}&include_subdomains=true&expand=dns_names{after}")).AsArray(); }
            catch (SourceError) when (page > 0) { break; }
            if (items.Count == 0) return Listed(false);
            foreach (var name in items.SelectMany(i => i?["dns_names"] as JsonArray ?? []).Select(Str))
                if (name?.ToLowerInvariant() is { } n && n.EndsWith("." + host) && !n.StartsWith("*.") && n != "www." + host) names.Add(n);
            after = "&after=" + Uri.EscapeDataString(Str(items[^1]!["id"])!);
        }
        return Listed(true);
        Subdomains Listed(bool partial) => new(names.Take(200).ToList(), names.Count, partial);
    });

    // ---- Technology (our own matcher on the home page)

    public Task<Card<Technology>> Technology(string host) => Answer("tech", "The website", host, Day, async () =>
    {
        var found = await web.Follow($"https://{host}/", TimeSpan.FromSeconds(12)) ?? throw new SourceError("The website redirected too many times.");
        using var response = found.Response;
        var headers = string.Join('\n', response.Headers.Concat(response.Content.Headers).SelectMany(h => h.Value.Select(v => $"{h.Key}: {v}")));
        var tools = DomainFactsTech.Match(headers, await PublicWeb.Text(response, 1_500_000));
        // An error or bot-check page says little about the site behind it, so it isn't kept.
        if (!response.IsSuccessStatusCode) throw new SourceError($"The website answered with an error ({(int)response.StatusCode}), so we couldn't look at its home page. Some sites turn automated visitors away.");
        return new Technology(found.Url, (int)response.StatusCode, tools);
    });

    // ---- Link score (Open PageRank)

    /// <summary>One request for all the sites, and only for those not already kept.</summary>
    public Task<Card<List<PageRank>>> PageRanks(IReadOnlyList<string> hosts) => Try("Open PageRank", async () =>
    {
        if (config["OpenPageRank:ApiKey"]?.Trim() is not { Length: > 0 } key) return new Card<List<PageRank>>(false, "Connect Open PageRank to see this.", null, null);
        var known = new Dictionary<string, Card<PageRank>>();
        foreach (var host in hosts)
            if (await cache.Get<Card<PageRank>>(Cache.Key("domain-opr", host)) is { } hit) known[host] = hit;
        var missing = hosts.Where(h => !known.ContainsKey(h)).ToList();
        if (missing.Count > 0)
        {
            await Turn(new Uri(OpenPageRank.Base).Host, "Open PageRank");
            var client = http.CreateClient("domainfacts");
            using var limit = new CancellationTokenSource(TimeSpan.FromSeconds(15));
            using var request = OpenPageRank.Request(HttpMethod.Post, "domains/bulk", key);
            request.Content = System.Net.Http.Json.JsonContent.Create(new { domains = missing, include_history = true });
            using var response = await client.SendAsync(request, limit.Token);
            if (!response.IsSuccessStatusCode)
            {
                var (message, fix) = await OpenPageRank.Refusal(client, response, limit.Token);
                throw new SourceError($"{message} {fix}");
            }
            var body = JsonNode.Parse(await response.Content.ReadAsStringAsync(limit.Token))!;
            foreach (var host in missing)
            {
                var card = new Card<PageRank>(true, null, ReadPageRank(host, body), DateTime.UtcNow);
                known[host] = card;
                await cache.Set(Cache.Key("domain-opr", host), card, Day);
            }
        }
        return new(true, null, hosts.Select(h => known[h].Data!).ToList(), known.Values.Min(c => c.CheckedAt));
    });

    public static PageRank ReadPageRank(string host, JsonNode body)
    {
        var results = body["results"] as JsonArray ?? throw new SourceError("Open PageRank gave an answer we didn't understand.");
        // The service answers for the registered domain, so a subdomain is matched to its parent.
        var item = results.FirstOrDefault(r => Str(r?["domain"]) == host) ?? results.FirstOrDefault(r => Str(r?["domain"]) is { } d && host.EndsWith("." + d));
        if (item is null || (bool?)item["found"] != true) return new(host, Str(item?["domain"]) ?? host, false, null, null, null, []);
        var history = (item["history"] as JsonArray)?.Where(h => h?["open_page_rank"] is not null).Select(h => new Point(Str(h!["date"])!, (double)h["open_page_rank"]!)).TakeLast(36).ToList() ?? [];
        return new(host, Str(item["domain"])!, true, (double?)item["open_page_rank"], (long?)item["rank"], (long?)item["referring_domains"], history);
    }
}
