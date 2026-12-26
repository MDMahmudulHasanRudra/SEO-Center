using System.Security.Cryptography;
using System.Text;
using System.Text.Json.Nodes;
using Microsoft.EntityFrameworkCore;
using Seo.Api.Core;
using Seo.Api.Data;
using Seo.Api.Integrations;
using Seo.Api.Providers;

namespace Seo.Api.Autopilot;

/// <summary>What Chithii tells us: POST /hooks/chithii/{key}.</summary>
public static class ChithiiHooks
{
    public static void Map(WebApplication app) => app.MapPost("/hooks/chithii/{key}", Receive);

    static async Task<IResult> Receive(string key, HttpRequest request, SettingsStore store, IConfiguration config, SeoDb db, LeadBook book, AutopilotState state, CancellationToken stop)
    {
        // The key in the address says whose secret signs the request; it gives no rights by itself.
        string? team = null, secret = null;
        foreach (var candidate in store.Teams.Prepend(store.ServerTeam).OfType<string>())
        {
            CostScope.Current = CostScope.For(candidate);
            if (config["Chithii:HookKey"] != key) continue;
            (team, secret) = (candidate, config["Chithii:WebhookSecret"]);
            break;
        }
        if (team is null) return Results.NotFound();

        var buffer = new char[65537];
        using var reader = new StreamReader(request.Body, Encoding.UTF8);
        var length = await reader.ReadBlockAsync(buffer, stop);
        if (length == buffer.Length) return Results.StatusCode(413);
        var body = new string(buffer, 0, length);
        if (secret is not { Length: > 0 } || !Signed(request.Headers["X-Chithii-Signature"].ToString(), body, secret, DateTimeOffset.UtcNow)) return Results.Unauthorized();

        JsonNode? message;
        try { message = JsonNode.Parse(body) as JsonObject; }
        catch (System.Text.Json.JsonException) { message = null; }
        // The id inside the signed body, not the header, which anyone who saw one request could change.
        if (message?["id"].Text() is not { Length: > 0 and <= 200 } eventId) return Results.BadRequest();
        if (message["event"].Text() != "lead.stage_changed") return Results.Ok();
        var data = message["data"] as JsonObject;
        var stage = data?["to"].Text()?.ToLowerInvariant();
        if (data?["leadId"].Text() is not { } remote || stage is not (Stage.Won or Stage.Lost)) return Results.Ok();

        if (await db.Database.ExecuteSqlAsync($"insert into chithii_events (organization_id, event_id) values ({team}, {eventId}) on conflict do nothing", stop) == 0) return Results.Ok();
        try
        {
            foreach (var lead in await book.Where("l.chithii_id = {0} and l.project_id in (select id from projects where organization_id = {1})", remote, team))
                if (await book.Move(lead.ProjectId, lead.Id, stage, stage == Stage.Lost ? "Closed in Chithii" : null, "Chithii"))
                    await state.Log(lead.ProjectId, Half.Customers, stage, $"{lead.Name} is marked {stage} in Chithii.", $"/p/{lead.ProjectId}/customers?lead={lead.Id}", lead.Id);
        }
        catch
        {
            // Chithii sends it again, and then it has to count.
            await db.Database.ExecuteSqlAsync($"delete from chithii_events where organization_id = {team} and event_id = {eventId}", CancellationToken.None);
            throw;
        }
        return Results.Ok();
    }

    /// <summary>"t=unix seconds,v1=hex HMAC-SHA256 of t.body", no older or newer than five minutes.</summary>
    public static bool Signed(string header, string body, string secret, DateTimeOffset now)
    {
        var parts = header.Split(',').Select(p => p.Trim().Split('=', 2)).Where(p => p.Length == 2).ToLookup(p => p[0], p => p[1]);
        if (parts["t"].FirstOrDefault() is not { } t || !long.TryParse(t, out var at) || Math.Abs(now.ToUnixTimeSeconds() - at) > 300) return false;
        var expected = Encoding.ASCII.GetBytes(Convert.ToHexStringLower(HMACSHA256.HashData(Encoding.UTF8.GetBytes(secret), Encoding.UTF8.GetBytes($"{t}.{body}"))));
        return parts["v1"].Any(v => CryptographicOperations.FixedTimeEquals(expected, Encoding.ASCII.GetBytes(v)));
    }
}
