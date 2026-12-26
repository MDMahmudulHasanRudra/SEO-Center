namespace Seo.Api.Autopilot;

/// <summary>
/// Who may be written to first by email, by country. Not legal advice: a cautious reading of the sources below. A country that is
/// not here, or not known, is a no. Somebody who asked to be contacted may always be answered.
/// </summary>
public static class OutreachRules
{
    /// <param name="Kinds">Address kinds that may be written to first; empty means nobody.</param>
    /// <param name="Published">The address must have been seen published somewhere we can name.</param>
    /// <param name="CompanyName">Only businesses whose name shows they are a company.</param>
    public record Rule(string Country, string[] Kinds, string Source, string Checked, bool Published = false, bool CompanyName = false, string? Subject = null, string? Line = null);

    const string Day = "2026-12-26";
    static readonly string[] Any = ["role", "business", "person"], Shared = ["role", "business"], RoleOnly = ["role"], Nobody = [];

    public static readonly Rule[] Table =
    [
        new("US", Any, "https://www.ftc.gov/business-guidance/resources/can-spam-act-compliance-guide-business", Day, Line: "This is an advertisement."),
        new("CA", Shared, "https://ised-isde.canada.ca/site/canada-anti-spam-legislation/en/getting-consent-send-email", Day, Published: true),
        new("GB", ["role", "person"], "https://ico.org.uk/for-organisations/direct-marketing-and-privacy-and-electronic-communications/business-to-business-marketing/", Day, CompanyName: true),
        new("SG", Shared, "https://sso.agc.gov.sg/Act/SCA2007", Day, Subject: "<ADV> "),
        new("IN", Shared, "https://rationalgo.ai/resources/outreach/cold-email-india-rules", Day),
        new("BD", RoleOnly, "https://lexlint.io/l/bd-personal-data-protection-2026-no-63-2026-ss-5", Day),
        new("DE", Nobody, "https://www.gesetze-im-internet.de/uwg_2004/__7.html", Day),
        new("AU", Nobody, "https://www.acma.gov.au/avoid-sending-spam", Day),
        new("AE", Nobody, "https://tdra.gov.ae/-/media/About/regulations-and-ruling/EN/Unsolicited-Elrctronic-Commuincations--pdf.ashx", Day),
    ];

    // Staff boxes are not for offers, wherever they are.
    static readonly string[] StaffBoxes = ["hr", "career", "careers", "job", "jobs", "recruitment", "privacy", "abuse", "postmaster", "webmaster", "noreply", "no-reply", "donotreply"];

    public static string Code(string? country) => country?.Trim().ToUpperInvariant() switch { "UK" => "GB", { } c => c, null => "" };
    public static Rule? For(string? country) => Table.FirstOrDefault(r => r.Country == Code(country));

    /// <summary>Null when this lead may be written to first; otherwise why not, in words.</summary>
    public static string? Refuse(Lead lead, string? sourceUrl)
    {
        if (lead.Email is not { } email) return "There is no email address.";
        if (lead.Consent is not null) return null;
        if (StaffBoxes.Contains(email.Split('@')[0])) return "That address is for staff matters, not offers.";
        if (For(lead.Country) is not { Kinds.Length: > 0 } rule)
            return Code(lead.Country) == "" ? "The country is not known, so they are not written to first." : "The law there needs their yes before a first email.";
        if (!rule.Kinds.Contains(lead.EmailKind ?? "unknown")) return "Only general business addresses such as info@ may be written to first there.";
        if (rule.CompanyName && !System.Text.RegularExpressions.Regex.IsMatch(lead.Name, @"\b(ltd|limited|llp|plc)\b\.?", System.Text.RegularExpressions.RegexOptions.IgnoreCase))
            return "Only companies may be written to first there, and the name does not show it is one.";
        if (rule.Published && sourceUrl is null) return "The address was not seen published, which the law there asks for.";
        return null;
    }

    /// <summary>09:00-17:00 on a working day where they are. A country with several time zones must be inside all of them.</summary>
    public static bool OfficeHours(string? country, string ownZone, DateTime utc)
    {
        var code = Code(country);
        string[] zones = code switch
        {
            "BD" => ["Asia/Dhaka"], "IN" => ["Asia/Kolkata"], "SG" => ["Asia/Singapore"], "GB" => ["Europe/London"], "AE" => ["Asia/Dubai"], "SA" => ["Asia/Riyadh"], "QA" => ["Asia/Qatar"],
            "DE" => ["Europe/Berlin"], "US" => ["America/New_York", "America/Los_Angeles"], "CA" => ["America/Toronto", "America/Vancouver"], "AU" => ["Australia/Sydney", "Australia/Perth"], _ => [ownZone],
        };
        DayOfWeek[] off = code is "BD" or "SA" or "QA" ? [DayOfWeek.Friday, DayOfWeek.Saturday] : [DayOfWeek.Saturday, DayOfWeek.Sunday];
        return zones.All(z => Local(utc, z) is var t && t.Hour is >= 9 and < 17 && !off.Contains(t.DayOfWeek));
    }

    public static TimeZoneInfo Zone(string? id) => id is { Length: > 0 } && TimeZoneInfo.TryFindSystemTimeZoneById(id, out var zone) ? zone : TimeZoneInfo.FindSystemTimeZoneById("Asia/Dhaka");
    public static DateTime Local(DateTime utc, string zone) => TimeZoneInfo.ConvertTimeFromUtc(utc, Zone(zone));
}
