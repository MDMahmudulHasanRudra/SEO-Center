using System.Security.Cryptography;
using System.Text;
using Npgsql;

namespace Seo.Api.Core;

/// <summary>Stored provider answers, so the same question isn't paid for twice. Survives restarts.</summary>
public class Cache(IConfiguration config, ILogger<Cache> log)
{
    readonly NpgsqlDataSource db = NpgsqlDataSource.Create(config.GetConnectionString("Db")!);

    /// <summary>For an answer one team asked for with its own keys: another team asking the same thing never gets it.</summary>
    public static string Key(string area, object input) => Public(area, new { team = Providers.CostScope.Current?.OrganizationId, input });

    /// <summary>For facts anyone may look up without a key, such as a Wikipedia count. Shared, so the free sources are asked once.</summary>
    public static string Public(string area, object input) =>
        $"{area}:{Convert.ToHexStringLower(SHA256.HashData(Encoding.UTF8.GetBytes(Json.Write(input))))}";

    public async Task<T?> Get<T>(string key) where T : class
    {
        await using var command = db.CreateCommand("select value from app_cache where key = $1 and expires_at > now()");
        command.Parameters.AddWithValue(key);
        if (await command.ExecuteScalarAsync() is not string value) return null;
        try { return Json.Read<T>(value); }
        catch (System.Text.Json.JsonException e)
        {
            log.LogWarning(e, "Ignoring a cached value with an old shape: {Key}", key);
            return null;
        }
    }

    public async Task Set(string key, object value, TimeSpan keep)
    {
        await using var command = db.CreateCommand("insert into app_cache values ($1, $2, now() + $3) on conflict (key) do update set value = excluded.value, expires_at = excluded.expires_at");
        command.Parameters.AddWithValue(key);
        command.Parameters.AddWithValue(Json.Write(value));
        command.Parameters.AddWithValue(keep);
        await command.ExecuteNonQueryAsync();
    }

    public async Task<T> GetOrSet<T>(string key, TimeSpan keep, Func<Task<T>> load) where T : class
    {
        if (await Get<T>(key) is { } hit) return hit;
        var fresh = await load();
        await Set(key, fresh, keep);
        return fresh;
    }

    public async Task Remove(string key)
    {
        await using var command = db.CreateCommand("delete from app_cache where key = $1");
        command.Parameters.AddWithValue(key);
        await command.ExecuteNonQueryAsync();
    }

    public async Task RecordCost(string provider, string operation, double usd, string? organizationId, string? projectId)
    {
        if (provider != "openrouter" && Providers.CostScope.Spent is { } meter) lock (meter) meter.Usd += usd;
        await using var command = db.CreateCommand("insert into provider_costs (provider, operation, usd, organization_id, project_id) values ($1, $2, $3, $4, $5)");
        command.Parameters.AddWithValue(provider);
        command.Parameters.AddWithValue(operation);
        command.Parameters.AddWithValue(usd);
        command.Parameters.AddWithValue((object?)organizationId ?? DBNull.Value);
        command.Parameters.AddWithValue((object?)projectId ?? DBNull.Value);
        await command.ExecuteNonQueryAsync();
    }

    public async Task DeleteExpired()
    {
        await using var command = db.CreateCommand("delete from app_cache where expires_at < now()");
        await command.ExecuteNonQueryAsync();
    }
}
