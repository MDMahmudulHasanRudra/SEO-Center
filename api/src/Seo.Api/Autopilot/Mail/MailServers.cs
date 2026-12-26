using System.Net;
using System.Net.Sockets;
using System.Security.Authentication;
using System.Xml.Linq;
using MailKit;
using MailKit.Net.Imap;
using MailKit.Net.Smtp;
using MailKit.Security;
using Seo.Api.Core;
using Seo.Api.Crawl;

namespace Seo.Api.Autopilot;

public record MailEndpoint(string Host, int Port);

/// <summary>Where the common services have their mail servers, and how to reach any of them safely.</summary>
[Service(ServiceLifetime.Singleton)]
public class MailServers(PublicWeb web, MailDns dns)
{
    public static string Domain(string address) => address[(address.LastIndexOf('@') + 1)..].ToLowerInvariant();

    static readonly Dictionary<string, (string Smtp, string Imap)> Presets = new()
    {
        ["gmail"] = ("smtp.gmail.com", "imap.gmail.com"),
        ["zoho"] = ("smtppro.zoho.com", "imappro.zoho.com"),
        ["yandex"] = ("smtp.yandex.com", "imap.yandex.com"),
        ["yahoo"] = ("smtp.mail.yahoo.com", "imap.mail.yahoo.com"),
        ["outlook"] = ("smtp.office365.com", "outlook.office365.com"),
    };

    static bool IsYahoo(string d) => d.StartsWith("yahoo.") || d is "ymail.com" or "rocketmail.com";
    static bool IsMicrosoft(string d) => d.StartsWith("outlook.") || d.StartsWith("hotmail.") || d.StartsWith("live.") || d is "msn.com";

    /// <summary>The service an address belongs to, from its domain alone; null for a domain of one's own.</summary>
    public static string? ByDomain(string domain) => domain switch
    {
        "gmail.com" or "googlemail.com" => "gmail",
        "zoho.com" or "zohomail.com" => "zoho",
        _ when domain.StartsWith("yandex.") || domain == "ya.ru" => "yandex",
        _ when IsYahoo(domain) => "yahoo",
        _ when IsMicrosoft(domain) => "outlook",
        _ => null,
    };

    static string? ByMx(IEnumerable<string> mx)
    {
        var all = string.Join(' ', mx).ToLowerInvariant();
        return all.Contains("google.com") || all.Contains("googlemail.com") ? "gmail" : all.Contains("zoho.") ? "zoho" : all.Contains("yandex.") ? "yandex"
            : all.Contains("protection.outlook.com") ? "outlook" : all.Contains("yahoodns") ? "yahoo" : null;
    }

    /// <summary>Why this mailbox may answer but not write to strangers, or null when it may.</summary>
    public static string? WhyNotFirst(string address, string smtpHost)
    {
        var (domain, host) = (Domain(address), smtpHost.ToLowerInvariant());
        var name = domain is "gmail.com" or "googlemail.com" || host.EndsWith("gmail.com") || host.EndsWith("google.com") ? "Google"
            : IsMicrosoft(domain) || host.EndsWith("outlook.com") || host.EndsWith("office365.com") ? "Microsoft"
            : IsYahoo(domain) || host.EndsWith("yahoo.com") ? "Yahoo" : null;
        if (name is null) return null;
        var mail = name switch { "Google" => "Gmail", "Microsoft" => "Outlook", _ => "Yahoo" };
        return $"{name} forbids writing to strangers from {mail}. Answers still work. To write first, connect a mailbox on your own domain.";
    }

    /// <summary>The provider chosen, or the one the address or the domain's mail records point to. "domain" means a server of one's own.</summary>
    public async Task<string> Provider(string address, string? chosen, CancellationToken stop) =>
        chosen is "gmail" or "zoho" or "yandex" ? chosen : ByDomain(Domain(address)) ?? (chosen == "other" ? "other" : ByMx(await dns.Records(Domain(address), "MX", stop) ?? []) ?? "domain");

    /// <summary>Servers to try, the likeliest first. Typed names win; a known service needs no guessing.</summary>
    public async Task<(List<MailEndpoint> Smtp, List<MailEndpoint> Imap)> Candidates(string address, string provider, string? smtpHost, int? smtpPort, string? imapHost, int? imapPort, CancellationToken stop)
    {
        var domain = Domain(address);
        List<string> smtp = [], imap = [];
        List<MailEndpoint> foundSmtp = [], foundImap = [];
        if (Presets.TryGetValue(provider, out var preset)) { smtp.Add(preset.Smtp); imap.Add(preset.Imap); }
        else if (smtpHost is null || imapHost is null)
        {
            var (autoSmtp, autoImap) = await Autoconfig(domain, stop);
            foundSmtp.AddRange(autoSmtp);
            foundImap.AddRange(autoImap);
            var mx = (await dns.Records(domain, "MX", stop) ?? []).Where(x => x is not ("" or ".")).Take(1).ToList();
            smtp.AddRange([$"mail.{domain}", .. mx, $"smtp.{domain}"]);
            imap.AddRange([$"mail.{domain}", .. mx, $"imap.{domain}"]);
        }
        static List<MailEndpoint> List(string? typed, int? port, List<MailEndpoint> found, List<string> hosts, int[] ports)
        {
            if (typed is not null) return (port is { } p ? [p] : ports).Select(n => new MailEndpoint(typed, n)).ToList();
            return found.Concat(hosts.SelectMany(h => (port is { } p ? [p] : ports).Select(n => new MailEndpoint(h, n)))).Distinct().ToList();
        }
        return (List(smtpHost, smtpPort, foundSmtp, smtp, [465, 587]), List(imapHost, imapPort, foundImap, imap, [993]));
    }

    /// <summary>Thunderbird's settings file, which many hosts publish. Anything odd in it is ignored.</summary>
    async Task<(List<MailEndpoint> Smtp, List<MailEndpoint> Imap)> Autoconfig(string domain, CancellationToken stop)
    {
        foreach (var url in new[] { $"https://autoconfig.{domain}/mail/config-v1.1.xml", $"https://{domain}/.well-known/autoconfig/mail/config-v1.1.xml" })
            try
            {
                using var response = await web.Send(url, timeout: TimeSpan.FromSeconds(3), stop: stop);
                if (!response.IsSuccessStatusCode || await PublicWeb.Bytes(response, 100_000, cut: false, stop: stop) is not { } bytes) continue;
                var xml = XDocument.Load(new MemoryStream(bytes));
                List<MailEndpoint> Read(string element, string type) => xml.Descendants(element).Where(e => (string?)e.Attribute("type") == type)
                    .Select(e => (Host: (string?)e.Element("hostname"), Port: (int?)e.Element("port"), Socket: (string?)e.Element("socketType")))
                    .Where(e => e is { Host: not null, Port: not null, Socket: "SSL" or "STARTTLS" } && Uri.CheckHostName(e.Host) == UriHostNameType.Dns)
                    .Select(e => new MailEndpoint(e.Host!, e.Port!.Value)).Take(2).ToList();
                return (Read("outgoingServer", "smtp"), Read("incomingServer", "imap"));
            }
            catch (Exception e) when (e is HttpRequestException or AppError or System.Xml.XmlException or FormatException or IOException or SocketException or OperationCanceledException && !stop.IsCancellationRequested) { }
        return ([], []);
    }

    public Task<SmtpClient> Smtp(MailEndpoint at, string user, string password, CancellationToken stop) => Open(new SmtpClient(), at, user, password, stop);
    public Task<ImapClient> Imap(MailEndpoint at, string user, string password, CancellationToken stop) => Open(new ImapClient(), at, user, password, stop);

    async Task<T> Open<T>(T client, MailEndpoint at, string user, string password, CancellationToken stop) where T : MailService
    {
        client.Timeout = 30_000;
        try
        {
            using var limit = CancellationTokenSource.CreateLinkedTokenSource(stop);
            limit.CancelAfter(TimeSpan.FromSeconds(8));
            // Only a server on this computer, which the server team allowed, is spoken to without encryption.
            var plain = web.AllowsPrivate && IPAddress.TryParse(at.Host, out var ip) && IPAddress.IsLoopback(ip);
            var security = plain ? SecureSocketOptions.None : at.Port is 465 or 993 ? SecureSocketOptions.SslOnConnect : SecureSocketOptions.StartTls;
            // PublicWeb opens the line, so a typed name can never lead into the private network. The certificate is still checked against the name.
            var stream = await web.Open(at.Host, at.Port, limit.Token);
            try { await client.ConnectAsync(stream, at.Host, at.Port, security, limit.Token); }
            catch { stream.Dispose(); throw; }
            await client.AuthenticateAsync(user, password, limit.Token);
            return client;
        }
        catch { client.Dispose(); throw; }
    }

    /// <summary>What went wrong, for someone who is not a developer.</summary>
    public static (string Message, string Fix) Explain(Exception e, MailEndpoint at) => e switch
    {
        MailKit.Security.AuthenticationException =>
            ($"{at.Host} did not accept this address and password.", "Use the mailbox's own password. With Gmail, Yandex, Yahoo and Zoho make an \"app password\"; the normal one will not work."),
        SslHandshakeException or System.Security.Authentication.AuthenticationException => ($"{at.Host} has no valid security certificate for that name.", "Under \"Server names\", type the server name your hosting company gives for mail."),
        AppError => ($"{at.Host} is not a server on the public internet.", "Type the mail server name your hosting company gives."),
        NotSupportedException => ($"{at.Host} offers no encrypted connection on port {at.Port}.", "Use port 465 or 587 to send and 993 to read."),
        _ => ($"We couldn't reach {at.Host} on port {at.Port}.", "Check the server name under \"Server names\". Some networks block mail ports."),
    };

    public static bool IsTrouble(Exception e) => e is MailKit.Security.AuthenticationException or System.Security.Authentication.AuthenticationException or SslHandshakeException or SocketException or IOException
        or ProtocolException or CommandException or ServiceNotConnectedException or ServiceNotAuthenticatedException or NotSupportedException or AppError or TimeoutException or OperationCanceledException;
}
