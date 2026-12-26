using Seo.Api.Autopilot;
using Seo.Api.Core;

namespace Seo.Api.Integrations;

/// <summary>The team's own mailbox, which the autopilot writes and reads with.</summary>
public class MailboxKey(MailServers servers, MailDns dns, IConfiguration config) : IIntegration
{
    const string Email = @"^[^\s@<>,;]+@[^\s@<>,;]+\.[^\s@<>,;]+$", Server = @"^[A-Za-z0-9.-]+$", Number = @"^\d{2,5}$";

    public Integration Info { get; } = new("mailbox", "Your mailbox", "customers", 10,
        "Writes to possible customers from your own address and reads their answers.",
        ["Messages to new customers", "Answers read and sorted for you", "Follow-ups that stop when somebody answers"], Cost.Free,
        "Uses the mailbox you already have. A mailbox on your own domain is needed to write first.",
        [
            new("Best: a mailbox on your own domain, such as hello@yourshop.com. Your hosting company can make one."),
            new("Type the address and its password. We find the servers ourselves and test them. Nothing is sent."),
            new("Gmail, Yandex, Yahoo and Zoho need an \"app password\" instead of your normal one. Gmail and Yahoo can only answer, not write first.", "https://support.google.com/accounts/answer/185833", "How app passwords work"),
        ],
        [
            new("Mailbox:Address", "Email address", "text", "hello@yourshop.com", Pattern: Email, PatternHelp: "Enter one email address."),
            new("Mailbox:Password", "Password or app password", Placeholder: "The mailbox's password"),
            new("Mailbox:FromName", "Your name as people see it", "text", "Rahim from Acme", Required: false),
            new("Mailbox:Provider", "Where the mailbox is", "select", Required: false, Default: "domain",
                Choices: [new("domain", "My own domain (cPanel and others)"), new("zoho", "Zoho Mail (paid)"), new("gmail", "Gmail or Google Workspace"), new("yandex", "Yandex"), new("other", "Somewhere else")]),
            new("Mailbox:SmtpHost", "Server names: sending (usually left empty)", "text", "mail.yourshop.com", Required: false, Pattern: Server, PatternHelp: "Only the server name, such as mail.yourshop.com."),
            new("Mailbox:SmtpPort", "Sending port", "text", "465", Required: false, Pattern: Number, PatternHelp: "A number, such as 465 or 587."),
            new("Mailbox:ImapHost", "Server names: reading (usually left empty)", "text", "mail.yourshop.com", Required: false, Pattern: Server, PatternHelp: "Only the server name, such as mail.yourshop.com."),
            new("Mailbox:ImapPort", "Reading port", "text", "993", Required: false, Pattern: Number, PatternHelp: "A number, usually 993."),
        ]) { Minutes = 3 };

    public async Task<Check> Test(Values values, CancellationToken stop)
    {
        var address = values["Mailbox:Address"]?.ToLowerInvariant();
        var password = values["Mailbox:Password"];
        if (address is null || !System.Text.RegularExpressions.Regex.IsMatch(address, Email)) return Check.Bad("Enter the mailbox's email address.");
        if (password is null) return Check.Bad("Enter the mailbox's password.");
        // Server names and the service saved for another address would be tried with this one's password, so they are forgotten.
        var changed = config["Mailbox:Address"] is { Length: > 0 } before && !before.Equals(address, StringComparison.OrdinalIgnoreCase);
        string? Typed(string key) => changed && values[key] == config[key] ? null : values[key];
        var provider = await servers.Provider(address, Typed("Mailbox:Provider"), stop);
        if (provider == "outlook") return Check.Bad("Microsoft no longer lets programs sign in to Outlook or Microsoft 365 with a password.", "Connect a mailbox on your own domain, or one at Gmail, Zoho or Yandex.");
        // Google shows app passwords in groups of four.
        if (provider == "gmail") password = password.Replace(" ", "");

        int? Port(string key) => int.TryParse(Typed(key), out var p) ? p : null;
        var (smtp, imap) = await servers.Candidates(address, provider, Typed("Mailbox:SmtpHost"), Port("Mailbox:SmtpPort"), Typed("Mailbox:ImapHost"), Port("Mailbox:ImapPort"), stop);

        // Both at once: the whole test has to end within the page's patience.
        var reading = Find(imap, at => servers.Imap(at, address, password, stop), stop);
        var sending = Find(smtp, at => servers.Smtp(at, address, password, stop), stop);
        var (read, send) = (await reading, await sending);
        if (read.At is null || send.At is null)
        {
            var failed = read.At is null ? read : send;
            var other = read.At is not null ? "Reading mail works, but sending does not. " : send.At is not null ? "Sending works, but reading mail does not. " : "";
            return Check.Bad(other + failed.Message, failed.Fix);
        }

        var found = new Dictionary<string, string>
        {
            ["Mailbox:Address"] = address, ["Mailbox:Password"] = password, ["Mailbox:Provider"] = provider is "gmail" or "zoho" or "yandex" or "other" ? provider : "domain",
            ["Mailbox:SmtpHost"] = send.At.Host, ["Mailbox:SmtpPort"] = send.At.Port.ToString(), ["Mailbox:ImapHost"] = read.At.Host, ["Mailbox:ImapPort"] = read.At.Port.ToString(),
        };
        var message = "Connected. Sending and reading work; nothing was sent.";
        if (MailServers.WhyNotFirst(address, send.At.Host) is { } why) message += " " + why;
        if (provider == "zoho") message += " Note: Zoho's rules do not allow marketing mail, and it may block the account for it.";
        if (MailServers.ByDomain(MailServers.Domain(address)) is null && (await dns.Check(MailServers.Domain(address), provider, address, stop)).Problem is { } problem) message += " " + problem;
        return new(true, message, Found: found);
    }

    /// <summary>The first server that lets us in. A wrong password ends the search: more tries could lock the account.</summary>
    static async Task<(MailEndpoint? At, string Message, string Fix)> Find<T>(List<MailEndpoint> candidates, Func<MailEndpoint, Task<T>> open, CancellationToken stop) where T : MailKit.MailService
    {
        (string Message, string Fix)? best = null;
        foreach (var at in candidates)
            try
            {
                using var client = await open(at);
                await client.DisconnectAsync(true, stop);
                return (at, "", "");
            }
            catch (Exception e) when (MailServers.IsTrouble(e) && !stop.IsCancellationRequested)
            {
                var explained = MailServers.Explain(e, at);
                if (e is MailKit.Security.AuthenticationException) return (null, explained.Message, explained.Fix);
                // A certificate problem says more than a name that simply does not exist.
                if (best is null || e is MailKit.Security.SslHandshakeException) best = explained;
            }
        return (null, best?.Message ?? "We found no mail server for this address.", best?.Fix ?? "Type the server names your hosting company gives.");
    }
}
