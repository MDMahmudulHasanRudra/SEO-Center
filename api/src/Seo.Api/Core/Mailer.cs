using System.Net;
using System.Net.Mail;

namespace Seo.Api.Core;

/// <summary>Sends mail through the SMTP server set under `Smtp`. Without one nothing is sent and the app works as usual.</summary>
public class Mailer(IConfiguration config)
{
    public bool Configured => config["Smtp:Host"] is { Length: > 0 } && config["Smtp:From"] is { Length: > 0 };

    public async Task Send(string to, string subject, string html, CancellationToken stop = default)
    {
        // Somebody from Chithii without an email address (docs/chithii.md): nobody reads this one.
        if (to.EndsWith(".invalid", StringComparison.OrdinalIgnoreCase)) return;
        using var client = new SmtpClient(config["Smtp:Host"], int.TryParse(config["Smtp:Port"], out var port) ? port : 587) { EnableSsl = config["Smtp:Tls"]?.ToLowerInvariant() != "false" };
        if (config["Smtp:User"] is { Length: > 0 } user) client.Credentials = new NetworkCredential(user, config["Smtp:Password"]);
        using var message = new MailMessage(config["Smtp:From"]!, to, subject, html) { IsBodyHtml = true };
        // SmtpClient waits without end on a silent server.
        using var limit = CancellationTokenSource.CreateLinkedTokenSource(stop);
        limit.CancelAfter(TimeSpan.FromSeconds(30));
        await client.SendMailAsync(message, limit.Token);
    }
}
