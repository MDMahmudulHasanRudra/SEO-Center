using System.Net;
using System.Net.Sockets;
using System.Text;
using Seo.Api.Core;

namespace Seo.Api.Crawl;

/// <summary>
/// Fetches addresses that people type in or that pages link to. Refuses anything inside the private network,
/// checked at the moment of connecting so a DNS answer can't change in between.
/// </summary>
public class PublicWeb
{
    public const string Agent = "SeoAudit/1.0";
    readonly bool allowPrivate;
    public bool AllowsPrivate => allowPrivate;
    readonly HttpClient client;

    public PublicWeb(IConfiguration config)
    {
        allowPrivate = config.GetValue<bool>("Crawler:AllowPrivateHosts");
        client = new(new SocketsHttpHandler
        {
            AllowAutoRedirect = false, UseCookies = false, UseProxy = false, AutomaticDecompression = DecompressionMethods.All, PooledConnectionLifetime = TimeSpan.FromMinutes(2),
            MaxResponseHeadersLength = 64, ConnectTimeout = TimeSpan.FromSeconds(10),
            ConnectCallback = (context, stop) => Open(context.DnsEndPoint.Host, context.DnsEndPoint.Port, stop),
        }) { Timeout = Timeout.InfiniteTimeSpan };
    }

    /// <summary>Looking a name up and opening the socket. Tests replace these, so nothing real is ever reached.</summary>
    public Func<string, CancellationToken, Task<IPAddress[]>> Resolve { get; set; } = Dns.GetHostAddressesAsync;
    public Func<IPEndPoint, CancellationToken, ValueTask<Stream>> Dial { get; set; } = Connect;

    /// <summary>Looks the name up once and connects to an address that passed the check, never to the name again.</summary>
    public ValueTask<Stream> Open(string host, int port, CancellationToken stop) => Open(host, port, allowPrivate, stop);

    async ValueTask<Stream> Open(string host, int port, bool any, CancellationToken stop)
    {
        var addresses = (await Resolve(host.Trim('[', ']'), stop)).Where(a => any || IsPublic(a)).OrderBy(a => a.AddressFamily == AddressFamily.InterNetworkV6).ToArray();
        if (addresses.Length == 0) throw new AppError("CRAWL_TARGET_BLOCKED", "This address is not on the public internet.");
        for (var i = 0; ; i++)
        {
            try { return await Dial(new IPEndPoint(addresses[i], port), stop); }
            // One of a site's addresses can be down, or IPv6 missing here; the next may answer.
            catch (SocketException) when (i < addresses.Length - 1) { }
        }
    }

    static async ValueTask<Stream> Connect(IPEndPoint to, CancellationToken stop)
    {
        var socket = new Socket(to.AddressFamily, SocketType.Stream, ProtocolType.Tcp) { NoDelay = true };
        try { await socket.ConnectAsync(to, stop); return new NetworkStream(socket, ownsSocket: true); }
        catch { socket.Dispose(); throw; }
    }

    /// <summary>Marks a request whose address a person typed, so it may only reach the public internet.</summary>
    public static readonly HttpRequestOptionsKey<bool> OnlyPublic = new("only-public");

    /// <summary>For a client that also talks to programs on this computer: the marked requests are checked like any other fetch.</summary>
    public HttpMessageHandler ForTypedAddresses() => new SocketsHttpHandler
    {
        AllowAutoRedirect = false, PooledConnectionLifetime = TimeSpan.FromMinutes(2),
        ConnectCallback = (context, stop) =>
        {
            // A different host here is the server's own outgoing proxy, not the typed address.
            var typed = context.InitialRequestMessage.Options.TryGetValue(OnlyPublic, out var marked) && marked && context.InitialRequestMessage.RequestUri?.IdnHost == context.DnsEndPoint.Host.Trim('[', ']');
            return Open(context.DnsEndPoint.Host, context.DnsEndPoint.Port, !typed || allowPrivate, stop);
        },
    };

    public static bool IsPublic(IPAddress address)
    {
        if (address.IsIPv4MappedToIPv6) address = address.MapToIPv4();
        var b = address.GetAddressBytes();
        if (address.AddressFamily == AddressFamily.InterNetwork)
            return !(b[0] is 0 or 10 or 127 or >= 224 || b[0] == 169 && b[1] == 254 || b[0] == 172 && b[1] is >= 16 and <= 31 || b[0] == 192 && b[1] == 168
                || b[0] == 100 && b[1] is >= 64 and <= 127 || b[0] == 198 && b[1] is 18 or 19 || b[0] == 192 && b[1] == 0 && b[2] == 0
                // Azure's own service address: it looks public and answers only inside their network.
                || b is [168, 63, 129, 16]);
        // Global unicast only, and not the ranges that wrap an IPv4 address (6to4, Teredo).
        return (b[0] & 0xe0) == 0x20 && !(b[0] == 0x20 && b[1] == 0x02) && !(b[0] == 0x20 && b[1] == 0x01 && b[2] == 0 && b[3] == 0);
    }

    /// <summary>Whether every address behind a host is public. For things that connect on their own, like the browser.</summary>
    public async Task<bool> HostIsPublic(string host)
    {
        if (allowPrivate) return true;
        try { var found = await Resolve(host.Trim('[', ']'), default); return found.Length > 0 && found.All(IsPublic); }
        catch (SocketException) { return false; }
    }

    /// <summary>Checks a typed-in address and returns it in full form.</summary>
    public async Task<string> StartUrl(string input)
    {
        var text = input.Trim();
        if (!text.StartsWith("http://", StringComparison.OrdinalIgnoreCase) && !text.StartsWith("https://", StringComparison.OrdinalIgnoreCase)) text = "https://" + text;
        if (!Uri.TryCreate(text, UriKind.Absolute, out var uri) || uri.Host == "") throw AppError.Invalid("Enter a valid website address.");
        if (uri.UserInfo != "") throw AppError.Invalid("Remove credentials from the start URL.");
        IPAddress[] found;
        try { found = await Resolve(uri.IdnHost, default); }
        catch (SocketException) { throw AppError.Invalid($"We couldn't find {uri.Host}. Check the spelling."); }
        if (!allowPrivate && !found.Any(IsPublic)) throw new AppError("CRAWL_TARGET_BLOCKED");
        return uri.GetComponents(UriComponents.HttpRequestUrl, UriFormat.UriEscaped);
    }

    /// <summary>One request, redirects not followed. Dispose the response.</summary>
    public async Task<HttpResponseMessage> Send(string url, IReadOnlyDictionary<string, string>? headers = null, TimeSpan? timeout = null, HttpMethod? method = null, HttpContent? content = null, CancellationToken stop = default)
    {
        using var limit = CancellationTokenSource.CreateLinkedTokenSource(stop);
        limit.CancelAfter(timeout ?? TimeSpan.FromSeconds(15));
        var request = new HttpRequestMessage(method ?? HttpMethod.Get, url) { Content = content };
        request.Headers.TryAddWithoutValidation("User-Agent", Agent);
        foreach (var (name, value) in headers ?? new Dictionary<string, string>()) request.Headers.TryAddWithoutValidation(name, value);
        return await client.SendAsync(request, HttpCompletionOption.ResponseHeadersRead, limit.Token);
    }

    /// <summary>Follows up to five redirects. The headers callback runs per hop so credentials never leave their own host.</summary>
    public async Task<(HttpResponseMessage Response, string Url)?> Follow(string url, TimeSpan timeout, Func<string, IReadOnlyDictionary<string, string>?>? headers = null)
    {
        for (var hop = 0; hop <= 5; hop++)
        {
            var response = await Send(url, headers?.Invoke(url), timeout);
            if ((int)response.StatusCode is < 300 or >= 400) return (response, url);
            var location = response.Headers.Location;
            response.Dispose();
            if (location is null || !Uri.TryCreate(new Uri(url), location, out var next) || next.Scheme is not ("http" or "https")) return null;
            url = next.AbsoluteUri;
        }
        return null;
    }

    /// <summary>Reads at most this many bytes. Null when there was more and the caller wants all or nothing.</summary>
    public static async Task<byte[]?> Bytes(HttpResponseMessage response, int max, bool cut = true, CancellationToken stop = default)
    {
        using var limit = CancellationTokenSource.CreateLinkedTokenSource(stop);
        limit.CancelAfter(TimeSpan.FromSeconds(20));
        await using var stream = await response.Content.ReadAsStreamAsync(limit.Token);
        var buffer = new MemoryStream();
        var part = new byte[81920];
        while (await stream.ReadAsync(part, limit.Token) is var read && read > 0)
        {
            buffer.Write(part, 0, Math.Min(read, max - (int)buffer.Length));
            if (buffer.Length >= max) return cut ? buffer.ToArray() : null;
        }
        return buffer.ToArray();
    }

    public static async Task<string> Text(HttpResponseMessage response, int max)
    {
        var bytes = await Bytes(response, max) ?? [];
        var encoding = Encoding.UTF8;
        try { if (response.Content.Headers.ContentType?.CharSet?.Trim('"') is { Length: > 0 } name) encoding = Encoding.GetEncoding(name); }
        catch (ArgumentException) { }
        return encoding.GetString(bytes);
    }
}
