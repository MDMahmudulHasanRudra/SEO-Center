using System.Security.Cryptography;
using Microsoft.AspNetCore.DataProtection;
using Npgsql;

namespace Seo.Api.Core;

public record StoredFile(byte[] Content, string ContentType);

/// <summary>Larger files the app keeps: Lighthouse reports, logos, exports.</summary>
public class FileStore(IConfiguration config)
{
    readonly NpgsqlDataSource db = NpgsqlDataSource.Create(config.GetConnectionString("Db")!);

    public async Task Put(string key, byte[] content, string contentType)
    {
        await using var command = db.CreateCommand("insert into stored_files (key, content, content_type) values ($1, $2, $3) on conflict (key) do update set content = excluded.content, content_type = excluded.content_type, created_at = now()");
        command.Parameters.AddWithValue(key);
        command.Parameters.AddWithValue(content);
        command.Parameters.AddWithValue(contentType);
        await command.ExecuteNonQueryAsync();
    }

    /// <summary>Null when missing, or older than the given age.</summary>
    public async Task<StoredFile?> Get(string key, TimeSpan? maxAge = null)
    {
        await using var command = db.CreateCommand("select content, content_type from stored_files where key = $1 and created_at > now() - $2");
        command.Parameters.AddWithValue(key);
        command.Parameters.AddWithValue(maxAge ?? TimeSpan.FromDays(36500));
        await using var reader = await command.ExecuteReaderAsync();
        return await reader.ReadAsync() ? new((byte[])reader[0], reader.GetString(1)) : null;
    }

    public async Task DeletePrefix(string prefix, TimeSpan? olderThan = null)
    {
        await using var command = db.CreateCommand("delete from stored_files where starts_with(key, $1) and created_at <= now() - $2");
        command.Parameters.AddWithValue(prefix);
        command.Parameters.AddWithValue(olderThan ?? TimeSpan.Zero);
        await command.ExecuteNonQueryAsync();
    }
}

/// <summary>Encrypts sign-in tokens and keys before they reach the database. The key file lives outside it.</summary>
public class Secrets(IDataProtectionProvider provider, ILogger<Secrets> log)
{
    readonly IDataProtector protector = provider.CreateProtector("stored-credentials");

    public string Seal(string text) => protector.Protect(text);

    /// <summary>Null when the key file was lost or replaced; the credential then has to be entered again.</summary>
    public string? Open(string? cipher)
    {
        if (string.IsNullOrEmpty(cipher)) return null;
        try { return protector.Unprotect(cipher); }
        catch (CryptographicException e) { log.LogWarning(e, "A stored credential could not be decrypted"); return null; }
    }
}
