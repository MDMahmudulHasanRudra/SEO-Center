using Microsoft.EntityFrameworkCore;
using Seo.Api.Data;

namespace Seo.Api.Core;

/// <summary>A cached answer with its age. A stale one is still shown when refreshing it fails.</summary>
public record Fresh<T>(T Value, string FetchedAt, bool Stale, string? RefreshError);

/// <summary>Keeps dashboard answers for a day and lets only one request refresh each, so opening the page many times costs one paid call.</summary>
public class ReadThrough(SeoDb db, Cache cache, ILogger<ReadThrough> log)
{
    static readonly TimeSpan Keep = TimeSpan.FromDays(90), Lock = TimeSpan.FromMinutes(3), Pause = TimeSpan.FromMinutes(5);
    public record Kept<T>(T Value, string FetchedAt);

    public async Task<Fresh<T>> Get<T>(string area, string organizationId, object input, Func<Task<T>> load, Func<T, bool>? keep = null, TimeSpan? maxAge = null)
    {
        var key = Cache.Key(area, new { organizationId, input });
        var kept = await cache.Get<Kept<T>>(key);
        if (kept is not null && Schedule.Parse(kept.FetchedAt) > DateTime.UtcNow - (maxAge ?? TimeSpan.FromDays(1))) return new(kept.Value, kept.FetchedAt, false, null);

        var (token, now) = (Guid.NewGuid().ToString(), DateTimeOffset.UtcNow);
        var (until, at) = ((now + Lock).ToUnixTimeMilliseconds(), now.ToUnixTimeMilliseconds());
        var mine = await db.Database.ExecuteSqlAsync($"""
            insert into data_refresh_claims (key, organization_id, token, next_attempt_at) values ({key}, {organizationId}, {token}, {until})
            on conflict (key) do update set token = excluded.token, next_attempt_at = excluded.next_attempt_at where data_refresh_claims.next_attempt_at <= {at}
            """) == 1;
        if (!mine)
            return kept is not null ? new(kept.Value, kept.FetchedAt, true, "Update already running or temporarily paused.") : throw new AppError("RATE_LIMITED", "Update already running or temporarily paused.");
        try
        {
            var value = await load();
            var fetched = Clock.NowIso();
            if (keep?.Invoke(value) != false) await cache.Set(key, new Kept<T>(value, fetched), Keep);
            await db.Database.ExecuteSqlAsync($"delete from data_refresh_claims where key = {key} and token = {token}");
            return new(value, fetched, false, null);
        }
        catch (Exception e)
        {
            var later = (DateTimeOffset.UtcNow + Pause).ToUnixTimeMilliseconds();
            await db.Database.ExecuteSqlAsync($"update data_refresh_claims set next_attempt_at = {later} where key = {key} and token = {token}");
            if (kept is null) throw;
            log.LogWarning(e, "Refreshing {Area} failed; showing the last answer", area);
            return new(kept.Value, kept.FetchedAt, true, (e as AppError)?.Code ?? "INTERNAL_ERROR");
        }
    }
}
