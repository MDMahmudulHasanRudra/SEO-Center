using Npgsql;

namespace Seo.Api.Data;

/// <summary>Creates the tables in an empty database. Later changes go in as SQL files in Resources/sql, run on every start.</summary>
public static class SchemaInstaller
{
    public static async Task Install(IServiceProvider services, string connection)
    {
        await using var db = new NpgsqlConnection(connection);
        await db.OpenAsync();
        await using (var exists = new NpgsqlCommand("select to_regclass('public.projects') is not null", db))
            if ((bool)(await exists.ExecuteScalarAsync())!) { await RunExtra(db); return; }
        // psql's own commands (\restrict) and search_path changes don't belong in a server-run script.
        var lines = (await File.ReadAllLinesAsync(Path.Combine(AppContext.BaseDirectory, "Resources", "schema.sql")))
            .Where(l => !l.StartsWith('\\') && !l.StartsWith("SET ") && !l.StartsWith("SELECT pg_catalog") && !l.StartsWith("CREATE SCHEMA public"));
        await using var tx = await db.BeginTransactionAsync();
        await using (var create = new NpgsqlCommand(string.Join('\n', lines), db, tx)) await create.ExecuteNonQueryAsync();
        await tx.CommitAsync();
        await RunExtra(db);
        services.GetRequiredService<ILoggerFactory>().CreateLogger("Schema").LogInformation("Database tables created");
    }

    static async Task RunExtra(NpgsqlConnection db)
    {
        // The dump leaves search_path as it was, so unqualified names land in public.
        var resources = Path.Combine(AppContext.BaseDirectory, "Resources");
        // Then one file per feature, by name. Each must be safe to run again.
        foreach (var file in Directory.GetFiles(Path.Combine(resources, "sql"), "*.sql").Order(StringComparer.Ordinal).Prepend(Path.Combine(resources, "extra.sql")))
        {
            await using var extra = new NpgsqlCommand(await File.ReadAllTextAsync(file), db);
            await extra.ExecuteNonQueryAsync();
        }
    }
}
