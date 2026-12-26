using System.Security.Cryptography;
using System.Text;

namespace Seo.Api.Autopilot;

/// <summary>What the owner chose for the forms. An empty text means the standard one in the form's language.</summary>
public record FormSettings
{
    public string Language { get; init; } = "en";
    public string Color { get; init; } = "#2563eb";
    public string Title { get; init; } = "";
    public string Intro { get; init; } = "";
    public string Button { get; init; } = "";
    public string Consent { get; init; } = "";
    public string Thanks { get; init; } = "";
    public bool Contact { get; init; } = true;
    /// <summary>The second form: "free website check".</summary>
    public bool Check { get; init; }
    public string Whatsapp { get; init; } = "";
    public string Phone { get; init; } = "";
    /// <summary>More websites, besides the project's own, that may show the form.</summary>
    public string[] Domains { get; init; } = [];

    /// <summary>Every word the visitor sees, in one place for both languages.</summary>
    public static Dictionary<string, string> Words(string language) => language == "bn" ? new()
    {
        ["title"] = "আমাদের লিখুন", ["intro"] = "আপনার কী দরকার জানান, আমরা উত্তর দেব।", ["button"] = "পাঠান",
        ["consent"] = "আমি রাজি যে {business} এই অনুরোধের বিষয়ে ইমেইল, ফোন বা WhatsApp-এ আমার সাথে যোগাযোগ করতে পারে। আমি যেকোনো সময় বন্ধ করতে বলতে পারি।",
        ["thanks"] = "ধন্যবাদ! আমরা পেয়েছি।",
        ["name"] = "আপনার নাম", ["contact"] = "ইমেইল বা ফোন নম্বর", ["message"] = "আপনার কী সাহায্য দরকার?", ["website"] = "ওয়েবসাইট (না থাকলে খালি রাখুন)", ["site"] = "আপনার ওয়েবসাইটের ঠিকানা", ["email"] = "আপনার ইমেইল",
        ["tabContact"] = "যোগাযোগ", ["tabCheck"] = "ফ্রি ওয়েবসাইট চেক", ["checkButton"] = "আমার ওয়েবসাইট চেক করুন", ["checking"] = "চেক করা হচ্ছে…", ["open"] = "যোগাযোগ করুন", ["close"] = "বন্ধ করুন", ["call"] = "কল করুন",
        ["score"] = "স্কোর", ["failed"] = "পাঠানো যায়নি। আবার চেষ্টা করুন।",
    } : new()
    {
        ["title"] = "Contact us", ["intro"] = "Tell us what you need and we will get back to you.", ["button"] = "Send",
        ["consent"] = "I agree that {business} may contact me about this request by email, phone or WhatsApp. I can ask you to stop at any time.",
        ["thanks"] = "Thank you! We have your message.",
        ["name"] = "Your name", ["contact"] = "Email or phone number", ["message"] = "What do you need help with?", ["website"] = "Website (leave empty if none)", ["site"] = "Your website address", ["email"] = "Your email",
        ["tabContact"] = "Contact", ["tabCheck"] = "Free website check", ["checkButton"] = "Check my website", ["checking"] = "Checking…", ["open"] = "Contact us", ["close"] = "Close", ["call"] = "Call",
        ["score"] = "Score", ["failed"] = "That did not send. Please try again.",
    };

    /// <summary>The words with the owner's own texts in place.</summary>
    public Dictionary<string, string> Texts(string business)
    {
        var words = Words(Language);
        foreach (var (key, own) in new[] { ("title", Title), ("intro", Intro), ("button", Button), ("consent", Consent), ("thanks", Thanks) })
            if (!string.IsNullOrWhiteSpace(own)) words[key] = own.Trim();
        words["consent"] = words["consent"].Replace("{business}", business);
        return words;
    }

    /// <summary>Tells the server which consent sentence the visitor saw.</summary>
    public static string Mark(string sentence) => Convert.ToHexStringLower(SHA256.HashData(Encoding.UTF8.GetBytes(sentence)))[..12];

    /// <summary>A plain host name from what the owner typed, or null.</summary>
    public static string? Host(string? typed)
    {
        var text = typed?.Trim() ?? "";
        if (text == "" || text.Contains('*') || !Uri.TryCreate(text.Contains("://") ? text : "https://" + text, UriKind.Absolute, out var url)) return null;
        var host = url.HostNameType == UriHostNameType.Dns ? url.IdnHost.ToLowerInvariant().TrimEnd('.') : "";
        return host.Contains('.') && host.All(c => char.IsAsciiLetterOrDigit(c) || c is '.' or '-') ? host : null;
    }

    /// <summary>The project's website and the added ones, each with and without www.</summary>
    public string[] Hosts(string? projectDomain) => [.. Domains.Append(projectDomain).Select(Host).OfType<string>()
        .SelectMany(h => h.StartsWith("www.") ? new[] { h, h[4..] } : [h, "www." + h]).Distinct()];
}
