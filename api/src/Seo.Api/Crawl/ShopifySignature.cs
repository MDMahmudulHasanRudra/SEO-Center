using System.Text;
using System.Text.Json.Nodes;
using System.Text.RegularExpressions;
using Org.BouncyCastle.Crypto.Parameters;
using Org.BouncyCastle.Crypto.Signers;
using Seo.Api.Core;
using Seo.Api.Providers;

namespace Seo.Api.Crawl;

/// <summary>
/// Checks a crawler signature before it is saved. Shopify ignores one made for another domain (www. or not is the usual slip)
/// or copied incompletely, and then the audit fails as if there were none.
/// </summary>
public partial class ShopifySignature(IHttpClientFactory clients, ILogger<ShopifySignature> log)
{
    public record Problem(string Reason, string Host, string? SignedHost = null);

    [GeneratedRegex(@"^\w+=(\(.+)$")] private static partial Regex Parameters();
    [GeneratedRegex(";keyid=\"([^\"]+)\"")] private static partial Regex KeyId();
    [GeneratedRegex(@"^\w+=:([A-Za-z0-9+/]+={0,2}):$")] private static partial Regex Value();

    /// <summary>Null when it is fine, or could not be checked: Shopify being unreachable must not block a save.</summary>
    public async Task<Problem?> Check(string host, string input, string signature, CancellationToken stop)
    {
        (string? Id, byte[] Key)? published = null;
        try
        {
            using var limit = CancellationTokenSource.CreateLinkedTokenSource(stop);
            limit.CancelAfter(TimeSpan.FromSeconds(5));
            var answer = JsonNode.Parse(await clients.CreateClient("shopify").GetStringAsync("https://shopify.com/.well-known/http-message-signatures-directory", limit.Token));
            published = (answer?["kid"].Text(), Convert.FromBase64String(Pad(answer?["x"].Text() ?? "")));
        }
        catch (Exception e) when (!stop.IsCancellationRequested) { log.LogWarning("Skipped the Shopify signature check: {Message}", e.Message); }
        return Find(host, input, signature, published);
    }

    public static Problem? Find(string host, string input, string signature, (string? Id, byte[] Key)? published)
    {
        var parameters = Parameters().Match(input).Groups[1].Value;
        var keyId = KeyId().Match(input).Groups[1].Value;
        var bytes = new byte[64];
        if (parameters == "" || keyId == "" || !Convert.TryFromBase64String(Value().Match(signature).Groups[1].Value, bytes, out var length) || length != 64) return new("invalid", host);
        // Shopify may have replaced the key since; an older signature can still be good.
        if (published is not { Key.Length: 32 } known || known.Id != keyId) return null;
        bool SignedFor(string domain)
        {
            var text = Encoding.UTF8.GetBytes($"\"@authority\": {domain}\n\"signature-agent\": {SignedAccess.Agent}\n\"@signature-params\": {parameters}");
            var signer = new Ed25519Signer();
            signer.Init(false, new Ed25519PublicKeyParameters(known.Key));
            signer.BlockUpdate(text, 0, text.Length);
            return signer.VerifySignature(bytes);
        }
        if (SignedFor(host)) return null;
        var twin = host.StartsWith("www.") ? host[4..] : "www." + host;
        return SignedFor(twin) ? new("wrong_domain", host, twin) : new("invalid", host);
    }

    static string Pad(string text) => text.Replace('-', '+').Replace('_', '/') + new string('=', (4 - text.Length % 4) % 4);
}
