using Npgsql;
using Seo.Api.Core;

namespace Seo.Api.Integrations;

/// <summary>Puts values saved in the app over the ones from .env and appsettings.json. A saved empty value switches one of those off.</summary>
public class SavedConfiguration : ConfigurationProvider, IConfigurationSource
{
    public IConfigurationProvider Build(IConfigurationBuilder builder) => this;
    public void Replace(IDictionary<string, string?> values) { Data = new Dictionary<string, string?>(values, StringComparer.OrdinalIgnoreCase); OnReload(); }
}

/// <summary>Credentials in the database, encrypted.</summary>
public class SettingsStore(IConfiguration config, SavedConfiguration live, Secrets secrets)
{
    public record Saved(string Key, string? Value, string? Hint, DateTime UpdatedAt, string? UpdatedBy);

    readonly NpgsqlDataSource db = NpgsqlDataSource.Create(config.GetConnectionString("Db")!);
    readonly SemaphoreSlim changing = new(1);
    volatile Dictionary<string, Saved> saved = new(StringComparer.OrdinalIgnoreCase);

    /// <summary>Null when the key was never saved here. A null <see cref="Saved.Value"/> means it can no longer be decrypted.</summary>
    public Saved? Find(string key) => saved.GetValueOrDefault(key);

    public async Task Load()
    {
        var rows = new Dictionary<string, Saved>(StringComparer.OrdinalIgnoreCase);
        await using (var command = db.CreateCommand("select key, value, hint, updated_at, updated_by from app_settings"))
        await using (var row = await command.ExecuteReaderAsync())
            while (await row.ReadAsync())
                rows[row.GetString(0)] = new(row.GetString(0), row.GetString(1) is "" ? "" : secrets.Open(row.GetString(1)), row.IsDBNull(2) ? null : row.GetString(2), row.GetDateTime(3), row.IsDBNull(4) ? null : row.GetString(4));
        saved = rows;
        live.Replace(rows.Values.Where(r => r.Value is not null).ToDictionary(r => r.Key, r => r.Value));
    }

    /// <summary>Saves all or none. A null value forgets the key, so the one from .env counts again.</summary>
    public async Task Save(IReadOnlyDictionary<string, (string? Value, bool Secret)> values, string by)
    {
        await changing.WaitAsync();
        try
        {
            await using var connection = await db.OpenConnectionAsync();
            await using var tx = await connection.BeginTransactionAsync();
            foreach (var (key, (value, secret)) in values)
            {
                await using var command = connection.CreateCommand();
                command.Parameters.AddWithValue("key", key);
                if (value is null) command.CommandText = "delete from app_settings where key = @key";
                else
                {
                    command.CommandText = "insert into app_settings (key, value, hint, updated_by) values (@key, @value, @hint, @by) on conflict (key) do update set value = excluded.value, hint = excluded.hint, updated_by = excluded.updated_by, updated_at = now()";
                    command.Parameters.AddWithValue("value", value == "" ? "" : secrets.Seal(value));
                    command.Parameters.AddWithValue("hint", (object?)Hint(value, secret) ?? DBNull.Value);
                    command.Parameters.AddWithValue("by", by);
                }
                await command.ExecuteNonQueryAsync();
            }
            await tx.CommitAsync();
            await Load();
        }
        finally { changing.Release(); }
    }

    /// <summary>Enough to recognize a secret by, never enough to use it.</summary>
    public static string? Hint(string? value, bool secret) => string.IsNullOrEmpty(value) ? null : !secret ? value : value.Length < 12 ? "••••" : "••••" + value[^4..];

    public async Task Record(string integration, Check check)
    {
        await using var command = db.CreateCommand("insert into integration_checks (integration, ok, message) values ($1, $2, $3)");
        command.Parameters.AddWithValue(integration);
        command.Parameters.AddWithValue(check.Ok);
        command.Parameters.AddWithValue(check.Fix is null ? check.Message : $"{check.Message} {check.Fix}");
        await command.ExecuteNonQueryAsync();
    }

    public record Past(string Integration, bool Ok, string Message, DateTime At);

    /// <summary>The newest checks of every integration, newest first.</summary>
    public async Task<ILookup<string, Past>> History(int each = 10)
    {
        await using var command = db.CreateCommand("select integration, ok, message, created_at from (select *, row_number() over (partition by integration order by id desc) n from integration_checks) c where n <= $1 order by created_at desc, n");
        command.Parameters.AddWithValue(each);
        await using var row = await command.ExecuteReaderAsync();
        var list = new List<Past>();
        while (await row.ReadAsync()) list.Add(new(row.GetString(0), row.GetBoolean(1), row.GetString(2), row.GetDateTime(3)));
        return list.ToLookup(p => p.Integration);
    }

    public async Task Forget(string integration)
    {
        await using var command = db.CreateCommand("delete from integration_checks where integration = $1 or created_at < now() - interval '90 days'");
        command.Parameters.AddWithValue(integration);
        await command.ExecuteNonQueryAsync();
    }
}
