using Hangfire;
using Microsoft.EntityFrameworkCore;
using Seo.Api.Core;
using Seo.Api.Crawl;
using Seo.Api.Data;
using Seo.Api.Features.Tools;

namespace Seo.Api.Autopilot;

/// <summary>The "free website check": one page, read by the app's own page check.</summary>
public static class SiteCheck
{
    public record Problem(string Id, string Title, string How);
    public record Result(string Url, int Score, string Band, Problem[] Problems);

    // Anyone on the internet can start one, so only a few run at a time.
    static readonly SemaphoreSlim Running = new(3);

    public static async Task<(Result? Result, string? Why)> Run(PublicWeb web, string address, CancellationToken stop)
    {
        var (url, wrong) = await PageFetch.Typed(web, address);
        if (url is null) return (null, wrong);
        if (!new Uri(url).IsDefaultPort) return (null, "Enter a normal website address, without a port number.");
        if (!await Running.WaitAsync(TimeSpan.FromSeconds(5), stop)) return (null, "Many checks are running right now. Please try again in a minute.");
        try
        {
            using var limit = CancellationTokenSource.CreateLinkedTokenSource(stop);
            limit.CancelAfter(TimeSpan.FromSeconds(25));
            var (chain, html, message) = await PageFetch.Html(web, url, limit.Token);
            if (chain is null) return (null, message);
            using var held = chain;
            var page = PageReader.Read(html, new CrawledPage(Urls.Normalize(chain.Url, keepTracking: true) ?? chain.Url, chain.Status, "ok", chain.Hops[^1].Ms)
            {
                XRobotsTag = chain.Response!.Headers.TryGetValues("X-Robots-Tag", out var robots) ? string.Join(",", robots) : null,
            });
            var report = PageCheck.Report(page, PageCheck.Extras(html, chain.Url), []);
            return (new(chain.Url, report.Score, report.Band, [.. report.Fixes.Select(f => new Problem(f.Id, f.Title, f.How))]), null);
        }
        catch (OperationCanceledException) when (!stop.IsCancellationRequested) { return (null, PageFetch.Say("timeout")); }
        finally { Running.Release(); }
    }

    static readonly Dictionary<string, string> Bangla = new()
    {
        ["noindex"] = "এই পাতা Google-কে দেখাতে নিষেধ করছে", ["javascript"] = "স্ক্রিপ্ট না চললে পাতাটি ফাঁকা থাকে", ["title-missing"] = "পাতার কোনো শিরোনাম নেই", ["title-length"] = "শিরোনামের দৈর্ঘ্য ঠিক নেই",
        ["description-missing"] = "পাতার কোনো বিবরণ নেই", ["description-length"] = "বিবরণের দৈর্ঘ্য ঠিক নেই", ["viewport"] = "পাতাটি মোবাইলের জন্য তৈরি নয়", ["h1-missing"] = "মূল হেডিং নেই", ["h1-many"] = "একাধিক মূল হেডিং আছে",
        ["heading-order"] = "হেডিংগুলোর ক্রম ঠিক নেই", ["thin"] = "লেখা খুব কম", ["https"] = "পাতাটি নিরাপদ (https) নয়", ["mixed"] = "কিছু ফাইল https ছাড়া আসছে", ["alt"] = "কিছু ছবির বর্ণনা নেই",
        ["canonical-missing"] = "পছন্দের ঠিকানা বলা নেই", ["canonical-other"] = "Google-কে অন্য ঠিকানা দেখানো হচ্ছে", ["social"] = "শেয়ার করলে লিংকটি সাদামাটা দেখাতে পারে", ["lang"] = "পাতার ভাষা বলা নেই",
        ["favicon"] = "সাইটের আইকন নেই", ["slow"] = "সার্ভার ধীরে উত্তর দিচ্ছে",
    };

    public static string Title(Problem p, string language) => language == "bn" && Bangla.TryGetValue(p.Id, out var t) ? t : p.Title;
}

/// <summary>Sends the full list to the person who asked for it, from the team's own mailbox. Never tried twice.</summary>
public class SiteReportMail(SeoDb db, IMailbox mailbox, LeadBook leads, AutopilotState state)
{
    record Entry(string ProjectId, string? LeadId, string Contact, string ResultJson);

    [AutomaticRetry(Attempts = 0)]
    public async Task Send(string entryId)
    {
        var entry = (await db.Database.SqlQuery<Entry>($"select project_id as \"ProjectId\", lead_id as \"LeadId\", contact as \"Contact\", result::text as \"ResultJson\" from inbound_entries where id = {entryId} and mailed_at is null and result is not null").ToListAsync()).FirstOrDefault();
        if (entry is null || Json.Read<SiteCheck.Result>(entry.ResultJson) is not { } result) return;
        var project = await db.Projects.AsNoTracking().FirstOrDefaultAsync(p => p.Id == entry.ProjectId && p.ArchivedAt == null);
        if (project is null) return;
        Providers.CostScope.Current = AutopilotState.Scope(project);
        var row = await state.Read(project.Id);
        var box = await mailbox.Status();
        // The pause button wins, and somebody who said stop gets nothing even if a stranger types their address.
        if (row.PausedAt is not null || !box.Connected || await leads.Blocked(project.OrganizationId, entry.Contact, null, null)) return;
        // Anyone can type any address: one report a day to it, and thirty a day in all.
        var sent = await db.Database.SqlQuery<int>($"""
            select case when exists (select 1 from inbound_entries where project_id = {project.Id} and lower(contact) = lower({entry.Contact}) and mailed_at > now() - interval '1 day') then 1000
              else (select count(*)::int from inbound_entries where project_id = {project.Id} and mailed_at > now() - interval '1 day') end as "Value"
            """).SingleAsync();
        if (sent >= 30) return;
        // Claimed first, so a restart never sends it twice.
        if (await db.Database.ExecuteSqlAsync($"update inbound_entries set mailed_at = now() where id = {entryId} and mailed_at is null") == 0) return;

        var sender = row.Profile.Sender;
        var business = Business(row.Profile, project.Name);
        var bn = row.Profile.Language == "bn";
        var list = result.Problems.Length == 0 ? (bn ? "বড় কোনো সমস্যা পাইনি।" : "We found no problems on that page.")
            : string.Join("\n\n", result.Problems.Select((p, i) => $"{i + 1}. {SiteCheck.Title(p, row.Profile.Language)}\n   {p.How}"));
        var footer = string.Join("\n", new[] { sender.Name, business, sender.PostalAddress }.Where(s => !string.IsNullOrWhiteSpace(s)));
        var text = bn
            ? $"আপনি আমাদের ফর্মে ওয়েবসাইট চেক চেয়েছিলেন।\n{result.Url}\nস্কোর: ১০০-তে {result.Score}\n\n{list}\n\n{footer}\n\nআর ইমেইল না চাইলে STOP লিখে উত্তর দিন।"
            : $"You asked for a website check on our form.\n{result.Url}\nScore: {result.Score} out of 100\n\n{list}\n\n{footer}\n\nIf you want no more mail from us, answer STOP.";
        var subject = bn ? "আপনার ওয়েবসাইট চেকের ফল" : "Your website check";
        var at = box.Address?.Split('@').LastOrDefault() ?? "localhost";
        var messageId = $"<{Guid.NewGuid():N}@{at}>";
        var outcome = await mailbox.Send(new(entry.Contact, subject, text, messageId, Automatic: true));
        if (entry.LeadId is null) return;
        await db.Database.ExecuteSqlAsync($"""
            insert into lead_messages (id, project_id, lead_id, direction, status, subject, body, rule, message_id, sent_at, error)
            values ({Guid.NewGuid().ToString()}, {project.Id}, {entry.LeadId}, 'out', {outcome.State}, {subject}, {text}, 'asked for it on the form', {messageId}, {(outcome.State == "sent" ? DateTime.UtcNow : (DateTime?)null)}, {outcome.Error})
            """);
        if (outcome.State != "sent") return;
        await leads.Move(project.Id, entry.LeadId, Stage.Contacted);
        await state.Log(project.Id, Half.Customers, "form", "Sent a website check report to somebody who asked for it.", $"/p/{project.Id}/customers?lead={entry.LeadId}");
    }

    public static string Business(Profile profile, string projectName) =>
        profile.Business is { Length: > 0 } b ? b : profile.Sender.Business is { Length: > 0 } s ? s : projectName;
}
