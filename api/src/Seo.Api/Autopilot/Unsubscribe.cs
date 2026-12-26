using System.Net;
using Microsoft.EntityFrameworkCore;
using Seo.Api.Core;
using Seo.Api.Data;

namespace Seo.Api.Autopilot;

/// <summary>
/// /u/{token}: no sign-in, never expires. GET only shows a button, because mail scanners open links; POST blocks, also the
/// one-click POST a mail program makes by itself (RFC 8058).
/// </summary>
public static class Unsubscribe
{
    public static void Map(WebApplication app)
    {
        app.MapGet("/u/{token}", (string token, Secrets secrets) => Read(secrets, token) is null ? Broken()
            : Page("Stop these emails?", "<form method=\"post\"><button type=\"submit\">Yes, stop writing to me</button></form>"));
        app.MapPost("/u/{token}", async (string token, Secrets secrets, SeoDb db, LeadBook book) =>
        {
            if (Read(secrets, token) is not var (organization, projectId, leadId, email)) return Broken();
            if (await db.Projects.AnyAsync(p => p.Id == projectId && p.OrganizationId == organization) && await book.Find(projectId, leadId) is { } lead)
            {
                await book.Block(projectId, lead, "Unsubscribed.", whole: true);
                await book.Move(projectId, lead.Id, Stage.Lost, "Unsubscribed");
                await book.Event(lead.Id, "reply", "Unsubscribed by the link in the email.");
            }
            // The address in the link counts even when the lead was changed or deleted since.
            await book.Block(organization, "email", email, "Unsubscribed.");
            await db.Database.ExecuteSqlAsync($"update lead_messages set status = 'cancelled' where direction = 'out' and status in ('waiting', 'queued') and lead_id in (select l.id from leads l join projects p on p.id = l.project_id where p.organization_id = {organization} and l.email = {email})");
            return Page("Done", "<p>You will not get any more emails from us.</p>");
        });
    }

    static (string Organization, string Project, string Lead, string Email)? Read(Secrets secrets, string token) =>
        secrets.Open(token)?.Split('\n') is ["u1", var organization, var project, var lead, var email] ? (organization, project, lead, email) : null;

    static IResult Broken() => Page("This link does not work", "<p>Answer the email with the word STOP and you will not get any more.</p>", 404);

    static IResult Page(string title, string body, int status = 200) => Results.Content(
        $"<!doctype html><html lang=\"en\"><head><meta charset=\"utf-8\"><meta name=\"viewport\" content=\"width=device-width,initial-scale=1\"><meta name=\"robots\" content=\"noindex\"><title>{WebUtility.HtmlEncode(title)}</title>" +
        "<style>:root{color-scheme:light dark}body{font:16px/1.5 system-ui,sans-serif;max-width:28rem;margin:4rem auto;padding:0 1rem;text-align:center}button{font:inherit;padding:.6rem 1.2rem;cursor:pointer}</style></head>" +
        $"<body><h1>{WebUtility.HtmlEncode(title)}</h1>{body}</body></html>", "text/html; charset=utf-8", statusCode: status);
}
