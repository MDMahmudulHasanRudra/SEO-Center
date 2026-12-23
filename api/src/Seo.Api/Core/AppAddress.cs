using Microsoft.EntityFrameworkCore;
using Microsoft.Extensions.Caching.Memory;
using Seo.Api.Data;

namespace Seo.Api.Core;

/// <summary>
/// Where the app is reached, for links made when nobody's request is around (scheduled mail). `PublicUrl` wins when set; otherwise
/// the address each signed-in person last used themselves, so nobody else can change where the links in their mail point.
/// </summary>
[Service]
public class AppAddress(SeoDb db, IConfiguration config, IMemoryCache memory)
{
    public async Task Remember(HttpContext http, string userId)
    {
        if (Used(http.Request.Headers.Origin, http.Request.Host.Value) is not { } url) return;
        // One write per change, not one per request.
        if (memory.TryGetValue(("address", userId), out string? known) && known == url) return;
        await db.Database.ExecuteSqlAsync($"insert into app_addresses (user_id, url) values ({userId}, {url}) on conflict (user_id) do update set url = excluded.url, updated_at = now()");
        memory.Set(("address", userId), url, TimeSpan.FromHours(1));
    }

    /// <summary>The origin of the page that made the request, only when it is an http(s) address of the very host that was asked.</summary>
    public static string? Used(string? origin, string? host) =>
        Uri.TryCreate(origin, UriKind.Absolute, out var u) && u.Scheme is "http" or "https" && u.UserInfo == ""
        && Uri.TryCreate($"{u.Scheme}://{host}", UriKind.Absolute, out var asked) && u.Authority == asked.Authority
            ? u.GetLeftPart(UriPartial.Authority) : null;

    /// <summary>The address to put in a link for this person, or for the installer when they have none. Null when nobody has signed in yet.</summary>
    public async Task<string?> For(string userId)
    {
        if (config["PublicUrl"]?.TrimEnd('/') is { Length: > 0 } set) return set;
        return (await db.Database.SqlQuery<string>($"""
            select a.url as "Value" from app_addresses a join "user" u on u.id = a.user_id
            order by (a.user_id = {userId}) desc, u.created_at limit 1
            """).ToListAsync()).FirstOrDefault();
    }
}
