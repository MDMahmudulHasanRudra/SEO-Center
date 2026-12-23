using System.Text.RegularExpressions;

namespace Seo.Api.Core;

/// <summary>A site, folder or page someone asked to research.</summary>
public record Target(string Scope, string Host, string UrlHost, string Path, string Display)
{
    public bool IncludeSubdomains => Scope is "subdomains" or "exact_url";

    /// <summary>Whether a found URL belongs to this target.</summary>
    public bool Matches(string url)
    {
        if (!Uri.TryCreate(url, UriKind.Absolute, out var uri)) return false;
        var host = Targets.WithoutWww(uri.Host.ToLowerInvariant());
        if (host != Host && !(Scope == "subdomains" && host.EndsWith("." + Host))) return false;
        var path = Targets.CleanPath(uri.AbsolutePath);
        return Scope switch
        {
            "exact_url" => path == Path,
            "subfolder" => path == Path || path.StartsWith(Path + "/"),
            _ => true,
        };
    }
}

public static partial class Targets
{
    public static readonly string[] Scopes = ["exact_url", "subfolder", "domain", "subdomains"];

    [GeneratedRegex(@"^[a-zA-Z][a-zA-Z\d+.-]*://")] private static partial Regex Scheme();
    // shortcut: checks the shape of the ending, not the public suffix list; a made-up ending like
    // "site.zzz" passes here and fails at the provider. Load the list when registrable domains matter.
    [GeneratedRegex(@"^([a-z\d]([a-z\d-]*[a-z\d])?\.)+([a-z]{2,}|xn--[a-z\d-]+)$")] private static partial Regex Hostname();

    public static string WithoutWww(string host) => host.StartsWith("www.") ? host[4..] : host;
    public static string CleanPath(string path) => path.TrimEnd('/');

    public static Target Parse(string input, string? scope = null)
    {
        var text = input.Trim();
        if (text == "") throw AppError.Invalid("Enter a domain or URL");
        if (scope is not null && !Scopes.Contains(scope)) throw AppError.Invalid("Unknown scope");
        if (!Uri.TryCreate(Scheme().IsMatch(text) ? text : "https://" + text, UriKind.Absolute, out var uri))
            throw AppError.Invalid("Enter a valid domain like example.com");
        if (uri.UserInfo != "") throw AppError.Invalid("URLs with embedded credentials are not supported");
        var urlHost = uri.IdnHost.ToLowerInvariant();
        var host = WithoutWww(urlHost);
        if (!Hostname().IsMatch(host)) throw AppError.Invalid("Enter a valid domain like example.com");
        var path = CleanPath(uri.AbsolutePath);
        if (scope == "subfolder" && path == "") throw AppError.Invalid("Add a path to use Subfolder (e.g. example.com/blog)");
        scope ??= path == "" ? "subdomains" : "subfolder";
        return new(scope, host, urlHost, path, scope is "exact_url" or "subfolder" ? host + path : host);
    }

    /// <summary>"acme" for acme.com or acme.co.uk. Null for a subdomain or something that isn't a host.</summary>
    public static string? Stem(string text)
    {
        var host = WithoutWww(text.Trim().ToLowerInvariant());
        if (!Hostname().IsMatch(host)) return null;
        var parts = host.Split('.');
        return parts.Length == 2 || parts.Length == 3 && parts[2].Length == 2 && parts[1] is ("co" or "com" or "org" or "net" or "gov" or "ac" or "edu") ? parts[0] : null;
    }

    /// <summary>Whether a host is this domain or below it.</summary>
    public static bool Owns(string domain, string host)
    {
        var (own, found) = (WithoutWww(domain.ToLowerInvariant()), WithoutWww(host.ToLowerInvariant()));
        return own != "" && (found == own || found.EndsWith("." + own));
    }

    public static string Domain(string input) => Parse(input, "domain").Host;
}
