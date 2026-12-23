using System.ComponentModel.DataAnnotations;
using System.Text.RegularExpressions;
using Microsoft.EntityFrameworkCore;
using Seo.Api.Auth;
using Seo.Api.Core;
using Seo.Api.Crawl;
using Seo.Api.Data;

namespace Seo.Api.Features;

/// <summary>Signatures from Shopify that let our crawler into a shop its owner approved.</summary>
public partial class CrawlerCredentials(SeoDb db, CallerService caller, Secrets secrets, ShopifySignature shopify)
{
    public record SaveInput([Required, MaxLength(255)] string Host, [Required, MaxLength(4096)] string SignatureInput, [Required, MaxLength(4096)] string Signature);
    public record DeleteInput([Required] string Id);
    [GeneratedRegex(@"^[\x20-\x7e]+$")] private static partial Regex Printable();

    [Rpc("crawlerAccess/listCrawlerCredentials", Scope.User)]
    public async Task<object> List(Ctx ctx)
    {
        var projects = caller.AccessibleProjects(ctx).Select(p => p.Id);
        return await db.CrawlerCredentials.Where(c => projects.Contains(c.ProjectId)).OrderBy(c => c.Host).ThenBy(c => c.CreatedAt).Select(c => new { c.Id, c.ProjectId, c.Host, c.Provider, c.CreatedAt, c.ExpiresAt }).ToListAsync();
    }

    [Rpc("crawlerAccess/saveCrawlerCredential")]
    public async Task<object> Save(Ctx ctx, SaveInput input, CancellationToken stop)
    {
        ctx.Require(Permissions.ManageIntegrations);
        var text = input.Host.Trim();
        if (!Uri.TryCreate(text.Contains("://") ? text : "https://" + text, UriKind.Absolute, out var uri) || !uri.IdnHost.Contains('.')) throw AppError.Invalid("Enter the shop's domain, for example www.example.com.");
        // People paste the whole header line; keep the value.
        string Value(string raw, string header) => Regex.Replace(raw.Trim(), $@"^{header}\s*:\s*", "", RegexOptions.IgnoreCase);
        var (signatureInput, signature) = (Value(input.SignatureInput, "signature-input"), Value(input.Signature, "signature"));
        if (!Printable().IsMatch(signatureInput) || !Printable().IsMatch(signature) || !signatureInput.Contains('=') || !signature.Contains('=')) throw AppError.Invalid("Copy both values from Shopify exactly as shown.");
        var expires = SignedAccess.Expiry(signatureInput);
        if (SignedAccess.Expired(expires)) throw AppError.Invalid("This signature has already expired. Create a new one in Shopify.");
        var host = uri.IdnHost.ToLowerInvariant();
        if (await shopify.Check(host, signatureInput, signature, stop) is { } problem) return new { problem };
        var row = await db.CrawlerCredentials.FirstOrDefaultAsync(c => c.ProjectId == ctx.ProjectId && c.Host == host);
        if (row is null) db.Add(row = new() { Id = Guid.NewGuid().ToString(), ProjectId = ctx.ProjectId, Host = host, Provider = "shopify" });
        (row.SignatureInput, row.Signature, row.ExpiresAt, row.CreatedByUserId, row.CreatedAt) = (secrets.Seal(signatureInput), secrets.Seal(signature), expires, ctx.UserId, Clock.NowIso());
        await db.SaveChangesAsync();
        return new { credential = new { row.Id, row.ProjectId, row.Host, row.Provider, row.CreatedAt, row.ExpiresAt } };
    }

    [Rpc("crawlerAccess/deleteCrawlerCredential", Scope.User)]
    public async Task<object> Delete(Ctx ctx, DeleteInput input)
    {
        ctx.Require(Permissions.ManageIntegrations);
        await db.CrawlerCredentials.Where(c => c.Id == input.Id && c.Project.OrganizationId == ctx.OrganizationId).ExecuteDeleteAsync();
        return new { success = true };
    }
}
