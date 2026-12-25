using System.Globalization;
using System.Net;
using System.Security.Cryptography;
using System.Text;
using System.Text.Json;
using Microsoft.EntityFrameworkCore;
using Seo.Api.Core;
using Seo.Api.Crawl;
using Seo.Api.Data;
using Seo.Api.Providers;

namespace Seo.Api.Features;

/// <summary>Lets a report's reader load map tiles without signing in: a signed pass for the area around the report's own grid, for one day.</summary>
public static class MapPass
{
    record Area(double South, double West, double North, double East, int Near, int Far);
    const int MaxZoom = 18, Margin = 4;

    static byte[] Sign(string text, string key) => HMACSHA256.HashData(Encoding.UTF8.GetBytes($"seo:report-map:{key}"), Encoding.UTF8.GetBytes(text));

    static List<(double Lat, double Lng)> Points(JsonElement block)
    {
        List<(double, double)> points = [];
        if (block.ValueKind != JsonValueKind.Object || !block.TryGetProperty("keywords", out var keywords) || keywords.ValueKind != JsonValueKind.Array) return points;
        foreach (var keyword in keywords.EnumerateArray())
        {
            if (keyword.ValueKind != JsonValueKind.Object || !keyword.TryGetProperty("points", out var list) || list.ValueKind != JsonValueKind.Array) return [];
            foreach (var p in list.EnumerateArray())
            {
                if (p.ValueKind != JsonValueKind.Object || !p.TryGetProperty("lat", out var a) || !p.TryGetProperty("lng", out var b) || a.ValueKind != JsonValueKind.Number || b.ValueKind != JsonValueKind.Number) return [];
                var (lat, lng) = (a.GetDouble(), b.GetDouble());
                if (Math.Abs(lat) > 85 || Math.Abs(lng) > 180) return [];
                points.Add((lat, lng));
            }
        }
        return points;
    }

    static double MercatorY(double lat) { var r = lat * Math.PI / 180; return (1 - Math.Log(Math.Tan(r) + 1 / Math.Cos(r)) / Math.PI) / 2; }

    static Area Around(List<(double Lat, double Lng)> points)
    {
        var (south, north, west, east) = (points.Min(p => p.Lat), points.Max(p => p.Lat), points.Min(p => p.Lng), points.Max(p => p.Lng));
        var (padLat, padLng) = (Math.Max((north - south) * 1.5, 0.03), Math.Max((east - west) * 1.5, 0.03));
        var (width, height) = ((east - west) / 360 * 256, (MercatorY(south) - MercatorY(north)) * 256);
        double Fit(double w, double h) => Math.Log2(Math.Min(w / width, h / height));
        static int Clamp(double zoom) => (int)Math.Clamp(zoom, 0, MaxZoom);
        // The map is drawn between 160 and 1080 pixels wide; two zoom steps either way.
        return new(south - padLat, west - padLng, north + padLat, east + padLng, Math.Max(0, Clamp(Math.Floor(Fit(160, 160))) - 2), Math.Min(MaxZoom, Clamp(Math.Ceiling(Fit(1080, 360))) + 2));
    }

    public static string[] For(List<JsonElement> blocks, string? key)
    {
        if (key is null) return [];
        var until = DateTimeOffset.UtcNow.AddDays(1).ToUnixTimeSeconds();
        return blocks.Select(Points).Where(p => p.Count > 0).Select(p =>
        {
            var a = Around(p);
            var text = FormattableString.Invariant($"{a.South:F5}~{a.West:F5}~{a.North:F5}~{a.East:F5}~{a.Near}~{a.Far}~{until}");
            return $"{text}~{Convert.ToHexStringLower(Sign(text, key))}";
        }).Distinct().ToArray();
    }

    public static bool Allows(string pass, string? key, int z, int x, int y)
    {
        var parts = pass.Split('~');
        if (key is null || parts.Length != 8 || parts[7].Length != 64 || !parts[7].All(char.IsAsciiHexDigitLower) && !parts[7].All(char.IsAsciiHexDigit)) return false;
        if (!CryptographicOperations.FixedTimeEquals(Convert.FromHexString(parts[7]), Sign(string.Join('~', parts[..7]), key))) return false;
        var n = parts[..7].Select(p => double.Parse(p, CultureInfo.InvariantCulture)).ToArray();
        if (n[6] < DateTimeOffset.UtcNow.ToUnixTimeSeconds() || z < n[4] || z > n[5]) return false;
        double size = 1L << z;
        double Lat(double row) => 180 / Math.PI * Math.Atan(Math.Sinh(Math.PI - 2 * Math.PI * row / size));
        return (x - Margin) / size * 360 - 180 < n[3] && (x + 1 + Margin) / size * 360 - 180 > n[1] && Lat(y + 1 + Margin) < n[2] && Lat(y - Margin) > n[0];
    }
}

/// <summary>
/// Reports as pages. The HTML was written by an assistant, so it is never trusted: every answer carries a sandbox
/// that blocks its scripts, its requests and any access to the app's own origin.
/// </summary>
public static class ReportPages
{
    const string Sandbox = "allow-popups allow-popups-to-escape-sandbox",
        Rules = "default-src 'none'; style-src 'unsafe-inline'; img-src data: 'self'; font-src data:; connect-src 'self'; form-action 'none'; base-uri 'none'; object-src 'none'; frame-ancestors 'self'",
        PrintScript = "addEventListener(\"load\",()=>{for(const d of document.querySelectorAll(\"details\"))d.open=true;setTimeout(()=>print(),150)})";
    static readonly string PrintHash = Convert.ToBase64String(SHA256.HashData(Encoding.UTF8.GetBytes(PrintScript)));

    static IResult Text(string text, int status) => Results.Text(text, "text/plain; charset=utf-8", statusCode: status);
    static IResult BadGrid() => Text("This report has invalid rank grid data. Ask the author to correct it and save again.", 422);
    static IResult NotShared() => Text("This report isn't shared.", 404);

    static IResult Document(HttpContext http, string html, string[] passes, bool print)
    {
        List<string> scripts = [];
        if (passes.Length > 0)
        {
            var nonce = Convert.ToHexStringLower(RandomNumberGenerator.GetBytes(16));
            scripts.Add($"'nonce-{nonce}'");
            var tag = $"<script nonce=\"{nonce}\" src=\"/report-widgets/v1.js\" data-map-grants=\"{string.Join(' ', passes)}\" defer></script>";
            var start = html.TrimStart().StartsWith("<!doctype", StringComparison.OrdinalIgnoreCase) ? html.IndexOf('>') + 1 : 0;
            html = html.Insert(start, tag);
        }
        if (print)
        {
            scripts.Add($"'sha256-{PrintHash}'");
            var end = html.LastIndexOf("</body>", StringComparison.Ordinal) is var body and >= 0 ? body : html.LastIndexOf("</html>", StringComparison.Ordinal) is var last and >= 0 ? last : html.Length;
            html = html.Insert(end, $"<script>{PrintScript}</script>");
        }
        var h = http.Response.Headers;
        h.ContentSecurityPolicy = scripts.Count == 0 ? $"sandbox {Sandbox}; {Rules}" : $"sandbox allow-scripts {Sandbox}{(print ? " allow-modals" : "")}; script-src {string.Join(' ', scripts)}; {Rules}";
        h["Cross-Origin-Opener-Policy"] = "same-origin";
        h["Referrer-Policy"] = "no-referrer";
        return Results.Text(html, "text/html; charset=utf-8");
    }

    record Shared(string Id, string ProjectId, string OrganizationId, string? Domain, string Title, string Summary, string UpdatedAt);
    static async Task<Shared?> FindShared(SeoDb db, string token) => !Reports.IsToken(token) ? null :
        await db.Reports.Where(r => r.ShareToken == token && r.Project.ArchivedAt == null).Select(r => new Shared(r.Id, r.ProjectId, r.Project.OrganizationId, r.Project.Domain, r.Title, r.Summary, r.UpdatedAt)).FirstOrDefaultAsync();

    public static string PublicUrl(IConfiguration config, HttpRequest request) => (config["PublicUrl"] is { Length: > 0 } url ? url : $"{request.Scheme}://{request.Host}").TrimEnd('/');

    public static void Map(WebApplication app)
    {
        app.MapGet("/r/{id}", async (string id, string? print, HttpContext http, SeoDb db, Auth.CallerService callers, GoogleMaps maps) =>
        {
            http.Response.Headers.CacheControl = "private, no-store";
            Ctx ctx;
            try { ctx = await callers.Resolve(http, null, false); }
            catch (AppError e) when (e.Code == "UNAUTHENTICATED") { return Results.Redirect($"/sign-in?redirect={Uri.EscapeDataString($"/r/{Uri.EscapeDataString(id)}")}"); }
            Providers.CostScope.Current = ctx;
            var project = await db.Reports.Where(r => r.Id == id && r.Project.OrganizationId == ctx.OrganizationId).Select(r => new { r.ProjectId, r.Project.Name, r.Project.ArchivedAt }).FirstOrDefaultAsync();
            var seesAll = Auth.Permissions.Can(ctx.Role, Auth.Permissions.AllProjects);
            if (project?.ArchivedAt is not null && seesAll) return Text($"This project is archived, so its reports are hidden. Restore {project.Name} to read them.", 404);
            if (project is null || await callers.AccessibleProject(ctx, project.ProjectId) is null) return Text("This report does not exist or you do not have access to it.", 404);
            var html = await db.Reports.Where(r => r.Id == id).Select(r => r.Html).SingleAsync();
            return Reports.Grids(html) is { } grids ? Document(http, grids.Html, MapPass.For(grids.Blocks, maps.Key), print == "1") : BadGrid();
        });

        app.MapGet("/s/{token}/raw", async (string token, HttpContext http, SeoDb db, GoogleMaps maps) =>
        {
            http.Response.Headers.CacheControl = "private, no-store";
            http.Response.Headers["X-Robots-Tag"] = "noindex, nofollow";
            if (await FindShared(db, token) is not { } report) return NotShared();
            Providers.CostScope.Current = Providers.CostScope.For(report.OrganizationId);
            // Opened on its own instead of inside the share page.
            if (http.Request.Headers["Sec-Fetch-Dest"] is [{ } dest] && dest != "iframe") return Results.Redirect($"/s/{token}");
            var html = await db.Reports.Where(r => r.Id == report.Id).Select(r => r.Html).SingleAsync();
            return Reports.Grids(html) is { } grids ? Document(http, grids.Html, MapPass.For(grids.Blocks, maps.Key), false) : BadGrid();
        });

        app.MapGet("/s/{token}", async (string token, HttpContext http, SeoDb db, IConfiguration config) =>
        {
            http.Response.Headers.CacheControl = "private, no-store";
            http.Response.Headers["X-Robots-Tag"] = "noindex, nofollow";
            http.Response.Headers["Referrer-Policy"] = "no-referrer";
            var nonce = Convert.ToHexStringLower(RandomNumberGenerator.GetBytes(16));
            http.Response.Headers.ContentSecurityPolicy = $"default-src 'none'; script-src 'nonce-{nonce}'; style-src 'unsafe-inline'; img-src 'self'; frame-src 'self'; base-uri 'none'; form-action 'none'; frame-ancestors 'none'";
            if (await FindShared(db, token) is not { } report)
                return Results.Text(SharePage("Report not shared", "", "<main><h1>This report isn't shared</h1><p>The link may have been turned off. Ask the person who sent it for a new one.</p></main>"), "text/html; charset=utf-8", statusCode: 404);
            static string E(string text) => WebUtility.HtmlEncode(text);
            var url = $"{PublicUrl(config, http.Request)}/s/{token}";
            var about = report.Summary.Split('\n').Select(l => l.Trim()).FirstOrDefault(l => l.Length > 0) ?? "";
            if (about.Length > 200) about = $"{about[..199].TrimEnd()}…";
            var head = $"""
                <meta property="og:type" content="article"><meta property="og:title" content="{E(report.Title)}"><meta property="og:description" content="{E(about)}"><meta name="description" content="{E(about)}">
                <meta property="og:url" content="{E(url)}"><meta property="og:image" content="{E(url)}/og.png"><meta property="og:image:width" content="1200"><meta property="og:image:height" content="630"><meta name="twitter:card" content="summary_large_image">
                """;
            var updated = Schedule.Parse(report.UpdatedAt).ToString("MMMM d, yyyy", CultureInfo.InvariantCulture);
            return Results.Text(SharePage(report.Title, head, $$"""
                <header><div class="title"><h1>{{E(report.Title)}}</h1><p class="meta">Updated {{updated}}</p></div><button type="button" class="btn" id="share"><span>Share</span></button></header>
                <iframe src="/s/{{token}}/raw" sandbox="allow-scripts {{Sandbox}}" referrerpolicy="no-referrer" title="{{E(report.Title)}}"></iframe>
                <script nonce="{{nonce}}">
                document.getElementById("share").addEventListener("click",async function(){
                  var url=location.href,label=this.querySelector("span");
                  if(matchMedia("(pointer: coarse)").matches&&navigator.share){try{await navigator.share({title:document.title,url:url})}catch(e){}return}
                  try{await navigator.clipboard.writeText(url);label.textContent="Link copied"}catch(e){label.textContent="Copy failed"}
                  setTimeout(function(){label.textContent="Share"},2000);
                });
                </script>
                """), "text/html; charset=utf-8");
        });

        app.MapGet("/s/{token}/og.png", async (string token, HttpContext http, SeoDb db, FileStore files, Renderer renderer) =>
        {
            http.Response.Headers["X-Robots-Tag"] = "noindex, nofollow";
            if (await FindShared(db, token) is not { } report) return NotShared();
            var key = $"share-image/{Convert.ToHexStringLower(SHA256.HashData(Encoding.UTF8.GetBytes($"{report.Title}\n{report.Domain}")))}.png";
            if (await files.Get(key) is { } kept) return Results.Bytes(kept.Content, "image/png");
            var picture = renderer.Available ? await renderer.Picture($"""
                <body style="margin:0;width:1200px;height:630px;box-sizing:border-box;padding:80px;display:flex;flex-direction:column;justify-content:space-between;background:#fff;color:#1a1a1a;font-family:system-ui,'Segoe UI',sans-serif">
                <div style="font-size:64px;font-weight:600;line-height:1.15;display:-webkit-box;-webkit-line-clamp:4;-webkit-box-orient:vertical;overflow:hidden">{WebUtility.HtmlEncode(report.Title)}</div>
                <div style="font-size:32px;color:#666">{WebUtility.HtmlEncode(report.Domain ?? "SEO report")}</div></body>
                """, 1200, 630) : null;
            if (picture is null) return Text("No preview image.", 404);
            await files.Put(key, picture, "image/png");
            return Results.Bytes(picture, "image/png");
        });

        app.MapGet("/report-map/{pass}/{z:int}/{x:int}/{y:int}", async (string pass, int z, int x, int y, HttpContext http, GoogleMaps maps, Integrations.SettingsStore store) =>
        {
            // The pass was signed with one team's map key, so that team, and no other, draws the tile.
            bool Signed(string team) { Providers.CostScope.Current = Providers.CostScope.For(team); return MapPass.Allows(pass, maps.Key, z, x, y); }
            if (z is < 0 or > 18 || x < 0 || y < 0 || x >= 1 << z || y >= 1 << z || !store.Teams.Prepend(store.ServerTeam).OfType<string>().Any(Signed))
            {
                http.Response.Headers.CacheControl = "no-store";
                (http.Response.StatusCode, http.Response.ContentType) = (404, "text/plain");
                await http.Response.WriteAsync("No such tile.");
                return;
            }
            await maps.Tile(http, z, x, y);
        });
    }

    static string SharePage(string title, string head, string body) => $$"""
        <!doctype html><html lang="en"><head><meta charset="utf-8"><meta name="viewport" content="width=device-width, initial-scale=1, viewport-fit=cover"><meta name="robots" content="noindex, nofollow">
        <title>{{WebUtility.HtmlEncode(title)}}</title>{{head}}<link rel="icon" href="/favicon.ico"><style>
        :root{color-scheme:light dark;--bg:oklch(97% 0 0);--surface:oklch(100% 0 0);--border:oklch(92% 0 0);--text:oklch(20% 0 0);--muted:oklch(45% 0 0)}
        @media (prefers-color-scheme:dark){:root{--bg:oklch(12% 0 0);--surface:oklch(18% 0 0);--border:oklch(27% 0 0);--text:oklch(92% 0 0);--muted:oklch(70% 0 0)} }
        *{box-sizing:border-box}html,body{height:100%;margin:0}body{display:flex;flex-direction:column;background:var(--bg);color:var(--text);font:14px/1.5 system-ui,"Segoe UI",sans-serif}
        header{display:flex;align-items:center;justify-content:space-between;gap:16px;padding:8px 16px;background:var(--surface);border-bottom:1px solid var(--border)}.title{min-width:0}
        h1{margin:0;font-size:14px;font-weight:500;white-space:nowrap;overflow:hidden;text-overflow:ellipsis}.meta{margin:0;font-size:12px;color:var(--muted)}
        .btn{height:32px;padding:0 12px;border:1px solid var(--border);border-radius:6px;font:inherit;font-weight:600;color:inherit;background:transparent;cursor:pointer}
        iframe{flex:1;min-height:0;width:100%;border:0;background:var(--surface)}main{margin:auto;padding:24px;text-align:center}main h1{font-size:18px;white-space:normal}main p{color:var(--muted)}
        </style></head><body>{{body}}</body></html>
        """;
}
