using System.Text;
using System.Text.RegularExpressions;
using AngleSharp.Html.Parser;
using MimeKit;

namespace Seo.Api.Autopilot;

/// <summary>Turns a received mail into what the autopilot needs: what kind it is and what the person wrote themselves.</summary>
public static partial class MailText
{
    const int MostText = 8000;

    public static IncomingMail Parse(MimeMessage mail, string fallbackId)
    {
        var from = mail.From.Mailboxes.FirstOrDefault();
        var address = from?.Address.ToLowerInvariant() ?? "";
        var body = Body(mail);
        var result = new IncomingMail(mail.MessageId ?? fallbackId, mail.InReplyTo, [.. mail.References], address, from?.Name is { Length: > 0 } name ? name : null, mail.Subject ?? "",
            Cap(Unquote(body)), mail.Date == default ? DateTime.UtcNow : mail.Date.UtcDateTime, "reply");
        var parts = Parts(mail.Body).ToList();
        var report = parts.OfType<MessageDeliveryStatus>().FirstOrDefault();
        if (report is not null) return Bounce(result, report, parts, body);
        if (DaemonName().IsMatch(address))
        {
            var id = OriginalId().Match(body + "\n" + string.Join("\n", parts.OfType<TextPart>().Select(p => p.Text)));
            return result with
            {
                Kind = "bounce", Text = Cap(body), BouncedMessageId = id.Success ? id.Groups[1].Value : null,
                BouncedAddress = mail.Headers["X-Failed-Recipients"]?.Split(',')[0].Trim().ToLowerInvariant(), HardBounce = DeadAddress().IsMatch(body),
            };
        }
        return result with { Kind = Automatic(mail, address) ? "auto" : "reply" };
    }

    static IncomingMail Bounce(IncomingMail mail, MessageDeliveryStatus report, List<MimeEntity> parts, string body)
    {
        // The first group is about the whole message; the others are one per address.
        var group = report.StatusGroups.Skip(1).FirstOrDefault(g => g["Action"]?.Trim().Equals("failed", StringComparison.OrdinalIgnoreCase) == true);
        var original = parts.OfType<MessagePart>().FirstOrDefault()?.Message?.MessageId
            ?? parts.OfType<TextPart>().Where(p => p.ContentType.IsMimeType("text", "rfc822-headers")).Select(p => OriginalId().Match(p.Text)).FirstOrDefault(m => m.Success)?.Groups[1].Value
            ?? mail.InReplyTo;
        // "Delayed" and "delivered" reports are only news.
        if (group is null) return mail with { Kind = "auto", BouncedMessageId = original };
        var status = group["Status"]?.Trim() ?? "";
        var who = (group["Final-Recipient"] ?? group["Original-Recipient"])?.Split(';')[^1].Trim().ToLowerInvariant();
        // 5.7.x is the other side refusing the sender and 5.2.2 a full box: neither says that the address is dead.
        var hard = status.StartsWith('5') && !status.StartsWith("5.7.") && status != "5.2.2";
        return mail with { Kind = "bounce", BouncedAddress = who, BouncedMessageId = original, HardBounce = hard, Text = Cap($"Status: {status} {group["Diagnostic-Code"]}\n{body}") };
    }

    static bool Automatic(MimeMessage mail, string from)
    {
        // What a mail program sends for the "unsubscribe" button may carry automatic headers, and must still count.
        if (mail.Subject?.Trim().Equals("unsubscribe", StringComparison.OrdinalIgnoreCase) == true) return false;
        var h = mail.Headers;
        return h["Auto-Submitted"] is { } auto && !auto.Trim().StartsWith("no", StringComparison.OrdinalIgnoreCase)
            || h["Precedence"]?.Trim().ToLowerInvariant() is "bulk" or "list" or "junk" or "auto_reply"
            || h.Contains("List-Id") || h.Contains("List-Unsubscribe") || h.Contains("X-Autoreply") || h.Contains("X-Autorespond")
            || mail.Body is MultipartReport || NoReplyName().IsMatch(from) || AutoSubject().IsMatch(mail.Subject ?? "");
    }

    static IEnumerable<MimeEntity> Parts(MimeEntity? entity)
    {
        if (entity is null) yield break;
        yield return entity;
        if (entity is Multipart many) foreach (var child in many) foreach (var part in Parts(child)) yield return part;
    }

    static string Body(MimeMessage mail)
    {
        if (mail.TextBody is { } text && text.Trim() != "") return text;
        if (mail.HtmlBody is not { } html) return "";
        var page = new HtmlParser().ParseDocument(BreakTags().Replace(html, "\n$0"));
        foreach (var quoted in page.QuerySelectorAll("blockquote, .gmail_quote, style, script").ToList()) quoted.Remove();
        return page.Body?.TextContent ?? "";
    }

    static string Cap(string text) => text.Length > MostText ? text[..MostText] : text;

    /// <summary>Only what the person typed: earlier messages and signatures are cut off, so our own footer is never read as their wish.</summary>
    public static string Unquote(string text)
    {
        var lines = text.ReplaceLineEndings("\n").Split('\n');
        var cut = 0;
        for (; cut < lines.Length; cut++)
        {
            var line = lines[cut].Trim();
            var next = cut + 1 < lines.Length ? lines[cut + 1].Trim() : "";
            if (QuoteStart().IsMatch(line) || lines[cut] is "-- " or "--"
                // "On Tue, 1 Dec, Somebody <a@b.c>\n wrote:" is often wrapped.
                || line.StartsWith("On ") && !line.EndsWith("wrote:") && next.EndsWith("wrote:")
                || line.StartsWith("From:") && (next.StartsWith("Sent:") || next.StartsWith("Date:"))) break;
        }
        var own = Own(lines.Take(cut));
        // Written under the quote instead of above it.
        if (own == "" && lines.Skip(cut).Any(l => l.StartsWith('>')))
            own = Own(lines.Skip(cut + 1).SkipWhile(l => !l.StartsWith('>')).SkipWhile(l => l.StartsWith('>') || l.Trim() == "").TakeWhile(l => l is not ("-- " or "--")));
        return own;

        static string Own(IEnumerable<string> lines) => string.Join("\n", lines.Where(l => !l.StartsWith('>'))).Trim();
    }

    [GeneratedRegex(@"^(On\s.+wrote:|.+লিখেছেন:|-{2,}\s*Original Message\s*-{2,}|_{20,}|Sent from my .*|Get Outlook for .*)$", RegexOptions.IgnoreCase)] private static partial Regex QuoteStart();
    [GeneratedRegex(@"^(mailer-daemon|postmaster)@")] private static partial Regex DaemonName();
    [GeneratedRegex(@"^(no-?reply|do-?not-?reply|owner-[^@]*|[^@]*-request|[^@]*-bounces)@")] private static partial Regex NoReplyName();
    [GeneratedRegex(@"^\s*(automatic reply|auto(matic)?[- ]?(reply|response)|out of (the )?office|autoreply|auto:)", RegexOptions.IgnoreCase)] private static partial Regex AutoSubject();
    [GeneratedRegex(@"^Message-ID:\s*<([^>\s]+)>", RegexOptions.IgnoreCase | RegexOptions.Multiline)] private static partial Regex OriginalId();
    [GeneratedRegex(@"\b5\.1\.\d{1,3}\b|\buser unknown\b|\bno such (user|mailbox|recipient)\b", RegexOptions.IgnoreCase)] private static partial Regex DeadAddress();
    [GeneratedRegex(@"<(br|/p|/div)\b", RegexOptions.IgnoreCase)] private static partial Regex BreakTags();
}
