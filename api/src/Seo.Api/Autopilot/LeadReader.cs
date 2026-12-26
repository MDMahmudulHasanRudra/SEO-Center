using System.Collections.Concurrent;
using System.Globalization;
using System.Net.Sockets;
using System.Security.Authentication;
using System.Text.Json;
using System.Text.Json.Nodes;
using System.Text.RegularExpressions;
using AngleSharp.Dom;
using AngleSharp.Html.Parser;
using Microsoft.EntityFrameworkCore;
using Seo.Api.Autopilot.Finder;
using Seo.Api.Core;
using Seo.Api.Crawl;
using Seo.Api.Data;

namespace Seo.Api.Autopilot;

// Owned by the package "finder".
[Service(As = typeof(ILeadReader))]
public partial class LeadReader(LeadBook book, SeoDb db, PublicWeb web, AutopilotState state, IConfiguration config) : ILeadReader
{
    const int MoreThanHome = 4, MostHtml = 1_500_000;
    static readonly ConcurrentDictionary<string, DateTime> Next = new(StringComparer.OrdinalIgnoreCase);

    public async Task<Lead?> Refresh(string projectId, string leadId, CancellationToken stop = default)
    {
        if (await book.Find(projectId, leadId) is not { } lead) return null;
        var now = DateTime.UtcNow;
        var found = new List<Contact>();
        var signals = new List<Signal>();
        var website = lead.Website;
        var domain = LeadBook.Domain(website);
        var dropped = lead.Contacts.Any(c => c.Type == "not-in-use");
        var (answered, unreadable) = (false, false);

        if (domain is not null)
        {
            var site = await Visit(lead, website!, stop);
            found = site.Contacts;
            // No answer says nothing about what was seen before, so that stays.
            unreadable = site is { Answered: false, NotTheirs: false, Signals.Count: 0 };
            signals = unreadable ? [.. lead.Signals] : site.Signals;
            answered = site.Answered;
            if (site.NotTheirs)
            {
                // A parked or unrelated address is not their website: forget it, and do not claim they have none.
                found = [new("other", website!, website!, now, "not-in-use")];
                (website, domain, signals) = (null, null, []);
            }
        }
        else if (!dropped && (!string.IsNullOrWhiteSpace(website) || lead.Source == "places"))
            signals.Add(new("no-website", string.IsNullOrWhiteSpace(website) ? "We found no website listed for your business." : "We found only a social media or shared page for your business, not a website of its own.", website ?? "", now));

        var own = LeadBook.Domain(lead.Website);
        // What the site itself says comes first; what an earlier read saw there is replaced by what is there now, when it answered.
        var contacts = found.Concat(lead.Contacts.Where(c => !answered || LeadBook.Domain(c.SourceUrl) != own || c.Type == "not-in-use")).DistinctBy(c => (c.Kind, c.Value)).Take(30).ToArray();

        var (email, kind, phone) = (lead.Email, lead.EmailKind, lead.Phone);
        // Only before the first message: a conversation keeps its address.
        if (lead.Stage == Stage.New && lead.Consent is null)
        {
            var organization = await db.Projects.Where(p => p.Id == projectId).Select(p => p.OrganizationId).FirstAsync(stop);
            var best = found.Where(c => c.Kind == "email").OrderBy(c => c.Type switch { "role" => 0, "business" => 1, "unknown" => 2, _ => 3 }).FirstOrDefault();
            // The listing's address is kept while the site still shows it, or shows nothing better.
            if (best is not null && (email is null || (lead.Source == "places" && !found.Any(c => c.Value == email) && best.Type is "role" or "business"))
                && !await book.Blocked(organization, best.Value, null, null))
                (email, kind) = (best.Value, best.Type);
        }
        phone ??= found.FirstOrDefault(c => c.Kind is "phone" or "whatsapp")?.Value;

        var profile = (await state.Read(projectId)).Profile;
        var (score, reasons) = Score(lead with { Email = email, EmailKind = kind, Phone = phone, Website = website }, signals, profile);
        await db.Database.ExecuteSqlAsync($"""
            update leads set email = {email}, email_kind = {kind}, phone = {phone}, website = {website}, domain = case when {website}::text is null then null else domain end,
              contacts = {Json.Write(contacts)}::jsonb, signals = {Json.Write(signals)}::jsonb, score = {score}, reasons = {Json.Write(reasons)}::jsonb, checked_at = now(),
              unreadable_at = case when {unreadable} then now() end, updated_at = now()
            where id = {leadId} and project_id = {projectId}
            """, stop);
        return unreadable ? null : await book.Find(projectId, leadId);
    }

    // ---- Score ----

    static readonly Dictionary<string, int> Weights = new() { ["no-website"] = 20, ["noindex"] = 15, ["broken-link"] = 12, ["no-https"] = 12, ["no-mobile"] = 10, ["no-title"] = 8, ["no-description"] = 6 };

    /// <summary>0 to 100: how well they fit (30), how they can be reached (40) and how much help they could use (30).</summary>
    public static (int Score, string[] Reasons) Score(Lead lead, IReadOnlyList<Signal> signals, Profile profile)
    {
        var score = 0;
        var reasons = new List<string>();
        var kind = profile.Kinds.Select(PlaceKinds.Find).FirstOrDefault(k => k is not null && string.Equals(k.Label, lead.Category, StringComparison.OrdinalIgnoreCase));
        if (kind is not null) { score += 20; reasons.Add($"One of the kinds you look for: {kind.Label.ToLowerInvariant()}"); }
        var area = profile.Areas.FirstOrDefault(a => new[] { lead.City, lead.Address }.Any(t => t?.Contains(a.Label.Split(',')[0], StringComparison.OrdinalIgnoreCase) == true));
        if (area is not null || lead.Source == "places") { score += 10; reasons.Add(area is not null ? $"In {area.Label.Split(',')[0]}" : "In an area you chose"); }

        var reach = 0;
        if (lead.Email is not null)
        {
            var shared = lead.EmailKind is "role" or "business";
            reach += shared ? 30 : 15;
            reasons.Add(shared ? "Has a business email address" : "Has an email address, maybe a personal one");
        }
        if (lead.Phone is not null) { reach += 10; reasons.Add("Has a phone number"); }
        if (lead.Email is null) reasons.Add("No email address found, so no message can be sent");
        score += Math.Min(reach, 40);

        score += Math.Min(signals.Sum(s => Weights.GetValueOrDefault(s.Id)), 30);
        if (signals.Any(s => s.Id == "no-website")) reasons.Add("Has no website of its own");
        else if (signals.Count > 0) reasons.Add(signals.Count == 1 ? "We found 1 problem on their website" : $"We found {signals.Count} problems on their website");
        return (Math.Min(score, 100), [.. reasons]);
    }

    // ---- Reading the website ----

    record Site(List<Contact> Contacts, List<Signal> Signals, bool NotTheirs = false, bool Answered = false);
    /// <param name="Status">0 when no answer came: unknown, never broken.</param>
    record Page(int Status, string Html, string Url, bool Blocked = false, bool BadCertificate = false, bool Refused = false);

    async Task<Site> Visit(Lead lead, string website, CancellationToken stop)
    {
        var nothing = new Site([], []);
        var text = website.Trim();
        if (!Uri.TryCreate(text.Contains("://") ? text : "https://" + text, UriKind.Absolute, out var listed) || listed.Scheme is not ("http" or "https")) return nothing;
        var secure = new UriBuilder(listed) { Scheme = "https", Port = listed.IsDefaultPort ? -1 : listed.Port }.Uri;

        var rules = new Dictionary<string, Robots?>();
        var home = await Fetch(secure.AbsoluteUri, rules, stop);
        var plain = false;
        Page? failed = null;
        if (home is { Status: 0 } && (home.BadCertificate || home.Refused))
        {
            failed = home;
            home = await Fetch(new UriBuilder(listed) { Scheme = "http", Port = listed.IsDefaultPort ? -1 : listed.Port }.Uri.AbsoluteUri, rules, stop);
            plain = home is { Status: >= 200 and < 300 };
        }
        if (home is null || home.Status == 0 || home.Blocked) return nothing;
        var now = DateTime.UtcNow;
        var url = new Uri(home.Url);
        if (home.Status is 404 or 410) return new([], [new("broken-link", $"Your website address leads to an error page ({home.Status}).", home.Url, now)]);
        if (home.Status >= 300) return nothing;

        var doc = new HtmlParser().ParseDocument(home.Html);
        var read = PageReader.Read(home.Html, new CrawledPage(home.Url, home.Status, "ok", 0));
        var words = doc.Body?.TextContent ?? "";
        if (NotTheirs(lead, url, read.Title, words)) return new([], [], true);

        var signals = new List<Signal>();
        void Seen(string id, string sentence, string at) => signals.Add(new(id, sentence, at, now));
        // Said only when the secure address was really tried and failed.
        if (plain && url.Scheme == "http") Seen("no-https", failed!.BadCertificate ? "Browsers warn visitors that your website's security certificate is not valid." : "Your website does not open on a secure (https) address, so browsers mark it \"Not secure\".", home.Url);
        if (!read.Indexable) Seen("noindex", "Your home page tells Google not to show it in search results (noindex).", home.Url);
        // A page that fills itself in with JavaScript may set these later.
        if (!read.JavascriptShell)
        {
            if (read.Title == "") Seen("no-title", "Your home page has no page title, the line Google shows as the headline.", home.Url);
            if (read.Description == "") Seen("no-description", "Your home page has no description for search results, so Google picks its own text.", home.Url);
            if (doc.QuerySelector("meta[name=viewport i]") is null) Seen("no-mobile", "Your home page is not set up for phone screens (no viewport setting).", home.Url);
        }

        var contacts = new List<Contact>();
        Collect(lead, doc, home.Url, contacts);
        var more = doc.QuerySelectorAll("a[href]").Select(a => (Link: Urls.Normalize(a.GetAttribute("href")!.Trim(), home.Url), Label: a.TextContent.Trim()))
            .Where(a => a.Link is not null && Urls.SameSite(a.Link, home.Url) && Urls.Loose(a.Link) != Urls.Loose(home.Url))
            .Select(a => (a.Link, Contact: Wanted().Match(new Uri(a.Link!).AbsolutePath + " " + a.Label) is { Success: true } m ? (bool?)!m.Value.StartsWith("about", StringComparison.OrdinalIgnoreCase) : null))
            .Where(a => a.Contact is not null).DistinctBy(a => a.Link).OrderByDescending(a => a.Contact).Take(MoreThanHome).ToList();
        foreach (var (link, isContact) in more)
        {
            var page = await Fetch(link!, rules, stop);
            if (page is null || page.Blocked) continue;
            if (page.Status is 404 or 410)
            {
                // Asked twice: a page that fails once is not broken.
                if (await Fetch(link!, rules, stop) is { Status: 404 or 410 } again && !signals.Any(s => s.Id == "broken-link"))
                    Seen("broken-link", $"Your {(isContact == true ? "contact" : "about")} page link {Uri.UnescapeDataString(new Uri(link!).AbsolutePath)} leads to an error page ({again.Status}).", link!);
                continue;
            }
            if (page.Status is >= 200 and < 300) Collect(lead, new HtmlParser().ParseDocument(page.Html), page.Url, contacts);
        }
        return new(contacts.DistinctBy(c => (c.Kind, c.Value)).ToList(), signals, Answered: true);
    }

    /// <summary>Null when robots.txt says no, or could not be read: then nothing is known.</summary>
    async Task<Page?> Fetch(string url, Dictionary<string, Robots?> rules, CancellationToken stop)
    {
        var origin = new Uri(url).GetLeftPart(UriPartial.Authority);
        if (!rules.TryGetValue(origin, out var robots))
        {
            var file = await Get(origin + "/robots.txt", stop);
            // A missing file allows everything; a failing or silent one forbids it. A refused or insecure connection is left to the page request to explain.
            robots = file.BadCertificate || file.Refused || file.Status is >= 400 and < 500 && file.Status != 429 ? new Robots(null) : file.Status is >= 200 and < 300 ? new Robots(file.Html) : null;
            rules[origin] = robots;
        }
        if (robots is null || !robots.Allows(url)) return null;
        var page = await Get(url, stop);
        return page with { Blocked = PageReader.Classify(page.Status, false, page.Html.Length > 4000 ? page.Html[..4000] : page.Html) is "blocked" or "rate_limited" || page.Status >= 500 };
    }

    async Task<Page> Get(string url, CancellationToken stop)
    {
        try
        {
            for (var hop = 0; hop <= 5; hop++)
            {
                await Wait(new Uri(url).Host, stop);
                using var response = await web.Send(url, timeout: TimeSpan.FromSeconds(12), stop: stop);
                if ((int)response.StatusCode is < 300 or >= 400) return new((int)response.StatusCode, await PublicWeb.Text(response, MostHtml), url);
                if (response.Headers.Location is not { } location || !Uri.TryCreate(new Uri(url), location, out var next) || next.Scheme is not ("http" or "https")) break;
                url = next.AbsoluteUri;
            }
            return new(0, "", url);
        }
        catch (Exception e) when (e is HttpRequestException or OperationCanceledException or IOException or AppError or SocketException && !stop.IsCancellationRequested)
        {
            var causes = new List<Exception>();
            for (Exception? x = e; x is not null; x = x.InnerException) causes.Add(x);
            return new(0, "", url, BadCertificate: causes.Any(x => x is AuthenticationException), Refused: causes.OfType<SocketException>().Any(x => x.SocketErrorCode == SocketError.ConnectionRefused));
        }
    }

    /// <summary>Two seconds between requests to one host, across all jobs.</summary>
    async Task Wait(string host, CancellationToken stop)
    {
        var gap = TimeSpan.FromSeconds(config.GetValue("Finder:GapSeconds", 2.0));
        while (true)
        {
            var now = DateTime.UtcNow;
            var free = Next.GetOrAdd(host, now);
            if (free <= now && Next.TryUpdate(host, now + gap, free)) return;
            if (free > now) await Task.Delay(free - now, stop);
        }
    }

    [GeneratedRegex(@"contact|about|যোগাযোগ|আমাদের সম্পর্কে", RegexOptions.IgnoreCase)] private static partial Regex Wanted();
    [GeneratedRegex(@"domain (name )?(is |may be )?for sale|buy this domain|this domain (is|has been) parked|parked free|domain parking|account (has been )?suspended|website is coming soon.{0,40}(godaddy|namecheap|hostinger)|default web ?page|welcome to nginx|apache2 (ubuntu )?default page", RegexOptions.IgnoreCase)] private static partial Regex Parked();
    [GeneratedRegex(@"[A-Za-z0-9._%+'-]{1,64}@[A-Za-z0-9.-]+\.[A-Za-z]{2,24}")] private static partial Regex Mail();
    static readonly string[] Generic = ["the", "and", "ltd", "limited", "company", "bangladesh", "dhaka", "shop", "store", "center", "centre", "group", "international"];

    static bool NotTheirs(Lead lead, Uri url, string title, string text)
    {
        if (Parked().IsMatch(title) || text.Length < 2000 && Parked().IsMatch(text)) return true;
        // Unrelated: only judged when there is plenty of English text and not one trace of them in it.
        if (text.Length < 600 || text.Count(c => c > 0x2FF && char.IsLetter(c)) > text.Length / 10) return false;
        var words = Regex.Split(lead.Name.ToLowerInvariant(), "[^a-z0-9]+").Where(w => w.Length >= 3 && !Generic.Contains(w)).ToList();
        if (words.Count == 0) return false;
        var digits = string.Concat((lead.Phone ?? "").Where(char.IsAsciiDigit));
        var everything = $"{url.Host} {title} {text}".ToLowerInvariant();
        return !words.Any(everything.Contains) && !(digits.Length >= 8 && string.Concat(text.Where(char.IsAsciiDigit)).Contains(digits[^8..]))
            && !(lead.Email is { } email && LeadBook.Domain(email[(email.IndexOf('@') + 1)..]) is { } mine && mine == LeadBook.Domain(url.Host));
    }

    void Collect(Lead lead, IDocument doc, string url, List<Contact> into)
    {
        var now = DateTime.UtcNow;
        var domain = LeadBook.Domain(url);
        void Email(string? text)
        {
            if (LeadBook.Email(text) is not { } email) return;
            var host = email[(email.IndexOf('@') + 1)..];
            // Another company's address on the page is usually whoever built it.
            if (LeadBook.SharedHosts.Contains(host) || domain is not null && LeadBook.Domain(host) == domain)
                into.Add(new("email", email, url, now, LeadBook.KindOf(email, lead.Name, domain)));
        }
        void Phone(string? text, string kind = "phone")
        {
            if (LeadBook.Phone(text, lead.Country) is { } phone) into.Add(new(kind, phone, url, now));
        }
        void Social(string? link)
        {
            if (!Uri.TryCreate(link, UriKind.Absolute, out var u) || u.Scheme is not ("http" or "https") || u.AbsolutePath.Length < 2 || u.AbsolutePath.Contains("share", StringComparison.OrdinalIgnoreCase) || u.AbsolutePath.StartsWith("/intent") || u.AbsolutePath.StartsWith("/tr")) return;
            var host = u.Host.ToLowerInvariant();
            var kind = host.EndsWith("facebook.com") ? "facebook" : host.EndsWith("instagram.com") ? "instagram" : host.EndsWith("linkedin.com") ? "linkedin" : null;
            if (kind is not null) into.Add(new(kind, u.AbsoluteUri, url, now));
        }
        foreach (var script in doc.QuerySelectorAll("script[type='application/ld+json']"))
        {
            JsonNode? data;
            try { data = JsonNode.Parse(script.TextContent); }
            catch (JsonException) { continue; }
            Walk(data, 0);
        }
        void Walk(JsonNode? node, int depth)
        {
            if (depth > 6) return;
            if (node is JsonArray list) { foreach (var item in list) Walk(item, depth + 1); return; }
            if (node is not JsonObject o) return;
            foreach (var (name, value) in o)
            {
                if (value is JsonValue v && v.GetValueKind() == JsonValueKind.String)
                {
                    if (name == "email") Email(v.GetValue<string>());
                    else if (name == "telephone") Phone(v.GetValue<string>());
                    else if (name == "sameAs") Social(v.GetValue<string>());
                }
                else if (name == "sameAs" && value is JsonArray same) foreach (var s in same) Social(s?.ToString());
                else Walk(value, depth + 1);
            }
        }
        foreach (var a in doc.QuerySelectorAll("a[href]"))
        {
            var href = a.GetAttribute("href")!.Trim();
            if (href.StartsWith("mailto:", StringComparison.OrdinalIgnoreCase)) Email(Uri.UnescapeDataString(href));
            else if (href.StartsWith("tel:", StringComparison.OrdinalIgnoreCase)) Phone(Uri.UnescapeDataString(href[4..]));
            else if (Uri.TryCreate(href, UriKind.Absolute, out var u) && u.Host.ToLowerInvariant() is "wa.me" or "api.whatsapp.com" or "web.whatsapp.com")
                // These addresses always carry the country code.
                Phone("+" + (u.Host.Equals("wa.me", StringComparison.OrdinalIgnoreCase) ? u.AbsolutePath.Trim('/') : Microsoft.AspNetCore.WebUtilities.QueryHelpers.ParseQuery(u.Query).GetValueOrDefault("phone").ToString()).TrimStart('+', ' '), "whatsapp");
            else Social(href);
        }
        foreach (var hidden in doc.QuerySelectorAll("script,style,noscript").ToList()) hidden.Remove();
        foreach (Match m in Mail().Matches(doc.Body?.TextContent ?? "")) Email(m.Value.TrimEnd('.'));
    }
}
