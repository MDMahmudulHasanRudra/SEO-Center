using Seo.Api.Core;
using Seo.Api.Data.Entities;

namespace Seo.Api.Features;

public static class SearchSites
{
    /// <summary>A Search Console property the way people say it: a host, or "YouTube · handle" for a social account.</summary>
    public static string Name(GscConnection c)
    {
        if (!string.IsNullOrWhiteSpace(c.Platform))
        {
            var platform = c.Platform.Trim().ToLowerInvariant() switch { "youtube" => "YouTube", "tiktok" => "TikTok", "linkedin" => "LinkedIn", "x" => "X", var p => char.ToUpperInvariant(p[0]) + p[1..] };
            return string.IsNullOrWhiteSpace(c.PlatformHandle) ? platform : $"{platform} · {c.PlatformHandle.Trim()}";
        }
        if (c.SiteUrl.StartsWith("sc-domain:")) return c.SiteUrl["sc-domain:".Length..];
        return Uri.TryCreate(c.SiteUrl, UriKind.Absolute, out var url) && url.Host != "" ? Targets.WithoutWww(url.Host) : c.SiteUrl;
    }
}
