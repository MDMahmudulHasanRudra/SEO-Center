using System.Net;
using System.Net.Sockets;
using System.Text;
using Microsoft.EntityFrameworkCore;
using Microsoft.Extensions.Configuration;
using Microsoft.Extensions.DependencyInjection;
using Seo.Api.Autopilot;
using Seo.Api.Crawl;
using Seo.Api.Data;
using Seo.Api.Providers;

namespace Seo.Tests;

/// <summary>A mail server played by this process: just enough SMTP and IMAP for MailKit.</summary>
public class FakeMailServer
{
    public const string Password = "right-password";
    readonly TcpListener smtp = new(IPAddress.Loopback, 0), imap = new(IPAddress.Loopback, 0);
    public int SmtpPort => ((IPEndPoint)smtp.LocalEndpoint).Port;
    public int ImapPort => ((IPEndPoint)imap.LocalEndpoint).Port;
    public List<(int Uid, string Raw)> Inbox { get; } = [];
    public List<(int Uid, string Raw)> Junk { get; } = [];
    public List<string> Sent { get; } = [];
    public string RcptAnswer { get; set; } = "250 ok";
    /// <summary>Hang up after the text of a message, without saying whether it was taken.</summary>
    public bool DropAfterData { get; set; }

    public FakeMailServer()
    {
        foreach (var (listener, serve) in new[] { (smtp, (Func<Stream, Task>)Smtp), (imap, Imap) })
        {
            listener.Start();
            _ = Task.Run(async () =>
            {
                while (true)
                {
                    var client = await listener.AcceptTcpClientAsync();
                    _ = Task.Run(async () => { using (client) try { await serve(client.GetStream()); } catch (IOException) { } });
                }
            });
        }
    }

    public void Deliver(string raw, bool junk = false)
    {
        var box = junk ? Junk : Inbox;
        lock (box) box.Add((box.Count == 0 ? 1 : box[^1].Uid + 1, raw.ReplaceLineEndings("\r\n")));
    }

    static async Task Say(Stream stream, string line) => await stream.WriteAsync(Encoding.UTF8.GetBytes(line + "\r\n"));

    async Task Smtp(Stream stream)
    {
        var reader = new StreamReader(stream, Encoding.UTF8);
        await Say(stream, "220 test");
        while (await reader.ReadLineAsync() is { } line)
        {
            if (line.StartsWith("EHLO")) await Say(stream, "250-test\r\n250-AUTH PLAIN\r\n250 8BITMIME");
            else if (line.StartsWith("AUTH PLAIN")) await Say(stream, Encoding.UTF8.GetString(Convert.FromBase64String(line[11..])).EndsWith("\0" + Password) ? "235 ok" : "535 5.7.8 no");
            else if (line.StartsWith("RCPT")) await Say(stream, RcptAnswer);
            else if (line == "DATA")
            {
                await Say(stream, "354 go on");
                var text = new StringBuilder();
                // Kept exactly as it came, line endings too: other mail servers refuse a line that ends without a carriage return.
                var one = new char[1];
                while ((text.Length < 5 || text.ToString(text.Length - 5, 5) != "\r\n.\r\n") && await reader.ReadAsync(one) == 1) text.Append(one[0]);
                text.Length = Math.Max(0, text.Length - 3);
                if (DropAfterData) return;
                lock (Sent) Sent.Add(text.ToString());
                await Say(stream, "250 ok");
            }
            else if (line == "QUIT") { await Say(stream, "221 bye"); return; }
            else await Say(stream, "250 ok");
        }
    }

    async Task Imap(Stream stream)
    {
        var reader = new StreamReader(stream, Encoding.UTF8);
        var box = Inbox;
        await Say(stream, "* OK [CAPABILITY IMAP4rev1] ready");
        while (await reader.ReadLineAsync() is { } line)
        {
            var parts = line.Split(' ', 3);
            var (tag, command, rest) = (parts[0], parts[1].ToUpperInvariant(), parts.Length > 2 ? parts[2] : "");
            if (command == "CAPABILITY") await Say(stream, "* CAPABILITY IMAP4rev1");
            if (command == "LOGIN" && !rest.Contains(Password)) { await Say(stream, tag + " NO [AUTHENTICATIONFAILED] no"); continue; }
            if (command == "LIST")
            {
                if (rest.EndsWith("\"\"")) await Say(stream, "* LIST (\\Noselect) \"/\" \"\"");
                else
                {
                    if (!rest.Contains("Junk")) await Say(stream, "* LIST () \"/\" INBOX");
                    if (!rest.Contains("INBOX")) await Say(stream, "* LIST () \"/\" Junk");
                }
            }
            if (command is "EXAMINE" or "SELECT")
            {
                box = rest.Contains("Junk") ? Junk : Inbox;
                await Say(stream, $"* {box.Count} EXISTS\r\n* 0 RECENT\r\n* FLAGS (\\Seen)\r\n* OK [UIDVALIDITY 7] ok\r\n* OK [UIDNEXT {(box.Count == 0 ? 1 : box[^1].Uid + 1)}] ok");
                await Say(stream, tag + " OK [READ-ONLY] done");
                continue;
            }
            if (command == "UID" && rest.StartsWith("SEARCH"))
            {
                var from = int.Parse(rest.Split("UID ")[^1].Split(':')[0]);
                // As a real server: "n:*" includes the newest even when it is older than n.
                var found = box.Where(m => m.Uid >= from || m.Uid == box[^1].Uid).Select(m => m.Uid);
                await Say(stream, "* SEARCH " + string.Join(' ', found));
            }
            if (command == "UID" && rest.StartsWith("FETCH"))
            {
                var uid = int.Parse(rest.Split(' ')[1]);
                var index = box.FindIndex(m => m.Uid == uid);
                if (index >= 0) await Say(stream, $"* {index + 1} FETCH (UID {uid} BODY[] {{{Encoding.UTF8.GetByteCount(box[index].Raw)}}}\r\n{box[index].Raw})");
            }
            await Say(stream, tag + " OK done");
            if (command == "LOGOUT") return;
        }
    }
}

public class MailboxTests(App app) : IClassFixture<App>
{
    static string Mail(string from, string subject, string body, string headers = "") =>
        $"From: {from}\nTo: hello@shop.test\nSubject: {subject}\nDate: Sat, 26 Dec 2026 10:00:00 +0600\nMessage-ID: <{Guid.NewGuid():N}@x.test>\n{headers}MIME-Version: 1.0\nContent-Type: text/plain; charset=utf-8\n\n{body}\n";

    /// <summary>Connects the team's mailbox to a fresh fake server. The caller names the team at work: set inside here it would be gone on return.</summary>
    async Task<(FakeMailServer Server, IMailbox Box, Seo.Api.Core.Ctx Team)> Connected(string address = "hello@shop.test")
    {
        var server = new FakeMailServer();
        app.Get<MailDns>().Query = (name, type, _) => Task.FromResult<string[]?>(type == "TXT" && name == "shop.test" ? ["v=spf1 a mx ~all"] : []);
        var saved = await app.Call("integrations/save", new
        {
            id = "mailbox",
            values = new Dictionary<string, string>
            {
                ["Mailbox:Address"] = address, ["Mailbox:Password"] = FakeMailServer.Password, ["Mailbox:FromName"] = "Rahim",
                ["Mailbox:SmtpHost"] = "127.0.0.1", ["Mailbox:SmtpPort"] = server.SmtpPort.ToString(), ["Mailbox:ImapHost"] = "127.0.0.1", ["Mailbox:ImapPort"] = server.ImapPort.ToString(),
            },
        });
        Assert.True((bool)saved["ok"]!, saved.ToJsonString());
        var db = app.Get<SeoDb>();
        // Each test starts as a new mailbox would.
        await db.Database.ExecuteSqlRawAsync("delete from mailbox_folders");
        var project = await db.Projects.AsNoTracking().FirstAsync(p => p.Id == app.ProjectId);
        var team = CostScope.For(project.OrganizationId, project);
        return (server, app.Get<IMailbox>(), team);
    }

    static OutgoingMail Out(string to = "owner@dentist.test", string? unsubscribe = "https://seo.test/u/abc", bool automatic = false) =>
        new(to, "Your contact page", "আসসালামু আলাইকুম. Your contact link is broken.", $"m{Guid.NewGuid():N}@shop.test", Unsubscribe: unsubscribe, Automatic: automatic);

    [Fact]
    public async Task Connecting_checks_both_ways_and_names_the_missing_record()
    {
        var (server, box, team) = await Connected();
        CostScope.Current = team;
        var status = await box.Status();
        Assert.True(status is { Connected: true, MayWriteFirst: true, Address: "hello@shop.test", DnsOk: false }, status.ToString());
        Assert.Contains("_dmarc.shop.test", status.DnsProblem);
        Assert.Contains("v=DMARC1; p=none; rua=mailto:hello@shop.test", status.DnsProblem);
        Assert.Empty(server.Sent);

        var wrong = await app.Call("integrations/save", new { id = "mailbox", values = new Dictionary<string, string> { ["Mailbox:Password"] = "nope-nope" } });
        Assert.False((bool)wrong["ok"]!);
        Assert.Contains("did not accept this address and password", (string)wrong["message"]!);
        Assert.DoesNotContain("nope-nope", wrong.ToJsonString());
    }

    [Fact]
    public async Task A_sent_message_has_the_headers_the_rules_ask_for()
    {
        var (server, box, team) = await Connected();
        CostScope.Current = team;
        Assert.Equal("sent", (await box.Send(Out())).State);
        Assert.DoesNotMatch("(?<!\r)\n", server.Sent.Single());
        var mail = server.Sent.Single().Replace("\r\n\t", " ").Replace("\r\n ", " ");
        Assert.Contains("From: Rahim <hello@shop.test>", mail);
        Assert.Contains("List-Unsubscribe: <https://seo.test/u/abc>, <mailto:hello@shop.test?subject=unsubscribe>", mail);
        Assert.Contains("List-Unsubscribe-Post: List-Unsubscribe=One-Click", mail);
        Assert.Contains("Content-Type: text/plain", mail);
        Assert.DoesNotContain("Auto-Submitted", mail);
        Assert.DoesNotContain("text/html", mail);

        await box.Send(Out(unsubscribe: null, automatic: true));
        Assert.Contains("Auto-Submitted: auto-replied", server.Sent[^1]);
        Assert.DoesNotContain("List-Unsubscribe", server.Sent[^1]);

        Assert.Equal("failed", (await box.Send(Out("a@x.test, b@y.test"))).State);
        Assert.Equal(2, server.Sent.Count);
    }

    [Fact]
    public async Task A_refusal_and_a_broken_line_are_told_apart()
    {
        var (server, box, team) = await Connected();
        CostScope.Current = team;
        server.RcptAnswer = "550 5.1.1 no such user";
        var refused = await box.Send(Out());
        Assert.True(refused is { State: "failed", Permanent: true, Blocked: false }, refused.ToString());
        server.RcptAnswer = "554 5.7.1 sender refused";
        Assert.True((await box.Send(Out())) is { State: "failed", Blocked: true });
        server.RcptAnswer = "451 4.3.0 later";
        Assert.True((await box.Send(Out())) is { State: "failed", Permanent: false, Blocked: false });
        server.RcptAnswer = "250 ok";
        server.DropAfterData = true;
        Assert.Equal("unknown", (await box.Send(Out())).State);
    }

    [Fact]
    public async Task Reading_starts_from_now_and_a_failed_message_comes_again()
    {
        var (server, box, team) = await Connected();
        CostScope.Current = team;
        server.Deliver(Mail("Old <old@dentist.test>", "Old", "before we were here"));
        var got = new List<IncomingMail>();
        Task Keep(IncomingMail m) { got.Add(m); return Task.CompletedTask; }
        Assert.Equal(0, await box.Read(Keep));
        Assert.Equal(0, await box.Read(Keep));
        Assert.Empty(got);

        server.Deliver(Mail("Dr Karim <KARIM@dentist.test>", "Re: Your contact page", "Yes, tell me more.\n\nOn Sat, 26 Dec 2026, Rahim <hello@shop.test> wrote:\n> Reply STOP to stop.", "In-Reply-To: <m1@shop.test>\n"));
        server.Deliver(Mail("Desk <desk@dentist.test>", "Automatic reply: Your contact page", "I am away.", "Auto-Submitted: auto-replied\n"));
        server.Deliver(Mail("hello@shop.test", "My own copy", "x"));
        server.Deliver(Mail("Spam box <junk@dentist.test>", "Hello", "Found in junk"), junk: true);
        var fail = true;
        Assert.Equal(2, await box.Read(m => fail && m.Kind == "reply" && m.From == "karim@dentist.test" ? throw new InvalidOperationException("database down") : Keep(m)));
        Assert.Equal(["desk@dentist.test", "junk@dentist.test"], got.Select(m => m.From));
        Assert.Equal("auto", got[0].Kind);

        got.Clear();
        fail = false;
        Assert.Equal(1, await box.Read(Keep));
        var reply = Assert.Single(got);
        Assert.Equal(("reply", "Yes, tell me more.", "m1@shop.test", "Dr Karim"), (reply.Kind, reply.Text, reply.InReplyTo, reply.FromName));
        Assert.Equal(0, await box.Read(Keep));
    }

    [Fact]
    public async Task A_returned_message_names_the_dead_address()
    {
        var (server, box, team) = await Connected();
        CostScope.Current = team;
        await box.Read(_ => Task.CompletedTask);
        string Report(string status) => $"""
            From: Mail Delivery System <MAILER-DAEMON@shop.test>
            To: hello@shop.test
            Subject: Undelivered Mail Returned to Sender
            Message-ID: <{Guid.NewGuid():N}@shop.test>
            MIME-Version: 1.0
            Content-Type: multipart/report; report-type=delivery-status; boundary=b

            --b
            Content-Type: text/plain

            Your message could not be delivered.
            --b
            Content-Type: message/delivery-status

            Reporting-MTA: dns; shop.test

            Final-Recipient: rfc822; Gone@Dentist.test
            Action: failed
            Status: {status}

            --b
            Content-Type: message/rfc822

            Message-ID: <m7@shop.test>
            Subject: Your contact page

            text
            --b--
            """;
        server.Deliver(Report("5.1.1"));
        server.Deliver(Report("5.7.1"));
        var got = new List<IncomingMail>();
        await box.Read(m => { got.Add(m); return Task.CompletedTask; });
        Assert.Equal(("bounce", "gone@dentist.test", "m7@shop.test", true), (got[0].Kind, got[0].BouncedAddress, got[0].BouncedMessageId, got[0].HardBounce));
        // A policy block says nothing about the address; the status stays readable for whoever must pause.
        Assert.False(got[1].HardBounce);
        Assert.StartsWith("Status: 5.7.1", got[1].Text);
    }

    [Theory]
    [InlineData("a@gmail.com", "smtp.gmail.com", "Google")]
    [InlineData("a@myshop.com", "smtp.gmail.com", "Google")]
    [InlineData("a@outlook.com", "mail.outlook.com", "Microsoft")]
    [InlineData("a@myshop.com", "smtp.office365.com", "Microsoft")]
    [InlineData("a@yahoo.co.uk", "smtp.mail.yahoo.com", "Yahoo")]
    [InlineData("a@myshop.com", "mail.myshop.com", null)]
    public void Only_some_mailboxes_may_write_first(string address, string host, string? forbids)
    {
        var why = MailServers.WhyNotFirst(address, host);
        if (forbids is null) Assert.Null(why);
        else Assert.StartsWith(forbids + " forbids", why);
    }

    [Theory]
    [InlineData("Stop\n\nOn Sat, Rahim <a@b.test>\nwrote:\n> hi", "Stop")]
    [InlineData("No thanks\n-----Original Message-----\nReply STOP", "No thanks")]
    [InlineData("Interested.\nFrom: Rahim\nSent: Saturday\nSubject: x\n\nReply STOP", "Interested.")]
    [InlineData("On Sat, Rahim wrote:\n> Reply STOP\n\nCall me", "Call me")]
    [InlineData("> Reply STOP to stop.", "")]
    [InlineData("বন্ধ করুন\n-- \nKarim\nDentist", "বন্ধ করুন")]
    public void Only_what_the_person_wrote_is_kept(string text, string own) => Assert.Equal(own, MailText.Unquote(text));

    [Fact]
    public async Task Server_names_are_guessed_from_the_address_and_never_reach_the_private_network()
    {
        var web = new PublicWeb(new ConfigurationBuilder().Build()) { Resolve = (_, _) => throw new SocketException() };
        var dns = new MailDns { Query = (_, type, _) => Task.FromResult<string[]?>(type == "MX" ? ["mx.hosting.test"] : []) };
        var servers = new MailServers(web, dns);
        var (smtp, imap) = await servers.Candidates("a@myshop.test", "domain", null, null, null, null, default);
        Assert.Equal(new MailEndpoint("mail.myshop.test", 465), smtp[0]);
        Assert.Contains(new MailEndpoint("mx.hosting.test", 587), smtp);
        Assert.Equal(new MailEndpoint("mail.myshop.test", 993), imap[0]);
        dns.Query = (_, _, _) => Task.FromResult<string[]?>(["aspmx.l.google.com"]);
        Assert.Equal("gmail", await servers.Provider("a@company.test", "domain", default));

        web.Resolve = (_, _) => Task.FromResult(new[] { IPAddress.Loopback });
        var error = await Assert.ThrowsAsync<Seo.Api.Core.AppError>(() => servers.Smtp(new("sneaky.test", 465), "a", "b", default));
        Assert.Contains("not a server on the public internet", MailServers.Explain(error, new("sneaky.test", 465)).Message);
    }

    [Fact]
    public async Task Whether_a_domain_takes_mail()
    {
        var box = app.Get<IMailbox>();
        app.Get<MailDns>().Query = (name, type, _) => Task.FromResult<string[]?>(name switch
        {
            "mx.test" => type == "MX" ? ["in.mx.test"] : [], "never.test" => type == "MX" ? [""] : ["1.2.3.4"], "bare.test" => type == "A" ? ["1.2.3.4"] : [], "broken.test" => null, _ => [],
        });
        Assert.True(await box.Reachable("a@mx.test"));
        Assert.True(await box.Reachable("a@bare.test"));
        Assert.False(await box.Reachable("a@never.test"));
        Assert.False(await box.Reachable("a@nothing.test"));
        Assert.Null(await box.Reachable("a@broken.test"));
    }
}
