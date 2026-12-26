using System.Collections.Concurrent;
using DnsClient;
using DnsClient.Protocol;
using Seo.Api.Core;

namespace Seo.Api.Autopilot;

/// <summary>What a mail domain says about itself: where its mail goes, and whether others can tell its mail is real.</summary>
[Service(ServiceLifetime.Singleton)]
public class MailDns
{
    /// <summary>(name, "MX" | "TXT" | "A"). Empty when there is nothing, null when the question could not be asked. Tests replace it.</summary>
    public Func<string, string, CancellationToken, Task<string[]?>> Query { get; set; }
    readonly ConcurrentDictionary<(string, string), (DateTime Until, string[] Records)> known = new();

    public MailDns()
    {
        var client = new Lazy<LookupClient>(() => new(new LookupClientOptions { Timeout = TimeSpan.FromSeconds(4), Retries = 1, UseCache = true }));
        Query = async (name, type, stop) =>
        {
            try
            {
                var answer = await client.Value.QueryAsync(name, type switch { "MX" => QueryType.MX, "TXT" => QueryType.TXT, _ => QueryType.A }, cancellationToken: stop);
                if (answer.HasError) return answer.Header.ResponseCode == DnsHeaderResponseCode.NotExistentDomain ? [] : null;
                return type switch
                {
                    "MX" => answer.Answers.MxRecords().OrderBy(r => r.Preference).Select(r => r.Exchange.Value.TrimEnd('.')).ToArray(),
                    "TXT" => answer.Answers.TxtRecords().Select(r => string.Concat(r.Text)).ToArray(),
                    _ => answer.Answers.ARecords().Select(r => r.Address.ToString()).ToArray(),
                };
            }
            catch (Exception e) when (e is DnsResponseException or ArgumentException or InvalidOperationException) { return null; }
        };
    }

    public async Task<string[]?> Records(string name, string type, CancellationToken stop)
    {
        var key = (name.ToLowerInvariant(), type);
        if (known.TryGetValue(key, out var hit) && hit.Until > DateTime.UtcNow) return hit.Records;
        var found = await Query(key.Item1, type, stop);
        // Short, so that a record the owner has just added is soon seen.
        if (found is not null) known[key] = (DateTime.UtcNow.AddMinutes(10), found);
        return found;
    }

    /// <summary>Whether a domain takes mail. Without an MX record the address record counts; an empty MX (".") means never.</summary>
    public async Task<bool?> TakesMail(string domain, CancellationToken stop)
    {
        var mx = await Records(domain, "MX", stop);
        if (mx is null) return null;
        if (mx.Length > 0) return mx.Any(x => x is not ("" or "."));
        return await Records(domain, "A", stop) is { } a ? a.Length > 0 : null;
    }

    // The names the common mail services sign under. A domain may use another, so not finding one proves nothing.
    static readonly string[] Selectors = ["default", "google", "selector1", "selector2", "zoho", "zmail", "mail", "dkim", "k1", "s1", "s2", "smtp", "x"];

    /// <summary>SPF, DKIM and DMARC of the sender's domain. Problem names the record to add; a warning alone leaves Ok true.</summary>
    public async Task<(bool Ok, string? Problem)> Check(string domain, string provider, string address, CancellationToken stop)
    {
        var root = await Records(domain, "TXT", stop);
        var dmarc = await Records("_dmarc." + domain, "TXT", stop);
        // A subdomain without its own rule uses the one of the main domain.
        var labels = domain.Split('.');
        if (dmarc?.Any(IsDmarc) == false && labels.Length > 2) dmarc = await Records("_dmarc." + string.Join('.', labels.TakeLast(labels[^2].Length <= 3 ? 3 : 2)), "TXT", stop);
        if (root is null || dmarc is null) return (false, $"We couldn't check the settings of {domain} just now. We will try again.");
        var problems = new List<string>();
        var spf = root.Count(t => t.StartsWith("v=spf1", StringComparison.OrdinalIgnoreCase));
        var wanted = provider switch { "gmail" => "v=spf1 include:_spf.google.com ~all", "zoho" => "v=spf1 include:zoho.com ~all", "yandex" => "v=spf1 include:_spf.yandex.net ~all", _ => "v=spf1 a mx ~all" };
        if (spf == 0) problems.Add($"SPF is missing. Where your domain is managed, add a TXT record with the name {domain} and the value: {wanted}");
        if (spf > 1) problems.Add($"{domain} has {spf} SPF records, so none counts. Keep one TXT record that starts with v=spf1.");
        if (!dmarc.Any(IsDmarc)) problems.Add($"DMARC is missing. Add a TXT record with the name _dmarc.{domain} and the value: v=DMARC1; p=none; rua=mailto:{address}");
        if (problems.Count > 0) return (false, string.Join(" ", problems));
        foreach (var selector in Selectors)
            if ((await Records($"{selector}._domainkey.{domain}", "TXT", stop))?.Any(t => t.Contains("p=", StringComparison.Ordinal)) == true) return (true, null);
        return (true, $"We couldn't find a DKIM signature for {domain}. If your mail service offers DKIM (often under \"Email authentication\"), switch it on so your messages don't land in spam.");

        static bool IsDmarc(string t) => t.StartsWith("v=DMARC1", StringComparison.OrdinalIgnoreCase);
    }
}
