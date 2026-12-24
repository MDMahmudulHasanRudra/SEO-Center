using PuppeteerSharp;

namespace Seo.Api.Crawl;

/// <summary>Opens pages in the Edge or Chrome already on this machine, for sites that build themselves with JavaScript.</summary>
public class Renderer(IConfiguration config, PublicWeb web, ILogger<Renderer> log) : IAsyncDisposable
{
    readonly SemaphoreSlim starting = new(1), pages = new(2);
    IBrowser? browser;
    BrowserProxy? proxy;

    string? BrowserPath => new[]
    {
        config["Crawler:BrowserPath"], @"C:\Program Files (x86)\Microsoft\Edge\Application\msedge.exe", @"C:\Program Files\Microsoft\Edge\Application\msedge.exe",
        @"C:\Program Files\Google\Chrome\Application\chrome.exe", "/usr/bin/chromium", "/usr/bin/google-chrome", "/Applications/Google Chrome.app/Contents/MacOS/Google Chrome",
    }.FirstOrDefault(File.Exists);

    public bool Available => BrowserPath is not null;

    async Task<IBrowser> Browser()
    {
        await starting.WaitAsync();
        try
        {
            if (browser is { IsConnected: true }) return browser;
            // Containers run as root without user namespaces, where Chromium's own sandbox cannot start.
            proxy ??= new BrowserProxy(web);
            // All traffic goes through our own proxy, loopback included, and WebRTC may not go around it.
            string[] arguments = [$"--proxy-server=http://{proxy.Address}", "--proxy-bypass-list=<-loopback>", "--force-webrtc-ip-handling-policy=disable_non_proxied_udp",
                .. config.GetValue<bool>("Crawler:NoSandbox") ? new[] { "--no-sandbox", "--disable-dev-shm-usage" } : []];
            return browser = await Puppeteer.LaunchAsync(new LaunchOptions { ExecutablePath = BrowserPath, Headless = true, Args = arguments });
        }
        finally { starting.Release(); }
    }

    /// <summary>The page's HTML after its scripts ran, or null when it would not load or moved elsewhere.</summary>
    public async Task<(string Html, int Status)?> Render(string url)
    {
        await pages.WaitAsync();
        try
        {
            await using var context = await (await Browser()).CreateBrowserContextAsync();
            await using var page = await context.NewPageAsync();
            await page.SetRequestInterceptionAsync(true);
            page.Request += async (_, e) =>
            {
                try
                {
                    var uri = new Uri(e.Request.Url);
                    var allowed = uri.Scheme is "data" or "blob" || uri.Scheme is "http" or "https" && await web.HostIsPublic(uri.IdnHost);
                    if (allowed && e.Request.ResourceType is not (ResourceType.Image or ResourceType.Media or ResourceType.Font)) await e.Request.ContinueAsync();
                    else await e.Request.AbortAsync();
                }
                catch (Exception error) when (error is PuppeteerException or UriFormatException) { log.LogDebug(error, "A request ended before it was decided"); }
            };
            IResponse? response = null;
            try { response = await page.GoToAsync(url, new NavigationOptions { Timeout = 20_000, WaitUntil = [WaitUntilNavigation.Networkidle2] }); }
            // Some pages never go quiet. What they show by then is what counts.
            catch (NavigationException) when (page.Url == url) { }
            if (Urls.Normalize(page.Url) != Urls.Normalize(url)) return null;
            var html = await page.GetContentAsync();
            return html.Length > 0 ? (html, response is null ? 200 : (int)response.Status) : null;
        }
        catch (PuppeteerException e) { log.LogWarning("Rendering {Url} failed: {Message}", url, e.Message); return null; }
        finally { pages.Release(); }
    }

    /// <summary>Our own HTML as a PNG. Nothing in it can load anything from the network.</summary>
    public async Task<byte[]?> Picture(string html, int width, int height)
    {
        await pages.WaitAsync();
        try
        {
            await using var context = await (await Browser()).CreateBrowserContextAsync();
            await using var page = await context.NewPageAsync();
            await page.SetOfflineModeAsync(true);
            await page.SetViewportAsync(new ViewPortOptions { Width = width, Height = height });
            await page.SetContentAsync(html);
            return await page.ScreenshotDataAsync();
        }
        catch (PuppeteerException e) { log.LogWarning("Drawing a picture failed: {Message}", e.Message); return null; }
        finally { pages.Release(); }
    }

    public async ValueTask DisposeAsync() { if (browser is not null) await browser.DisposeAsync(); proxy?.Dispose(); }
}
