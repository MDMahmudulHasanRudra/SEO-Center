using System.ComponentModel.DataAnnotations;
using Microsoft.EntityFrameworkCore;
using Seo.Api.Core;
using Seo.Api.Data;

namespace Seo.Api.Alerts;

/// <summary>The "Where alerts go" panel.</summary>
public class AlertSettings(SeoDb db, AlertSender sender)
{
    public record SetInput([Required] string Channel, bool On, string[]? Kinds = null);
    public record TestInput([Required] string Channel);
    public record Sent(string Channel, string Title, string Status, string? Error, DateTime At);

    // Every team's projects post to the chats that team connected itself.
    IChannel Find(string id) => sender.Channels.FirstOrDefault(c => c.Channel == id) ?? throw AppError.NotFound();

    [Rpc("alerts/get")]
    public async Task<object> Get(Ctx ctx)
    {
        var routes = await sender.Routes(ctx.ProjectId);
        return new
        {
            ctx.UserEmail,
            Channels = sender.Channels.Select(c =>
            {
                var route = routes.FirstOrDefault(r => r.Channel == c.Channel && (c.Channel != "email" || r.UserId == ctx.UserId));
                return new { Id = c.Channel, Name = c.Label, c.Connected, On = route is not null, Kinds = route?.Kinds.Split(',', StringSplitOptions.RemoveEmptyEntries) ?? AlertSender.Kinds };
            }).ToList(),
            Log = await db.Database.SqlQuery<Sent>($"select channel as \"Channel\", title as \"Title\", status as \"Status\", error as \"Error\", created_at as \"At\" from alert_log where project_id = {ctx.ProjectId} order by id desc limit 10").ToListAsync(),
        };
    }

    [Rpc("alerts/set")]
    public async Task<object> Set(Ctx ctx, SetInput input)
    {
        Find(input.Channel);
        var mine = input.Channel == "email" ? ctx.UserId : null;
        await db.Database.ExecuteSqlAsync($"delete from alert_routes where project_id = {ctx.ProjectId} and channel = {input.Channel} and ({mine}::text is null or user_id = {mine})");
        if (input.On)
        {
            var kinds = string.Join(',', AlertSender.Kinds.Where(k => input.Kinds?.Contains(k) ?? true));
            await db.Database.ExecuteSqlAsync($"insert into alert_routes (project_id, channel, user_id, kinds) values ({ctx.ProjectId}, {input.Channel}, {ctx.UserId}, {kinds}) on conflict (project_id, channel, user_id) do update set kinds = excluded.kinds");
        }
        return await Get(ctx);
    }

    /// <summary>Sends at once, so the person sees the reason when it doesn't arrive.</summary>
    [Rpc("alerts/test")]
    public async Task<object> Test(Ctx ctx, TestInput input)
    {
        var channel = Find(input.Channel);
        if (!channel.Connected) return new { Ok = false, Message = $"{channel.Label} is not connected yet." };
        var alert = new Alert("test", $"{ctx.Project.Name}: test alert", "If you can read this, alerts will reach you here.", sender.Link($"/p/{ctx.ProjectId}/monitor"));
        var error = await sender.Try(channel, alert, ctx.UserEmail);
        await sender.Add(ctx.ProjectId, channel.Channel, alert, error is null ? "sent" : "failed", error);
        return new { Ok = error is null, Message = error ?? $"Sent to {channel.Label}." };
    }
}
