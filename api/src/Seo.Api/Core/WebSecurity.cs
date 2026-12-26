using System.Net;
using System.Security.Cryptography;
using System.Text;
using System.Threading.RateLimiting;
using Microsoft.AspNetCore.HttpOverrides;
using Microsoft.AspNetCore.RateLimiting;
using Npgsql;

namespace Seo.Api.Core;

/// <summary>Headers, proxy trust, request limits and the cross-site check for the whole app. See docs/security.md.</summary>
public static class WebSecurity
{
    /// <summary>The policy for the app's own pages. Reports, shares and embeds set their own, which replaces this one.</summary>
    // Pictures come from anywhere: page previews show the audited website's own images, plus site icons and map tiles.
    // Inline styles are how React, the charts and the map position things; scripts must be files served by this app.
    public const string Policy = "default-src 'self'; script-src 'self'; style-src 'self' 'unsafe-inline'; img-src 'self' data: blob: https: http:; font-src 'self' data:; " +
        "connect-src 'self'; frame-src 'self'; worker-src 'self' blob:; manifest-src 'self'; object-src 'none'; base-uri 'self'; form-action 'self'; frame-ancestors 'self'";

    const long DefaultMaxBody = 10_000_000;

    // Calls that fetch other websites, spend money or AI quota, or send messages.
    static readonly string[] Expensive =
    [
        "tools-page/", "tools-site/", "domainProfile/", "domain/", "backlinks/", "keywordIdeas/", "keywords/researchKeywords", "keywords/getSerpAnalysis",
        "keywords/getKeywordSuggestions", "keywords/generateKeywordSuggestions", "ai-search/", "agent/sendMessage", "ai-visibility/generate", "ai-visibility/research",
        "ai-visibility/start", "ai-visibility/run", "audit/startAudit", "speed/run", "rank-tracking/triggerRankCheck", "freeRanks/checkLive", "freeRanks/refresh",
        "nearby/findPlaces", "local-seo/startLocalCheck", "local-seo/lookupLocalBusiness", "integrations/test", "integrations/save", "integrations/quick", "integrations/speedSignIn", "indexnow/submit", "alerts/test",
        "organization/sendTeamInvitation",
        "site/wordpress", "site/github", "site/check",
    ];

    public static void AddWebSecurity(this WebApplicationBuilder builder)
    {
        var max = builder.Configuration.GetValue("MaxRequestBytes", DefaultMaxBody);
        builder.WebHost.ConfigureKestrel(o => { o.Limits.MaxRequestBodySize = max; o.AddServerHeader = false; });

        // Off unless proxies are named: otherwise anyone could claim to be any address.
        var proxies = (builder.Configuration["TrustedProxies"] ?? "").Split([',', ';', ' '], StringSplitOptions.RemoveEmptyEntries | StringSplitOptions.TrimEntries);
        builder.Services.Configure<ForwardedHeadersOptions>(o =>
        {
            o.ForwardedHeaders = proxies.Length == 0 ? ForwardedHeaders.None : ForwardedHeaders.XForwardedFor | ForwardedHeaders.XForwardedProto;
            o.KnownProxies.Clear();
            o.KnownIPNetworks.Clear();
            foreach (var proxy in proxies)
                if (IPAddress.TryParse(proxy, out var one)) o.KnownProxies.Add(one);
                else if (System.Net.IPNetwork.TryParse(proxy, out var range)) o.KnownIPNetworks.Add(range);
                else throw new InvalidOperationException($"TrustedProxies has \"{proxy}\", which is not an IP address or a range such as 172.16.0.0/12.");
        });

        builder.Services.Configure<RateLimiterOptions>(o =>
        {
            o.RejectionStatusCode = 429;
            o.OnRejected = async (context, stop) => await context.HttpContext.Response.WriteAsJsonAsync(new { code = "RATE_LIMITED", message = "Too many requests. Wait a minute, then try again." }, stop);
            o.GlobalLimiter = PartitionedRateLimiter.Create<HttpContext, string>(http =>
            {
                var config = http.RequestServices.GetRequiredService<IConfiguration>();
                var path = http.Request.Path.Value ?? "";
                var rpc = path.StartsWith("/api/rpc/", StringComparison.OrdinalIgnoreCase) ? path[9..] : null;
                var (kind, limit) = rpc is not null && Expensive.Any(e => rpc.StartsWith(e, StringComparison.OrdinalIgnoreCase)) ? ("expensive", config.GetValue("RateLimits:Expensive", 120))
                    : path.StartsWith("/mcp", StringComparison.OrdinalIgnoreCase) ? ("mcp", config.GetValue("RateLimits:Mcp", 300))
                    : ("", 0);
                if (limit == 0) return RateLimitPartition.GetNoLimiter("");
                // Per signed-in person or connected app; by address when there is neither.
                var who = http.Request.Cookies[Auth.CallerService.Cookie] ?? (http.Request.Headers.Authorization.ToString() is { Length: > 0 } key ? key : http.Request.Headers["x-api-key"].ToString() is { Length: > 0 } api ? api : http.Connection.RemoteIpAddress?.ToString() ?? "unknown");
                return RateLimitPartition.GetFixedWindowLimiter(kind + Convert.ToHexString(SHA256.HashData(Encoding.UTF8.GetBytes(who))),
                    _ => new FixedWindowRateLimiterOptions { PermitLimit = limit, Window = TimeSpan.FromMinutes(1) });
            });
        });
    }

    /// <summary>Goes first: everything after it sees the real caller and scheme.</summary>
    public static void UseProxyAndHeaders(this WebApplication app)
    {
        app.UseForwardedHeaders();
        app.Use(async (http, next) =>
        {
            var local = http.Request.Host.Host is "localhost" or "127.0.0.1" or "[::1]";
            // A proxy that ends https passes plain http on. When people use the https public address, treat it as https.
            if (!http.Request.IsHttps && !local && Uri.TryCreate(app.Configuration["PublicUrl"], UriKind.Absolute, out var url) && url.Scheme == "https"
                && string.Equals(url.Authority, http.Request.Host.Value, StringComparison.OrdinalIgnoreCase))
                http.Request.Scheme = "https";
            var headers = http.Response.Headers;
            headers.XContentTypeOptions = "nosniff";
            headers["Referrer-Policy"] = "strict-origin-when-cross-origin";
            headers["Permissions-Policy"] = "camera=(), microphone=(), geolocation=(), payment=(), usb=()";
            // Chithii, once connected, may show the app inside its own page. Nobody else.
            headers.ContentSecurityPolicy = $"{Policy} {Auth.ChithiiSetup.MayFrame(app.Configuration)}".TrimEnd();
            if (http.Request.IsHttps && !local) headers.StrictTransportSecurity = "max-age=31536000";
            await next();
        });
    }

    /// <summary>Goes after the error handler: refuses oversized requests and ones another website made the browser send.</summary>
    public static void UseRequestChecks(this WebApplication app) => app.Use(async (http, next) =>
    {
        var request = http.Request;
        var max = app.Configuration.GetValue("MaxRequestBytes", DefaultMaxBody);
        if (request.ContentLength > max)
        {
            http.Response.StatusCode = 413;
            await http.Response.WriteAsJsonAsync(new { code = "VALIDATION_ERROR", message = "That is too much to send at once. Send a smaller file or less text." });
            return;
        }
        if (CrossSite(request, app.Configuration["PublicUrl"])) throw new AppError("FORBIDDEN", "Open this page from the app itself.");
        await next();
    });

    static bool CrossSite(HttpRequest request, string? publicUrl)
    {
        if (HttpMethods.IsGet(request.Method) || HttpMethods.IsHead(request.Method) || HttpMethods.IsOptions(request.Method)) return false;
        if (!request.Path.StartsWithSegments("/api")) return false;
        // Outside programs call these with no cookie.
        if (request.Path.Value is "/api/auth/oauth2/token" or "/api/auth/oauth2/register") return false;
        // Only a browser can set this header, and only truthfully.
        var site = request.Headers["Sec-Fetch-Site"].ToString();
        if (site is "same-origin" or "none") return false;
        var origin = request.Headers.Origin.ToString();
        if (origin == "") return site == "cross-site";
        return !(Uri.TryCreate(origin, UriKind.Absolute, out var from) && from.Scheme is "http" or "https"
            && (string.Equals(from.Authority, request.Host.Value, StringComparison.OrdinalIgnoreCase)
                || Uri.TryCreate(publicUrl, UriKind.Absolute, out var own) && from.GetLeftPart(UriPartial.Authority) == own.GetLeftPart(UriPartial.Authority)));
    }

    /// <summary>A path safe to write in the log: share, embed and map addresses carry a secret.</summary>
    public static string SafePath(PathString path)
    {
        var parts = (path.Value ?? "").Split('/');
        if (parts.Length > 2 && parts[1] is "s" or "e" or "report-map" or "u" or "hooks") parts[parts[1] == "hooks" ? ^1 : 2] = "…";
        return string.Join('/', parts);
    }

    /// <summary>Stops a server that is open to the internet from running with the password everyone can read in the source.</summary>
    public static void CheckSetup(IConfiguration config)
    {
        if (config["PublicUrl"]?.StartsWith("https://", StringComparison.OrdinalIgnoreCase) == true
            && new NpgsqlConnectionStringBuilder(config.GetConnectionString("Db")).Password == "seo_local_dev")
            throw new InvalidOperationException("PublicUrl is https but the database still has the built-in password: change the database user's password, put the new one in DB_PASSWORD in .env, then start again.");
    }
}
