using System.Text.RegularExpressions;
using Microsoft.EntityFrameworkCore;
using Seo.Api.Core;
using Seo.Api.Data;

namespace Seo.Api.Crawl;

/// <summary>A signature a shop owner issued so our crawler gets past Shopify's bot protection. Sent to that host only.</summary>
public partial record SignedAccess(string Id, string Host, Dictionary<string, string> Headers, string? ExpiresAt)
{
    public const string Agent = "\"https://shopify.com\"";
    [GeneratedRegex(@"expires=(\d{1,12})")] private static partial Regex Expires();
    public static string? Expiry(string signatureInput) => Expires().Match(signatureInput) is { Success: true } m && long.Parse(m.Groups[1].Value) is var seconds && seconds < 253402300799
        ? Clock.Iso(DateTimeOffset.FromUnixTimeSeconds(seconds).UtcDateTime) : null;
    public static bool Expired(string? at) => at is not null && Schedule.Parse(at) <= DateTime.UtcNow;

    public Dictionary<string, string>? For(string url) =>
        !Expired(ExpiresAt) && Uri.TryCreate(url, UriKind.Absolute, out var uri) && uri.Scheme == "https" && uri.IdnHost.Equals(Host, StringComparison.OrdinalIgnoreCase) ? Headers : null;

    public static async Task<SignedAccess?> Find(SeoDb db, Secrets secrets, string projectId, string organizationId, string host)
    {
        var rows = await db.CrawlerCredentials.AsNoTracking().Where(c => c.Host == host && c.Project.OrganizationId == organizationId).OrderByDescending(c => c.ProjectId == projectId).ToListAsync();
        if (rows.FirstOrDefault(r => !Expired(r.ExpiresAt)) is not { } row || secrets.Open(row.SignatureInput) is not { } input || secrets.Open(row.Signature) is not { } signature) return null;
        return new(row.Id, row.Host, new() { ["Signature-Input"] = input, ["Signature"] = signature, ["Signature-Agent"] = Agent }, row.ExpiresAt);
    }
}
