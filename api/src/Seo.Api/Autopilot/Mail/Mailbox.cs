using System.Collections.Concurrent;
using MailKit;
using MailKit.Net.Imap;
using MailKit.Net.Smtp;
using Microsoft.EntityFrameworkCore;
using MimeKit;
using Seo.Api.Core;
using Seo.Api.Data;
using Seo.Api.Providers;

namespace Seo.Api.Autopilot;

// Owned by the package "mailbox".
[Service(As = typeof(IMailbox))]
public class Mailbox(IConfiguration config, MailServers servers, MailDns dns, SeoDb db, AutopilotState state, ILogger<Mailbox> log) : IMailbox
{
    const int MostAtOnce = 200;
    const string NotConnected = "No mailbox is connected yet.";

    record Account(string Organization, string Address, string Password, string Provider, MailEndpoint Smtp, MailEndpoint Imap);
    record Folder(long UidValidity, long LastUid, string Retry, DateTime ReadAt);

    // One reader per team: two at once would hand the same message over twice.
    static readonly ConcurrentDictionary<string, SemaphoreSlim> Reading = new();

    string? Value(string key) => config[key]?.Trim() is { Length: > 0 } v ? v : null;

    /// <summary>The team's mailbox as saved. Server names left empty follow from the address.</summary>
    Account? Connection()
    {
        if (CostScope.Current?.OrganizationId is not { } team || Value("Mailbox:Address") is not { } address || !address.Contains('@') || Value("Mailbox:Password") is not { } password) return null;
        var domain = MailServers.Domain(address);
        var provider = Value("Mailbox:Provider") is "gmail" or "zoho" or "yandex" ? Value("Mailbox:Provider")! : MailServers.ByDomain(domain) ?? "domain";
        MailEndpoint At(string name, string preset, int port) => new(Value($"Mailbox:{name}Host") ?? preset, int.TryParse(Value($"Mailbox:{name}Port"), out var p) ? p : port);
        var (smtp, imap) = provider switch
        {
            "gmail" => ("smtp.gmail.com", "imap.gmail.com"), "zoho" => ("smtppro.zoho.com", "imappro.zoho.com"), "yandex" => ("smtp.yandex.com", "imap.yandex.com"),
            "yahoo" => ("smtp.mail.yahoo.com", "imap.mail.yahoo.com"), "outlook" => ("smtp.office365.com", "outlook.office365.com"), _ => ($"mail.{domain}", $"mail.{domain}"),
        };
        return new(team, address.ToLowerInvariant(), password, provider, At("Smtp", smtp, 465), At("Imap", imap, 993));
    }

    public async Task<MailboxStatus> Status(CancellationToken stop = default)
    {
        if (Connection() is not { } account) return new(false, null, false, NotConnected, false, null);
        var why = MailServers.WhyNotFirst(account.Address, account.Smtp.Host);
        var domain = MailServers.Domain(account.Address);
        // The big services look after their own domains.
        var (ok, problem) = MailServers.ByDomain(domain) is not null ? (true, null) : await dns.Check(domain, account.Provider, account.Address, stop);
        return new(true, account.Address, why is null, why, ok, problem);
    }

    public async Task<bool?> Reachable(string email, CancellationToken stop = default) =>
        !MailboxAddress.TryParse(email, out var parsed) || !parsed.Address.Contains('@') ? false : await dns.TakesMail(MailServers.Domain(parsed.Address), stop);

    async Task<MimeMessage> Build(Account account, OutgoingMail mail, MailboxAddress to)
    {
        var message = new MimeMessage();
        var name = Value("Mailbox:FromName") ?? (CostScope.Current?.Project is { } project ? (await state.Read(project.Id)).Profile.Sender.Name : null);
        message.From.Add(new MailboxAddress(name?.ReplaceLineEndings(" "), account.Address));
        message.To.Add(to);
        message.Subject = mail.Subject.ReplaceLineEndings(" ");
        message.MessageId = Bare(mail.MessageId);
        if (mail.InReplyTo is { } parent) message.InReplyTo = Bare(parent);
        foreach (var id in mail.References ?? []) message.References.Add(Bare(id));
        if (mail.Unsubscribe is { } link)
        {
            message.Headers.Add(HeaderId.ListUnsubscribe, $"<{new Uri(link).AbsoluteUri}>, <mailto:{account.Address}?subject=unsubscribe>");
            message.Headers.Add(HeaderId.ListUnsubscribePost, "List-Unsubscribe=One-Click");
        }
        if (mail.Automatic) message.Headers.Add(HeaderId.AutoSubmitted, "auto-replied");
        message.Body = new TextPart("plain") { Text = mail.Text };
        return message;

        static string Bare(string id) => id.Trim().Trim('<', '>');
    }

    public async Task<Sent> Send(OutgoingMail mail, CancellationToken stop = default)
    {
        if (Connection() is not { } account) return new("failed", NotConnected);
        // One person per message, whatever the text of the address says.
        if (!MailboxAddress.TryParse(mail.To, out var to) || !to.Address.Contains('@') || mail.To.IndexOfAny([',', ';', '\r', '\n']) >= 0) return new("failed", "This is not an email address.", Permanent: true);
        var message = await Build(account, mail, to);

        // Before the first message goes out, the place to read from is noted, so that no answer can slip in before it.
        try { if (!await Started(account)) await Read(_ => Task.CompletedTask, stop); }
        catch (Exception e) when (MailServers.IsTrouble(e) && !stop.IsCancellationRequested) { return new("failed", "The mailbox can't be read, so nothing was sent. " + MailServers.Explain(e, account.Imap).Message); }

        SmtpClient client;
        try { client = await servers.Smtp(account.Smtp, account.Address, account.Password, stop); }
        catch (Exception e) when (MailServers.IsTrouble(e) && !stop.IsCancellationRequested)
        {
            log.LogInformation(e, "Could not sign in to send");
            return new("failed", MailServers.Explain(e, account.Smtp).Message, Blocked: e is MailKit.Security.AuthenticationException);
        }
        using (client)
        {
            try { await client.SendAsync(message, stop); }
            catch (SmtpCommandException e)
            {
                var code = (int)e.StatusCode;
                // The server said no, so nothing was delivered.
                var blocked = e.ErrorCode == SmtpErrorCode.SenderNotAccepted || e.Message.Contains("5.7.") || e.Message.Contains("4.7.") || e.Message.Contains("limit", StringComparison.OrdinalIgnoreCase) || e.Message.Contains("spam", StringComparison.OrdinalIgnoreCase);
                log.LogInformation(e, "The mail server refused a message with {Code}", code);
                return new("failed", $"The mail server refused the message ({code}).", code >= 500, blocked);
            }
            // The line broke while the message was on its way. It may have arrived, so it is never sent again.
            catch (Exception e)
            {
                log.LogWarning(e, "Sending ended without an answer");
                return new("unknown", "The connection broke while sending. We can't tell whether it arrived, so it will not be sent again.");
            }
            try { await client.DisconnectAsync(true, CancellationToken.None); }
            catch (Exception e) when (MailServers.IsTrouble(e)) { }
        }
        return new("sent");
    }

    async Task<bool> Started(Account account) =>
        await db.Database.SqlQuery<int>($"select 1 as \"Value\" from mailbox_folders where organization_id = {account.Organization} and address = {account.Address} and folder = 'INBOX'").AnyAsync();

    public async Task<int> Read(Func<IncomingMail, Task> handle, CancellationToken stop = default)
    {
        if (Connection() is not { } account) return 0;
        var gate = Reading.GetOrAdd(account.Organization, _ => new(1));
        await gate.WaitAsync(stop);
        try
        {
            using var client = await servers.Imap(account.Imap, account.Address, account.Password, stop);
            var handled = 0;
            var folders = new List<IMailFolder> { client.Inbox };
            // Answers to a new sender often land in the spam folder.
            if (await Junk(client, stop) is { } junk) folders.Add(junk);
            foreach (var folder in folders) handled += await ReadFolder(account, folder, handle, stop);
            await client.DisconnectAsync(true, stop);
            return handled;
        }
        finally { gate.Release(); }
    }

    static async Task<IMailFolder?> Junk(ImapClient client, CancellationToken stop)
    {
        try { if (client.GetFolder(SpecialFolder.Junk) is { } marked) return marked; }
        catch (NotSupportedException) { }
        if (client.PersonalNamespaces.Count == 0) return null;
        var all = await client.GetFoldersAsync(client.PersonalNamespaces[0], cancellationToken: stop);
        return all.FirstOrDefault(f => f.Name.Equals("Junk", StringComparison.OrdinalIgnoreCase) || f.Name.Equals("Spam", StringComparison.OrdinalIgnoreCase));
    }

    async Task<int> ReadFolder(Account account, IMailFolder folder, Func<IncomingMail, Task> handle, CancellationToken stop)
    {
        // Read-only, so nothing of the owner's is marked, moved or deleted.
        await folder.OpenAsync(FolderAccess.ReadOnly, stop);
        var key = folder.FullName;
        var seen = (await db.Database.SqlQuery<Folder>($"""
            select uid_validity as "UidValidity", last_uid as "LastUid", retry as "Retry", read_at as "ReadAt" from mailbox_folders
            where organization_id = {account.Organization} and address = {account.Address} and folder = {key}
            """).ToListAsync(stop)).FirstOrDefault();
        long validity = folder.UidValidity;
        long newest = folder.UidNext is { } next ? next.Id - 1L : (await folder.SearchAsync(MailKit.Search.SearchQuery.All, stop)).Select(u => (long)u.Id).DefaultIfEmpty(0).Max();
        async Task Note(long last, IEnumerable<long> retry)
        {
            var list = string.Join(',', retry.TakeLast(MostAtOnce));
            await db.Database.ExecuteSqlAsync($"""
                insert into mailbox_folders (organization_id, address, folder, uid_validity, last_uid, retry) values ({account.Organization}, {account.Address}, {key}, {validity}, {last}, {list})
                on conflict (organization_id, address, folder) do update set uid_validity = excluded.uid_validity, last_uid = excluded.last_uid, retry = excluded.retry, read_at = now()
                """);
        }
        if (seen is null)
        {
            await Note(newest, []);
            return 0;
        }
        var last = seen.LastUid;
        var retry = seen.Retry.Split(',', StringSplitOptions.RemoveEmptyEntries).Select(long.Parse).ToList();
        IList<UniqueId> fresh;
        if (seen.UidValidity != validity)
        {
            // The server numbered everything anew. Look again from the day before the last reading; the caller knows what it already has.
            fresh = await folder.SearchAsync(MailKit.Search.SearchQuery.DeliveredAfter(seen.ReadAt.AddDays(-1)), stop);
            (last, retry) = (0, []);
        }
        else fresh = newest > last || folder.UidNext is null ? await folder.SearchAsync(MailKit.Search.SearchQuery.Uids(new UniqueIdRange(new UniqueId((uint)last + 1), UniqueId.MaxValue)), stop) : [];

        var handled = 0;
        // "n:*" also returns the newest message when it is older than n.
        foreach (var uid in retry.Concat(fresh.Select(u => (long)u.Id).Where(u => u > last).Order().Take(MostAtOnce)).ToList())
        {
            try
            {
                var message = await folder.GetMessageAsync(new UniqueId((uint)uid), stop);
                var mail = MailText.Parse(message, $"{validity}.{uid}@{MailServers.Domain(account.Address)}");
                if (mail.From != "" && mail.From != account.Address)
                {
                    await handle(mail);
                    handled++;
                }
                retry.Remove(uid);
            }
            catch (MessageNotFoundException) { retry.Remove(uid); }
            catch (Exception e) when (e is not OperationCanceledException && StillOpen(folder))
            {
                log.LogError(e, "A received message could not be handled; it comes again next time");
                if (!retry.Contains(uid)) retry.Add(uid);
            }
            last = Math.Max(last, uid);
            await Note(last, retry);
        }
        if (seen.UidValidity != validity && fresh.Count == 0) await Note(newest, []);
        return handled;

        // A broken line is not the message's fault: stop here and read it again.
        static bool StillOpen(IMailFolder folder) => folder.IsOpen;
    }
}
