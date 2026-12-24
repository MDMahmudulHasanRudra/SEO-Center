using System.Net;
using System.Net.Security;
using System.Net.Sockets;
using System.Text;
using Seo.Api.Alerts;
using Seo.Api.Core;

namespace Seo.Api.Integrations;

public class EmailSending(Mailer mail) : IIntegration, IChannel
{
    // Port 587 everywhere: the mail client can upgrade to encryption there, not on 465.
    static readonly Dictionary<string, string> Hosts = new() { ["gmail"] = "smtp.gmail.com", ["brevo"] = "smtp-relay.brevo.com", ["smtp2go"] = "mail.smtp2go.com" };

    public Integration Info { get; } = new("email", "Email", "alerts", 10,
        "Sends alerts, the weekly report and team emails through your own email account.",
        ["Alerts by email", "The Monday report", "Invitations and password emails"], Cost.Free,
        "Free with Gmail (about 500 a day), Brevo (300 a day) or SMTP2GO (1,000 a month).",
        [
            new("Gmail: turn on 2-Step Verification for your Google account.", "https://myaccount.google.com/security", "Open Google security"),
            new("Gmail: create an app password called \"SEO Center\" and copy its 16 letters. Your normal password will not work.", "https://support.google.com/accounts/answer/185833", "How app passwords work"),
            new("Brevo instead: add your address under Senders, then SMTP & API, SMTP, and generate an SMTP key.", "https://app.brevo.com/settings/keys/smtp", "Open Brevo"),
            new("SMTP2GO instead: verify your sender, then create an SMTP user.", "https://app.smtp2go.com/", "Open SMTP2GO"),
        ],
        [
            new("Smtp:Provider", "Email service", "select", Required: false, Default: "gmail",
                Choices: [new("gmail", "Gmail"), new("brevo", "Brevo"), new("smtp2go", "SMTP2GO"), new("other", "Another mail server")]),
            new("Smtp:User", "User name", "text", "you@gmail.com", "Gmail: your full address. Brevo and SMTP2GO: the SMTP login they show.", false),
            new("Smtp:Password", "Password", Placeholder: "App password or SMTP key", Required: false),
            new("Smtp:From", "Send from", "text", "you@example.com", "Leave empty with Gmail. Others need a sender address you have verified.", false, @"^[^\s@<>]+@[^\s@<>]+$", "Enter one email address."),
            new("Smtp:Host", "Server (another mail server only)", "text", "smtp.example.com", Required: false, Pattern: @"^[A-Za-z0-9.-]+$", PatternHelp: "Only the server name, such as smtp.example.com."),
            new("Smtp:Port", "Port (another mail server only)", "text", "587", Required: false, Pattern: @"^(?!465$)\d{2,5}$", PatternHelp: "Use 587 or 2525. Port 465 is not supported."),
        ]) { Rank = 6, Minutes = 5, KeyPage = "https://myaccount.google.com/apppasswords" };

    public string Channel => "email";
    public string Label => "Email";
    public bool Connected => mail.Configured;
    public bool? Ready => mail.Configured;

    public async Task Send(Alert alert, string? email, CancellationToken stop)
    {
        static string Html(string s) => WebUtility.HtmlEncode(s).Replace("\n", "<br>");
        var link = alert.Url is null ? "" : $"<p><a href=\"{WebUtility.HtmlEncode(alert.Url)}\">Open in SEO Center</a></p>";
        try { await mail.Send(email!, alert.Title.ReplaceLineEndings(" "), $"<p>{Html(alert.Text)}</p>{link}", stop); }
        catch (System.Net.Mail.SmtpException e) { throw new ChannelError($"The mail server refused the message ({e.StatusCode})."); }
    }

    public async Task<Check> Test(Values values, CancellationToken stop)
    {
        // Settings from before the picker existed have a host and no provider.
        var provider = values["Smtp:Provider"] ?? (values["Smtp:Host"] is null ? "gmail" : "other");
        var preset = Hosts.GetValueOrDefault(provider);
        var host = preset ?? values["Smtp:Host"];
        if (host is null) return Check.Bad("Enter the mail server's name.");
        var port = preset is not null ? 587 : int.TryParse(values["Smtp:Port"], out var p) ? p : 587;
        var user = values["Smtp:User"];
        var password = values["Smtp:Password"];
        // Google shows app passwords in groups of four.
        if (provider == "gmail") password = password?.Replace(" ", "");
        var from = values["Smtp:From"] ?? (user?.Contains('@') == true && provider is "gmail" or "other" ? user : null);
        var found = new Dictionary<string, string> { ["Smtp:Provider"] = provider, ["Smtp:Host"] = host, ["Smtp:Port"] = port.ToString() };
        if (password is not null) found["Smtp:Password"] = password;
        if (from is not null) found["Smtp:From"] = from;
        Check Result(bool ok, string message, string? fix = null) => new(ok, message, fix, found);
        if (preset is not null && (user is null || password is null)) return Result(false, "Enter the user name and password.");
        if (from is null) return Result(false, "Enter the address to send from.", "Use a sender you verified with your mail service.");
        try
        {
            var refused = await SignIn(host, port, values["Smtp:Tls"]?.ToLowerInvariant() != "false", user, password, stop);
            return refused is null ? Result(true, $"Connected. Signed in to {host}; nothing was sent.")
                : Result(false, refused, provider == "gmail" ? "Use a 16-letter app password, not your Google password." : "Check the user name and password with your mail service.");
        }
        catch (Exception e) when (e is SocketException or IOException or System.Security.Authentication.AuthenticationException)
        {
            return Result(false, $"Couldn't talk to {host} on port {port}.", "Check the server name and port, and that your network allows it.");
        }
    }

    /// <summary>Signs in and leaves. Null when it worked, else what went wrong.</summary>
    static async Task<string?> SignIn(string host, int port, bool tls, string? user, string? password, CancellationToken stop)
    {
        using var client = new TcpClient();
        await client.ConnectAsync(host, port, stop);
        Stream stream = client.GetStream();
        var reader = new StreamReader(stream, Encoding.ASCII);
        async Task<string> Say(string? line)
        {
            if (line is not null) { await stream.WriteAsync(Encoding.UTF8.GetBytes(line + "\r\n"), stop); await stream.FlushAsync(stop); }
            string? answer;
            // A reply can span lines: "250-…" continues, "250 …" ends.
            do answer = await reader.ReadLineAsync(stop) ?? throw new IOException("closed"); while (answer.Length > 3 && answer[3] == '-');
            return answer;
        }
        if (!(await Say(null)).StartsWith("220")) return "The server did not greet us like a mail server.";
        await Say("EHLO seo-center");
        if (tls)
        {
            if (!(await Say("STARTTLS")).StartsWith("220")) return "The server does not offer an encrypted connection on this port.";
            var secure = new SslStream(stream);
            await secure.AuthenticateAsClientAsync(new SslClientAuthenticationOptions { TargetHost = host }, stop);
            (stream, reader) = (secure, new StreamReader(secure, Encoding.ASCII));
            await Say("EHLO seo-center");
        }
        if (user is not null)
        {
            var secret = Convert.ToBase64String(Encoding.UTF8.GetBytes($"\0{user}\0{password}"));
            if (!(await Say("AUTH PLAIN " + secret)).StartsWith("235")) return "The mail server did not accept this user name and password.";
        }
        await Say("QUIT");
        return null;
    }
}
