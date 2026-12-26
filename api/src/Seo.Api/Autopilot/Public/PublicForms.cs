using System.Net;
using System.Net.Sockets;
using System.Text.Encodings.Web;
using System.Text.Json;
using Microsoft.AspNetCore.Http.Features;
using Seo.Api.Core;

namespace Seo.Api.Autopilot;

// Owned by the package "inbound". Outside /api, because other websites post here: /f/{key}, /f/{key}/widget.js, /f/{key}/send.
// Nobody is signed in and no cookie is read or set.
public static class PublicForms
{
    const int MaxBody = 16_000;

    public static void Map(WebApplication app)
    {
        app.MapGet("/f/{key}", Page);
        app.MapGet("/f/{key}/widget.js", Widget);
        app.MapMethods("/f/{key}/send", ["OPTIONS"], (string key, HttpContext http, Forms forms, InboundLimit limit) => Send(key, http, forms, limit, preflight: true));
        app.MapPost("/f/{key}/send", (string key, HttpContext http, Forms forms, InboundLimit limit) => Send(key, http, forms, limit, preflight: false));
    }

    static IResult Gone(HttpContext http)
    {
        http.Response.Headers.ContentSecurityPolicy = "default-src 'none'; frame-ancestors 'none'";
        return Results.Text("This form is not active.", "text/plain; charset=utf-8", statusCode: 404);
    }

    static async Task<IResult> Page(string key, HttpContext http, Forms forms)
    {
        if (await forms.Open(key) is not { } form) return Gone(http);
        // May be framed by the owner's websites and by the app, and loads nothing but its own script.
        var frames = string.Join(' ', form.Settings.Hosts(form.Project.Domain).SelectMany(h => new[] { "https://" + h, "http://" + h }));
        http.Response.Headers.ContentSecurityPolicy = $"default-src 'none'; script-src 'self'; style-src 'unsafe-inline'; connect-src 'self'; base-uri 'none'; form-action 'none'; object-src 'none'; frame-ancestors 'self' {frames}".TrimEnd();
        var title = HtmlEncoder.Default.Encode(form.Settings.Texts(form.Business)["title"]);
        return Results.Text($"<!doctype html><html lang=\"{(form.Settings.Language == "bn" ? "bn" : "en")}\"><head><meta charset=\"utf-8\"><meta name=\"viewport\" content=\"width=device-width, initial-scale=1\"><meta name=\"robots\" content=\"noindex\"><title>{title}</title></head>" +
            $"<body style=\"margin:0;padding:12px\"><script src=\"/f/{form.Key}/widget.js\" data-inline></script></body></html>", "text/html; charset=utf-8");
    }

    static readonly Lazy<string> Script = new(() => File.ReadAllText(Path.Combine(AppContext.BaseDirectory, "Assets", "form-widget.js")));

    static async Task<IResult> Widget(string key, HttpContext http, Forms forms)
    {
        http.Response.Headers.CacheControl = "no-store";
        if (await forms.Open(key) is not { } form) return Results.Text("/* This form is not active. */", "text/javascript; charset=utf-8", statusCode: 404);
        var s = form.Settings;
        var words = s.Texts(form.Business);
        var config = JsonSerializer.Serialize(new { w = words, v = FormSettings.Mark(words["consent"]), ts = forms.Ticket(form.Key, DateTimeOffset.UtcNow), color = s.Color, contact = s.Contact, check = s.Check, wa = s.Whatsapp.TrimStart('+'), tel = s.Phone });
        return Results.Text(Script.Value.Replace("__CONFIG__", config), "text/javascript; charset=utf-8");
    }

    static async Task<IResult> Send(string key, HttpContext http, Forms forms, InboundLimit limit, bool preflight)
    {
        var from = Caller(http.Connection.RemoteIpAddress);
        if (!limit.Take($"req:{from}", 40, TimeSpan.FromMinutes(1))) return Results.Json(new FormAnswer(false, "Too many requests. Please try again later."), statusCode: 429);
        if (await forms.Open(key) is not { } form) return Gone(http);
        var origin = http.Request.Headers.Origin.ToString();
        if (!Allowed(origin, form.Settings.Hosts(form.Project.Domain), http.Request.Host.Value, http.RequestServices.GetRequiredService<IConfiguration>()["PublicUrl"]))
            return Results.Json(new FormAnswer(false, "This form is not set up for this website."), statusCode: 403);
        var headers = http.Response.Headers;
        headers.AccessControlAllowOrigin = origin;
        headers.Vary = "Origin";
        if (preflight)
        {
            headers.AccessControlAllowMethods = "POST";
            headers.AccessControlAllowHeaders = "content-type";
            headers.AccessControlMaxAge = "600";
            return Results.NoContent();
        }
        // JSON only: another website's plain <form> cannot send it without the check above being asked first.
        if (!http.Request.HasJsonContentType()) return Results.Json(new FormAnswer(false, "That did not send."), statusCode: 415);
        if (http.Features.Get<IHttpMaxRequestBodySizeFeature>() is { IsReadOnly: false } size) size.MaxRequestBodySize = MaxBody;
        var buffer = new byte[MaxBody + 1];
        var read = await http.Request.Body.ReadAtLeastAsync(buffer, buffer.Length, throwOnEndOfStream: false, http.RequestAborted);
        if (read > MaxBody) return Results.Json(new FormAnswer(false, "That is too long. Please write less."), statusCode: 413);
        FormPost? post;
        try { post = JsonSerializer.Deserialize<FormPost>(buffer.AsSpan(0, read), JsonSerializerOptions.Web); }
        catch (JsonException) { post = null; }
        if (post is null) return Results.Json(new FormAnswer(false, "That did not send."), statusCode: 400);
        var (status, answer) = await forms.Receive(form, post, from, http.RequestAborted);
        return Results.Json(answer, statusCode: status);
    }

    /// <summary>One IPv6 customer has billions of addresses, so the whole block counts as one.</summary>
    public static string Caller(IPAddress? address)
    {
        if (address is null) return "unknown";
        if (address.IsIPv4MappedToIPv6) address = address.MapToIPv4();
        return address.AddressFamily == AddressFamily.InterNetworkV6 ? Convert.ToHexString(address.GetAddressBytes(), 0, 8) : address.ToString();
    }

    /// <summary>The owner's websites, and the hosted page on this server itself.</summary>
    public static bool Allowed(string origin, string[] hosts, string? self, string? publicUrl)
    {
        if (!Uri.TryCreate(origin, UriKind.Absolute, out var from) || from.Scheme is not ("http" or "https")) return false;
        return string.Equals(from.Authority, self, StringComparison.OrdinalIgnoreCase)
            || Uri.TryCreate(publicUrl, UriKind.Absolute, out var own) && from.GetLeftPart(UriPartial.Authority) == own.GetLeftPart(UriPartial.Authority)
            || hosts.Contains(from.IdnHost.ToLowerInvariant());
    }
}
