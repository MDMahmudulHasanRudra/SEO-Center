using System.Net;
using System.Net.Sockets;
using System.Text;

namespace Seo.Api.Crawl;

/// <summary>
/// The only road out for the headless browser. A browser given a proxy looks no names up itself, so every page, redirect
/// and request it makes is connected by <see cref="PublicWeb.Open"/>: the address that was checked is the one used.
/// </summary>
public sealed class BrowserProxy : IDisposable
{
    readonly PublicWeb web;
    readonly TcpListener listener = new(IPAddress.Loopback, 0);
    readonly CancellationTokenSource stop = new();

    public BrowserProxy(PublicWeb web)
    {
        this.web = web;
        listener.Start();
        _ = Accept();
    }

    public string Address => $"127.0.0.1:{((IPEndPoint)listener.LocalEndpoint).Port}";

    async Task Accept()
    {
        try { while (true) _ = Serve(await listener.AcceptTcpClientAsync(stop.Token)); }
        catch (Exception e) when (e is OperationCanceledException or SocketException or ObjectDisposedException) { }
    }

    async Task Serve(TcpClient client)
    {
        using var _ = client;
        using var limit = CancellationTokenSource.CreateLinkedTokenSource(stop.Token);
        limit.CancelAfter(TimeSpan.FromMinutes(2));
        try
        {
            var browser = client.GetStream();
            var head = new MemoryStream();
            var one = new byte[1];
            // A byte at a time, so nothing after the headers is taken from the stream.
            while (!head.GetBuffer().AsSpan(0, (int)head.Length).EndsWith("\r\n\r\n"u8))
            {
                if (head.Length > 32_000 || await browser.ReadAsync(one, limit.Token) == 0) return;
                head.WriteByte(one[0]);
            }
            var lines = Encoding.Latin1.GetString(head.ToArray()).Split("\r\n", StringSplitOptions.RemoveEmptyEntries);
            var first = lines[0].Split(' ');
            if (first.Length != 3) return;
            var tunnel = first[0] == "CONNECT";
            if (!Uri.TryCreate(tunnel ? "https://" + first[1] : first[1], UriKind.Absolute, out var url) || !tunnel && url.Scheme != "http") return;
            Stream site;
            try { site = await web.Open(url.IdnHost, url.Port, limit.Token); }
            catch (Exception e) when (e is Core.AppError or SocketException)
            {
                await browser.WriteAsync("HTTP/1.1 403 Forbidden\r\nContent-Length: 0\r\nConnection: close\r\n\r\n"u8.ToArray(), limit.Token);
                return;
            }
            await using var __ = site;
            if (tunnel) await browser.WriteAsync("HTTP/1.1 200 Connection Established\r\n\r\n"u8.ToArray(), limit.Token);
            else
            {
                var upgrade = lines.Any(l => l.StartsWith("Upgrade:", StringComparison.OrdinalIgnoreCase));
                var kept = lines.Skip(1).Where(l => !l.StartsWith("Proxy-", StringComparison.OrdinalIgnoreCase) && (upgrade || !l.StartsWith("Connection:", StringComparison.OrdinalIgnoreCase)));
                // One request per connection: the next one may be for another host, and must be checked again.
                if (!upgrade) kept = kept.Append("Connection: close");
                await site.WriteAsync(Encoding.Latin1.GetBytes($"{first[0]} {url.PathAndQuery} {first[2]}\r\n{string.Join("\r\n", kept)}\r\n\r\n"), limit.Token);
            }
            var up = browser.CopyToAsync(site, limit.Token);
            var down = site.CopyToAsync(browser, limit.Token);
            await (tunnel ? Task.WhenAny(up, down) : down);
            await limit.CancelAsync();
        }
        catch (Exception e) when (e is IOException or OperationCanceledException or SocketException or ObjectDisposedException) { }
    }

    public void Dispose()
    {
        stop.Cancel();
        listener.Stop();
    }
}
