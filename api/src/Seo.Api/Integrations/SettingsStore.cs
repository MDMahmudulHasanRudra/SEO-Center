using Npgsql;
using Seo.Api.Core;
using Seo.Api.Providers;

namespace Seo.Api.Integrations;

/// <summary>
/// Puts values saved in the app over the ones from .env and appsettings.json. A saved empty value switches one of those off.
/// Keys of outside services belong to one team each: .env and the first saved set are the server team's, and any other team
/// gets its own value or nothing, never somebody else's. Work that names no team gets nothing either.
/// </summary>
public class SavedConfiguration : ConfigurationProvider, IConfigurationSource
{
    record Owned(string? ServerTeam, IReadOnlySet<string> Keys, IReadOnlyDictionary<string, Dictionary<string, string?>> Values);
    volatile Owned owned = new(null, new HashSet<string>(), new Dictionary<string, Dictionary<string, string?>>());

    public IConfigurationProvider Build(IConfigurationBuilder builder) => this;

    /// <param name="keys">The keys that belong to one team each.</param>
    /// <param name="teams">What each other team saved.</param>
    public void Replace(IDictionary<string, string?> values, string? serverTeam, IReadOnlySet<string> keys, IReadOnlyDictionary<string, Dictionary<string, string?>> teams)
    {
        owned = new(serverTeam, keys, teams);
        Data = new Dictionary<string, string?>(values, StringComparer.OrdinalIgnoreCase);
        OnReload();
    }

    public override bool TryGet(string key, out string? value)
    {
        var now = owned;
        if (!now.Keys.Contains(key) || CostScope.Current?.OrganizationId is { } team && team == now.ServerTeam) return base.TryGet(key, out value);
        value = CostScope.Current is { } caller ? now.Values.GetValueOrDefault(caller.OrganizationId)?.GetValueOrDefault(key) : null;
        return true;
    }
}

/// <summary>Credentials in the database, encrypted. Every team has its own; the server team's are the ones .env adds to.</summary>
public class SettingsStore(IConfiguration config, SavedConfiguration live, Secrets secrets, IServiceProvider services)
{
    public record Saved(string Key, string? Value, string? Hint, DateTime UpdatedAt, string? UpdatedBy);

    readonly NpgsqlDataSource db = NpgsqlDataSource.Create(config.GetConnectionString("Db")!);
    readonly SemaphoreSlim changing = new(1);
    // By team; the server team's are under "".
    volatile Dictionary<string, Dictionary<string, Saved>> saved = [];
    IReadOnlySet<string>? own;

    /// <summary>Used by everyone on the server and set only by the server team: signing in with Google, and outgoing mail.</summary>
    public static bool IsShared(string key) => key is "Google:ClientId" or "Google:ClientSecret" || key.StartsWith("Smtp:", StringComparison.OrdinalIgnoreCase);

    /// <summary>The team that set this server up. Null until there is one.</summary>
    public string? ServerTeam { get; private set; }
    public bool RunsServer(string organizationId) => organizationId == ServerTeam;
    string Place(string organizationId) => RunsServer(organizationId) ? "" : organizationId;

    /// <summary>The teams that connected something themselves.</summary>
    public string[] Teams => saved.Keys.Where(t => t != "").ToArray();

    /// <summary>Null when the key was never saved here. A null <see cref="Saved.Value"/> means it can no longer be decrypted.</summary>
    public Saved? Find(string organizationId, string key) => saved.GetValueOrDefault(Place(organizationId))?.GetValueOrDefault(key);

    public async Task Load()
    {
        own ??= IntegrationsPage.Keys(services).Where(k => !IsShared(k)).ToHashSet(StringComparer.OrdinalIgnoreCase);
        var teams = new Dictionary<string, Dictionary<string, Saved>>();
        string? server;
        await using (var command = db.CreateCommand("select organization_id from server_team")) server = await command.ExecuteScalarAsync() as string;
        await using (var command = db.CreateCommand("select '', key, value, hint, updated_at, updated_by from app_settings union all select organization_id, key, value, hint, updated_at, updated_by from organization_settings"))
        await using (var row = await command.ExecuteReaderAsync())
            while (await row.ReadAsync())
            {
                if (!teams.TryGetValue(row.GetString(0), out var rows)) teams[row.GetString(0)] = rows = new(StringComparer.OrdinalIgnoreCase);
                rows[row.GetString(1)] = new(row.GetString(1), row.GetString(2) is "" ? "" : secrets.Open(row.GetString(2)), row.IsDBNull(3) ? null : row.GetString(3), row.GetDateTime(4), row.IsDBNull(5) ? null : row.GetString(5));
            }
        (saved, ServerTeam) = (teams, server);
        static Dictionary<string, string?> Readable(Dictionary<string, Saved> rows) => rows.Values.Where(r => r.Value is not null).ToDictionary(r => r.Key, r => r.Value, StringComparer.OrdinalIgnoreCase);
        live.Replace(teams.TryGetValue("", out var servers) ? Readable(servers) : [], server, own, teams.Where(t => t.Key != "").ToDictionary(t => t.Key, t => Readable(t.Value)));
    }

    /// <summary>Makes a team the one that runs the server. Only for the very first team, or the first after every team was deleted.</summary>
    public async Task Claim(string organizationId)
    {
        await changing.WaitAsync();
        try
        {
            await using (var command = db.CreateCommand("""
                insert into server_team (organization_id) values ($1) on conflict (one) do update set organization_id = excluded.organization_id
                where not exists (select 1 from organization where id <> $1)
                """))
            {
                command.Parameters.AddWithValue(organizationId);
                await command.ExecuteNonQueryAsync();
            }
            await Load();
        }
        finally { changing.Release(); }
    }

    /// <summary>Saves all or none. A null value forgets the key, so the server team's one from .env counts again.</summary>
    public async Task Save(string organizationId, IReadOnlyDictionary<string, (string? Value, bool Secret)> values, string by)
    {
        await changing.WaitAsync();
        try
        {
            var server = RunsServer(organizationId);
            var (table, column, team, unique) = server ? ("app_settings", "", "", "key") : ("organization_settings", "organization_id, ", "@team, ", "organization_id, key");
            await using var connection = await db.OpenConnectionAsync();
            await using var tx = await connection.BeginTransactionAsync();
            foreach (var (key, (value, secret)) in values)
            {
                if (!server && IsShared(key)) throw new InvalidOperationException($"{key} belongs to the whole server.");
                await using var command = connection.CreateCommand();
                command.Parameters.AddWithValue("key", key);
                if (!server) command.Parameters.AddWithValue("team", organizationId);
                if (value is null) command.CommandText = $"delete from {table} where key = @key{(server ? "" : " and organization_id = @team")}";
                else
                {
                    command.CommandText = $"insert into {table} ({column}key, value, hint, updated_by) values ({team}@key, @value, @hint, @by) on conflict ({unique}) do update set value = excluded.value, hint = excluded.hint, updated_by = excluded.updated_by, updated_at = now()";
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

    NpgsqlParameter Team(string organizationId) => new() { Value = RunsServer(organizationId) ? DBNull.Value : organizationId, NpgsqlDbType = NpgsqlTypes.NpgsqlDbType.Text };

    public async Task Record(string organizationId, string integration, Check check)
    {
        await using var command = db.CreateCommand("insert into integration_checks (organization_id, integration, ok, message) values ($1, $2, $3, $4)");
        command.Parameters.Add(Team(organizationId));
        command.Parameters.AddWithValue(integration);
        command.Parameters.AddWithValue(check.Ok);
        command.Parameters.AddWithValue(check.Fix is null ? check.Message : $"{check.Message} {check.Fix}");
        await command.ExecuteNonQueryAsync();
    }

    public record Past(string Integration, bool Ok, string Message, DateTime At);

    /// <summary>One team's newest checks of every integration, newest first.</summary>
    public async Task<ILookup<string, Past>> History(string organizationId, int each = 10)
    {
        await using var command = db.CreateCommand("select integration, ok, message, created_at from (select *, row_number() over (partition by integration order by id desc) n from integration_checks where organization_id is not distinct from $1) c where n <= $2 order by created_at desc, n");
        command.Parameters.Add(Team(organizationId));
        command.Parameters.AddWithValue(each);
        await using var row = await command.ExecuteReaderAsync();
        var list = new List<Past>();
        while (await row.ReadAsync()) list.Add(new(row.GetString(0), row.GetBoolean(1), row.GetString(2), row.GetDateTime(3)));
        return list.ToLookup(p => p.Integration);
    }

    public async Task Forget(string organizationId, string integration)
    {
        await using var command = db.CreateCommand("delete from integration_checks where integration = $2 and organization_id is not distinct from $1 or created_at < now() - interval '90 days'");
        command.Parameters.Add(Team(organizationId));
        command.Parameters.AddWithValue(integration);
        await command.ExecuteNonQueryAsync();
    }
}
