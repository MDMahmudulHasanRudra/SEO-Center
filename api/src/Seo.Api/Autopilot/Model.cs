using System.ComponentModel.DataAnnotations.Schema;
using System.Text.Json;
using Seo.Api.Core;

namespace Seo.Api.Autopilot;

/// <summary>The two jobs of the autopilot. Each has its own switch.</summary>
public enum Half { Customers, Seo, System }

/// <summary>What the owner told the autopilot once. Every part may be missing until setup is finished.</summary>
public record Profile
{
    public string Business { get; init; } = "";
    /// <summary>What is sold, in the owner's words. Messages may say only this and <see cref="Facts"/>.</summary>
    public string Sells { get; init; } = "";
    public string IdealCustomer { get; init; } = "";
    /// <summary>What a first message offers, such as "a free website check".</summary>
    public string Offer { get; init; } = "";
    /// <summary>Kinds of business to look for: ids from <c>PlaceKinds</c>.</summary>
    public string[] Kinds { get; init; } = [];
    public Area[] Areas { get; init; } = [];
    public Goal Goal { get; init; } = new("reply", null);
    public Sender Sender { get; init; } = new("", "", "");
    /// <summary>The language messages and articles are written in: en or bn.</summary>
    public string Language { get; init; } = "en";
    /// <summary>True things about the business (prices, area served, years). Texts may use no other numbers or claims.</summary>
    public string[] Facts { get; init; } = [];
    public string Never { get; init; } = "";
    public string TimeZone { get; init; } = "Asia/Dhaka";
    /// <summary>The owner's own limit on new people a day. The warm-up limit still applies when it is lower.</summary>
    public int MostNewPerDay { get; init; } = 20;
    public int MostArticlesPerWeek { get; init; } = 1;
}

/// <summary>A box on the map with the name the owner typed.</summary>
public record Area(string Label, string Country, double West, double South, double East, double North);
/// <param name="Kind">reply, whatsapp, chithii, call or link: how an interested person goes on.</param>
public record Goal(string Kind, string? Value);
/// <summary>Who the messages come from. The postal address is required by law in several countries.</summary>
public record Sender(string Name, string Business, string PostalAddress, string? Phone = null);

/// <param name="Kind">email, phone, whatsapp, facebook, instagram, linkedin, website, other</param>
/// <param name="Type">For an email: role, business, person or unknown.</param>
public record Contact(string Kind, string Value, string SourceUrl, DateTime At, string? Type = null);
/// <summary>Something our own check saw on the lead's website. <paramref name="Text"/> is a sentence that may be quoted to them.</summary>
/// <param name="Id">no-https, broken-link, no-title, no-description, noindex, no-mobile, no-website, slow …</param>
public record Signal(string Id, string Text, string Url, DateTime At);
/// <summary>Somebody who asked to be contacted: when, the words next to the box, and where.</summary>
public record Consent(DateTime At, string Words, string Channel);

public record NewLead(string Name, string Source)
{
    public string? SourceUrl { get; init; }
    public string? Licence { get; init; }
    public string? ExternalId { get; init; }
    public string? Website { get; init; }
    public string? Phone { get; init; }
    public string? Email { get; init; }
    public string? EmailKind { get; init; }
    public string? Country { get; init; }
    public string? City { get; init; }
    public string? Address { get; init; }
    public string? Category { get; init; }
    public string? Language { get; init; }
    public Contact[] Contacts { get; init; } = [];
    public Consent? Consent { get; init; }
    /// <summary>What they wrote in a form.</summary>
    public string? Message { get; init; }
}

/// <summary>A row of the leads table.</summary>
public record Lead(string Id, string ProjectId, string Name, string? Domain, string? Phone, string? Email, string? EmailKind, string? Website, string? Country, string? City, string? Address,
    string? Category, string? Language, string Source, string? SourceUrl, string? Licence, string ContactsJson, string SignalsJson, int? Score, string ReasonsJson, string Stage, DateTime StageAt,
    string? LostReason, decimal? Value, string? Currency, string? ConsentJson, DateTime? CheckedAt, string? ChithiiId, DateTime CreatedAt)
{
    [NotMapped] public Contact[] Contacts => Json.Read<Contact[]>(ContactsJson) ?? [];
    [NotMapped] public Signal[] Signals => Json.Read<Signal[]>(SignalsJson) ?? [];
    [NotMapped] public string[] Reasons => Json.Read<string[]>(ReasonsJson) ?? [];
    [NotMapped] public Consent? Consent => Json.Read<Consent>(ConsentJson);
}

public static class Stage
{
    public const string New = "new", Contacted = "contacted", Replied = "replied", Interested = "interested", Won = "won", Lost = "lost";
    public static readonly string[] All = [New, Contacted, Replied, Interested, Won, Lost];
}

// ---- Mail ----

/// <param name="Automatic">Written by the program as an answer, so other programs do not answer it.</param>
/// <param name="Unsubscribe">The one-click address. Always set on a first message and its follow-ups.</param>
public record OutgoingMail(string To, string Subject, string Text, string MessageId, string? InReplyTo = null, string[]? References = null, string? Unsubscribe = null, bool Automatic = false);
/// <param name="State">sent, failed, or unknown when the line broke after the text was handed over: never send that again.</param>
/// <param name="Blocked">The other side refuses this sender, not this one address: stop sending.</param>
public record Sent(string State, string? Error = null, bool Permanent = false, bool Blocked = false);
/// <param name="Kind">reply, bounce, auto (out of office and other programs) or other</param>
public record IncomingMail(string MessageId, string? InReplyTo, string[] References, string From, string? FromName, string Subject, string Text, DateTime At, string Kind,
    string? BouncedAddress = null, string? BouncedMessageId = null, bool HardBounce = false);
/// <param name="MayWriteFirst">False for Gmail and other providers whose rules forbid writing to strangers; answering is always allowed.</param>
public record MailboxStatus(bool Connected, string? Address, bool MayWriteFirst, string? WhyNot, bool DnsOk, string? DnsProblem);

/// <summary>The team's own mailbox. Every call works for the team in <c>CostScope.Current</c>.</summary>
public interface IMailbox
{
    Task<MailboxStatus> Status(CancellationToken stop = default);
    Task<Sent> Send(OutgoingMail mail, CancellationToken stop = default);
    /// <summary>Hands over every message that came since the last time, oldest first. One whose handler throws comes again next time.</summary>
    Task<int> Read(Func<IncomingMail, Task> handle, CancellationToken stop = default);
    /// <summary>Whether the address's domain takes mail at all (MX records). Null when that could not be found out.</summary>
    Task<bool?> Reachable(string email, CancellationToken stop = default);
}

/// <summary>Reads a lead's own website: contacts, what is wrong with it, and the score.</summary>
public interface ILeadReader
{
    /// <summary>Reads it again and saves what it finds. Called when a lead is new, and right before a first message so its facts are still true.
    /// Null when the lead is gone or its website gave no answer: then what is saved is what was seen earlier, and nothing may be written from it.</summary>
    Task<Lead?> Refresh(string projectId, string leadId, CancellationToken stop = default);
}

// ---- Website ----

/// <summary>One page as the website's own system has it.</summary>
/// <param name="BodyEditable">False for pages made with a page builder: only the title and description may change.</param>
public record PageSnapshot(string Url, string? ObjectType, string? ObjectId, string? Title, string? SeoTitle, string? SeoDescription, string? Html, string? ModifiedAt, bool BodyEditable, JsonElement? Extra = null);
/// <summary>What to change; null leaves it as it is.</summary>
public record PageEdit(string? SeoTitle = null, string? SeoDescription = null, string? Html = null, string? JsonLd = null, NewPost? Create = null);
public record NewPost(string Title, string Html, string? Slug, string? SeoTitle, string? SeoDescription, string? Language, bool Publish);

/// <param name="Recipe">What found it: title, internal-link, schema, refresh, article …</param>
/// <param name="Title">One line for the owner: "Better title for /shop".</param>
public record ProposedChange(string Recipe, string? Url, string Title, string Reason, PageEdit Edit, string? ArticleId = null, object? Baseline = null);
/// <param name="Status">As in site_changes.status.</param>
public record ChangeResult(string Id, string Status, string Message, string? Url);

/// <summary>
/// The only way the program changes a website. It writes the row first, reads the page before and after, keeps what is needed to undo,
/// and hands the owner a text to paste when there is no way in.
/// </summary>
public interface ISiteWriter
{
    /// <summary>wordpress, github, paste, or null when nothing is connected.</summary>
    Task<string?> Kind(string projectId);
    Task<PageSnapshot?> Read(string projectId, string url, CancellationToken stop = default);
    /// <summary>Adds the change. It waits for the owner when <paramref name="ask"/> is true, and is made right away otherwise.</summary>
    Task<ChangeResult> Propose(string projectId, ProposedChange change, bool ask, CancellationToken stop = default);
    /// <summary>Makes a waiting change.</summary>
    Task<ChangeResult> Apply(string projectId, string changeId, CancellationToken stop = default);
    /// <summary>Puts back what was there, unless a person changed the page since.</summary>
    Task<ChangeResult> Undo(string projectId, string changeId, CancellationToken stop = default);
}

/// <summary>Moves an interested lead's conversation to Chithii. Does nothing when Chithii is not connected.</summary>
public interface IHandover
{
    Task<bool> Connected(string projectId);
    /// <summary>Once per lead. <paramref name="summary"/> is for the people who read it there.</summary>
    Task Give(Lead lead, string summary, CancellationToken stop = default);
    /// <summary>Where this lead can go on talking: the goal's WhatsApp, chat, phone or page. Null when the goal is just to reply.</summary>
    Task<string?> Link(string projectId, Lead? lead = null);
}
