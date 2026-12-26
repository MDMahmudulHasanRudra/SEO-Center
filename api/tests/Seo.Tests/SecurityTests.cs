using System.Net;
using System.Net.Http.Json;
using System.Text;
using Microsoft.AspNetCore.Builder;
using Microsoft.AspNetCore.Hosting;
using Microsoft.AspNetCore.Mvc.Testing;
using Microsoft.Extensions.Configuration;
using Microsoft.Extensions.DependencyInjection;
using Seo.Api.Crawl;

namespace Seo.Tests;

public class SecurityTests(App app) : IClassFixture<App>
{
    /// <summary>TestServer has no network peer, so a header says who connected.</summary>
    class Peer : IStartupFilter
    {
        public Action<IApplicationBuilder> Configure(Action<IApplicationBuilder> next) => builder =>
        {
            builder.Use((http, on) =>
            {
                http.Connection.RemoteIpAddress = IPAddress.Parse(http.Request.Headers["X-Test-Peer"].FirstOrDefault() ?? "192.0.2.10");
                return on(http);
            });
            next(builder);
        };
    }

    HttpClient With(params (string Key, string Value)[] settings) => app.WithWebHostBuilder(b =>
    {
        foreach (var (key, value) in settings) b.UseSetting(key, value);
        b.ConfigureServices(s => s.AddSingleton<IStartupFilter, Peer>());
    }).CreateClient(new() { AllowAutoRedirect = false, HandleCookies = false });

    static string Header(HttpResponseMessage response, string name) => response.Headers.TryGetValues(name, out var values) ? string.Join(",", values) : "";

    static HttpRequestMessage Post(string url, object body, params (string Name, string Value)[] headers)
    {
        var request = new HttpRequestMessage(HttpMethod.Post, url) { Content = JsonContent.Create(body) };
        foreach (var (name, value) in headers) request.Headers.TryAddWithoutValidation(name, value);
        return request;
    }

    static readonly object SignIn = new { email = "owner@example.com", password = "correct horse battery" };

    [Fact]
    public async Task Pages_carry_protective_headers()
    {
        var response = await app.Web.GetAsync("/api/health");
        var csp = Header(response, "Content-Security-Policy");
        Assert.Contains("default-src 'self'", csp);
        Assert.Contains("script-src 'self';", csp);
        Assert.Contains("frame-ancestors 'self'", csp);
        Assert.Contains("object-src 'none'", csp);
        Assert.Contains("camera=()", Header(response, "Permissions-Policy"));
        Assert.Equal("nosniff", Header(response, "X-Content-Type-Options"));
        Assert.Equal("", Header(response, "Strict-Transport-Security"));
    }

    [Fact]
    public async Task Embeds_and_share_pages_keep_their_own_policy()
    {
        var embed = await app.Web.GetAsync("/e/nothing");
        Assert.Equal("default-src 'none'; frame-ancestors *", Header(embed, "Content-Security-Policy"));
        Assert.Equal("", Header(embed, "X-Frame-Options"));
        var share = await app.Web.GetAsync("/s/nothing");
        Assert.Contains("frame-ancestors 'none'", Header(share, "Content-Security-Policy"));
    }

    [Theory]
    [InlineData("Origin", "https://evil.example")]
    [InlineData("Origin", "null")]
    [InlineData("Origin", "http://localhost.evil.example")]
    [InlineData("Sec-Fetch-Site", "cross-site")]
    public async Task Another_site_cannot_act_with_a_persons_cookie(string name, string value)
    {
        var response = await app.Web.SendAsync(Post("/api/rpc/projects/createProject", new { name = "Forged", domain = "forged.test" }, (name, value)));
        Assert.Equal(HttpStatusCode.Forbidden, response.StatusCode);
    }

    [Fact]
    public async Task The_apps_own_pages_still_work()
    {
        var own = await app.Web.SendAsync(Post("/api/rpc/projects/getProjects", new { }, ("Origin", "http://localhost")));
        Assert.True(own.IsSuccessStatusCode, await own.Content.ReadAsStringAsync());
        // A proxy may change the Host header; the browser still says the page is the same site.
        var proxied = await app.Web.SendAsync(Post("/api/rpc/projects/getProjects", new { }, ("Origin", "https://seo.example"), ("Sec-Fetch-Site", "same-origin")));
        Assert.True(proxied.IsSuccessStatusCode, await proxied.Content.ReadAsStringAsync());
    }

    [Fact]
    public async Task A_https_public_address_means_secure_cookie_and_hsts()
    {
        // Set after start-up: a server started like this with the test database's built-in password is refused.
        var factory = app.WithWebHostBuilder(_ => { });
        var web = factory.CreateClient(new() { AllowAutoRedirect = false, HandleCookies = false });
        factory.Services.GetRequiredService<IConfiguration>()["PublicUrl"] = "https://seo.example";
        // The proxy ends https and passes plain http on, keeping the Host header.
        var response = await web.SendAsync(Post("http://seo.example/api/auth/sign-in/email", SignIn));
        Assert.True(response.IsSuccessStatusCode);
        Assert.Contains("secure", Header(response, "Set-Cookie"), StringComparison.OrdinalIgnoreCase);
        Assert.StartsWith("max-age=", Header(response, "Strict-Transport-Security"));
        // Plain http on this computer stays as it was.
        var local = await web.SendAsync(Post("http://localhost/api/auth/sign-in/email", SignIn));
        Assert.DoesNotContain("secure", Header(local, "Set-Cookie"), StringComparison.OrdinalIgnoreCase);
        Assert.Equal("", Header(local, "Strict-Transport-Security"));
    }

    [Fact]
    public async Task Forwarded_headers_count_only_from_a_trusted_proxy()
    {
        HttpRequestMessage Via(string peer) => Post("http://seo.example/api/auth/sign-in/email", SignIn, ("X-Test-Peer", peer), ("X-Forwarded-Proto", "https"), ("X-Forwarded-For", "203.0.113.7"));
        var off = await With().SendAsync(Via("10.1.2.3"));
        Assert.Equal("", Header(off, "Strict-Transport-Security"));

        var web = With(("TrustedProxies", "10.0.0.0/8, 172.16.0.5"));
        Assert.NotEqual("", Header(await web.SendAsync(Via("10.1.2.3")), "Strict-Transport-Security"));
        Assert.NotEqual("", Header(await web.SendAsync(Via("172.16.0.5")), "Strict-Transport-Security"));
        Assert.Equal("", Header(await web.SendAsync(Via("198.51.100.4")), "Strict-Transport-Security"));
    }

    [Fact]
    public async Task Huge_requests_are_refused()
    {
        var content = new StringContent("{\"name\":\"" + new string('a', 11_000_000) + "\"}", Encoding.UTF8, "application/json");
        var response = await app.Web.PostAsync("/api/rpc/projects/createProject", content);
        Assert.Equal(HttpStatusCode.RequestEntityTooLarge, response.StatusCode);
    }

    [Fact]
    public async Task Expensive_calls_are_limited_and_cheap_ones_are_not()
    {
        var web = With(("RateLimits:Expensive", "3"));
        Task<HttpResponseMessage> Run(string path) => web.SendAsync(Post("/api/rpc/" + path, new { }, ("Cookie", "seo_session=someone")));
        for (var i = 0; i < 3; i++) Assert.NotEqual(HttpStatusCode.TooManyRequests, (await Run("tools-page/checkPage")).StatusCode);
        var refused = await Run("tools-page/checkPage");
        Assert.Equal(HttpStatusCode.TooManyRequests, refused.StatusCode);
        Assert.Contains("RATE_LIMITED", await refused.Content.ReadAsStringAsync());
        Assert.NotEqual(HttpStatusCode.TooManyRequests, (await Run("projects/getProjects")).StatusCode);
    }

    static PublicWeb Guarded() => new(new ConfigurationBuilder().Build());

    [Theory]
    [InlineData("http://127.0.0.1:{0}/")]
    [InlineData("http://localhost:{0}/")]
    [InlineData("http://[::1]:{0}/")]
    [InlineData("http://[::ffff:127.0.0.1]:{0}/")]
    [InlineData("http://2130706433:{0}/")]
    [InlineData("http://0177.0.0.1:{0}/")]
    [InlineData("http://0x7f.1:{0}/")]
    [InlineData("http://0:{0}/")]
    [InlineData("http://10.0.0.1/")]
    [InlineData("http://192.168.1.1/")]
    [InlineData("http://172.20.0.1/")]
    [InlineData("http://100.100.100.200/")]
    [InlineData("http://169.254.169.254/latest/meta-data/")]
    [InlineData("http://[::ffff:a9fe:a9fe]/")]
    [InlineData("http://[fd00:ec2::254]/")]
    [InlineData("http://[fe80::1]/")]
    [InlineData("http://[64:ff9b::a9fe:a9fe]/")]
    [InlineData("http://168.63.129.16/")]
    public async Task Private_addresses_are_never_connected_to(string template)
    {
        using var listener = new System.Net.Sockets.TcpListener(IPAddress.Any, 0);
        listener.Start();
        var url = string.Format(template, ((IPEndPoint)listener.LocalEndpoint).Port);
        var web = Guarded();
        var error = await Assert.ThrowsAnyAsync<Exception>(() => web.Send(url, timeout: TimeSpan.FromSeconds(3)));
        // The system itself refuses to dial 0.0.0.0, before our own check can say anything.
        if (!template.StartsWith("http://0:")) Assert.Contains("not on the public internet", error.ToString());
        Assert.False(listener.Pending());
    }

    [Fact]
    public void The_built_in_database_password_is_refused_on_a_public_https_install()
    {
        static void Check(string url, string password) => Seo.Api.Core.WebSecurity.CheckSetup(new ConfigurationBuilder()
            .AddInMemoryCollection(new Dictionary<string, string?> { ["PublicUrl"] = url, ["ConnectionStrings:Db"] = $"Host=db;Database=seo;Username=seo;Password={password}" }).Build());
        var error = Assert.Throws<InvalidOperationException>(() => Check("https://seo.example", "seo_local_dev"));
        Assert.Contains("DB_PASSWORD", error.Message);
        Check("https://seo.example", "a-long-password-of-my-own");
        Check("http://localhost:8080", "seo_local_dev");
        Check("", "seo_local_dev");
    }

    [Theory]
    [InlineData("/s/secretToken123/raw", "/s/…/raw")]
    [InlineData("/e/emb_secretToken", "/e/…")]
    [InlineData("/report-map/secretPass/3/1/1", "/report-map/…/3/1/1")]
    [InlineData("/u/secretToken", "/u/…")]
    [InlineData("/hooks/chithii/secretKey", "/hooks/chithii/…")]
    [InlineData("/api/rpc/projects/getProjects", "/api/rpc/projects/getProjects")]
    public void Secret_addresses_are_cut_out_of_the_log(string path, string logged) => Assert.Equal(logged, Seo.Api.Core.WebSecurity.SafePath(path));

    /// <summary>A web server on this computer that gives every caller the same answer and counts them.</summary>
    sealed class Site : IDisposable
    {
        readonly System.Net.Sockets.TcpListener listener = new(IPAddress.Loopback, 0);
        public int Calls;
        public string Seen = "";
        public int Port => ((IPEndPoint)listener.LocalEndpoint).Port;

        public Site(string answer)
        {
            listener.Start();
            _ = Task.Run(async () =>
            {
                while (true)
                {
                    using var client = await listener.AcceptTcpClientAsync();
                    var stream = client.GetStream();
                    var buffer = new byte[8192];
                    var read = await stream.ReadAsync(buffer);
                    Seen = Encoding.Latin1.GetString(buffer, 0, read);
                    Interlocked.Increment(ref Calls);
                    await stream.WriteAsync(Encoding.UTF8.GetBytes(answer));
                }
            });
        }

        public void Dispose() => listener.Stop();
    }

    static string Page(string html) => $"HTTP/1.1 200 OK\r\nContent-Type: text/html\r\nContent-Length: {Encoding.UTF8.GetByteCount(html)}\r\nConnection: close\r\n\r\n{html}";
    static string Redirect(string to) => $"HTTP/1.1 302 Found\r\nLocation: {to}\r\nContent-Length: 0\r\nConnection: close\r\n\r\n";

    /// <summary>Names answer as told, and a connection to an address that passed the check lands on a server here.</summary>
    static (PublicWeb Web, List<IPEndPoint> Dialed) Pretend(int port, Func<string, string> addressOf)
    {
        var web = Guarded();
        var dialed = new List<IPEndPoint>();
        web.Resolve = (host, _) => Task.FromResult(new[] { IPAddress.Parse(IPAddress.TryParse(host, out var literal) ? literal.ToString() : addressOf(host)) });
        web.Dial = async (to, stop) =>
        {
            dialed.Add(to);
            var socket = new System.Net.Sockets.Socket(System.Net.Sockets.SocketType.Stream, System.Net.Sockets.ProtocolType.Tcp);
            await socket.ConnectAsync(IPAddress.Loopback, port, stop);
            return new System.Net.Sockets.NetworkStream(socket, ownsSocket: true);
        };
        return (web, dialed);
    }

    [Theory]
    [InlineData("http://127.0.0.1/admin")]
    [InlineData("http://private.test/")]
    [InlineData("http://169.254.169.254/latest/meta-data/")]
    public async Task A_redirect_to_a_private_address_is_refused_at_that_hop(string target)
    {
        using var site = new Site(Redirect(target));
        var (web, dialed) = Pretend(site.Port, host => host == "private.test" ? "10.0.0.5" : "93.184.216.34");
        var error = await Assert.ThrowsAnyAsync<Exception>(() => web.Follow("http://public.test/", TimeSpan.FromSeconds(5)));
        Assert.Contains("not on the public internet", error.ToString());
        Assert.Equal("93.184.216.34", Assert.Single(dialed).Address.ToString());
    }

    [Fact]
    public async Task A_name_that_changes_its_answer_cannot_get_inside()
    {
        using var site = new Site(Page("inside"));
        var answers = new Queue<string>(["93.184.216.34", "127.0.0.1"]);
        var (web, dialed) = Pretend(site.Port, _ => answers.Dequeue());
        var url = await web.StartUrl("http://rebind.test/");
        var error = await Assert.ThrowsAnyAsync<Exception>(() => web.Send(url, timeout: TimeSpan.FromSeconds(5)));
        Assert.Contains("not on the public internet", error.ToString());
        Assert.Empty(dialed);
    }

    static async Task<string> ThroughProxy(BrowserProxy proxy, string request)
    {
        using var client = new System.Net.Sockets.TcpClient();
        await client.ConnectAsync(IPEndPoint.Parse(proxy.Address));
        var stream = client.GetStream();
        await stream.WriteAsync(Encoding.Latin1.GetBytes(request));
        var buffer = new byte[4096];
        var read = await stream.ReadAsync(buffer).AsTask().WaitAsync(TimeSpan.FromSeconds(10));
        return Encoding.Latin1.GetString(buffer, 0, read);
    }

    [Fact]
    public async Task The_browsers_proxy_refuses_private_addresses_and_connects_to_the_checked_one()
    {
        using var site = new Site(Page("hello"));
        var (web, dialed) = Pretend(site.Port, host => host == "private.test" ? "192.168.0.9" : "93.184.216.34");
        using var proxy = new BrowserProxy(web);
        foreach (var request in new[] { "GET http://private.test/ HTTP/1.1", "GET http://127.0.0.1:8080/ HTTP/1.1", "CONNECT 169.254.169.254:443 HTTP/1.1", "CONNECT [::1]:443 HTTP/1.1" })
            Assert.StartsWith("HTTP/1.1 403", await ThroughProxy(proxy, request + "\r\n\r\n"));
        Assert.Empty(dialed);
        Assert.Contains("hello", await ThroughProxy(proxy, "GET http://public.test/a?b=1 HTTP/1.1\r\nHost: public.test\r\nProxy-Connection: keep-alive\r\n\r\n"));
        Assert.StartsWith("GET /a?b=1 HTTP/1.1\r\n", site.Seen);
        Assert.DoesNotContain("Proxy-", site.Seen);
        Assert.StartsWith("HTTP/1.1 200", await ThroughProxy(proxy, "CONNECT public.test:443 HTTP/1.1\r\n\r\n"));
        Assert.All(dialed, to => Assert.Equal("93.184.216.34", to.Address.ToString()));
    }

    [Fact]
    public async Task The_headless_browser_loads_pages_through_the_proxy()
    {
        // Linux test machines do not let Chromium start its own sandbox; the Docker image sets the same.
        using var site = new Site(Page("<p id=x></p><script>x.textContent='ran'</script>"));
        var config = new ConfigurationBuilder().AddInMemoryCollection(new Dictionary<string, string?> { ["Crawler:AllowPrivateHosts"] = "true", ["Crawler:NoSandbox"] = OperatingSystem.IsLinux().ToString() }).Build();
        var web = new PublicWeb(config);
        var dials = 0;
        var real = web.Dial;
        web.Dial = (to, stop) => { Interlocked.Increment(ref dials); return real(to, stop); };
        await using var renderer = new Renderer(config, web, Microsoft.Extensions.Logging.Abstractions.NullLogger<Renderer>.Instance);
        if (!renderer.Available) return;
        var page = await renderer.Render($"http://127.0.0.1:{site.Port}/");
        Assert.Contains("ran</p>", page?.Html);
        Assert.True(dials > 0, "The browser went around the proxy.");
    }

    [Fact]
    public async Task A_typed_AI_server_address_cannot_point_inside()
    {
        using var site = new Site(Page("""{"choices":[{"message":{"content":"secret"}}]}"""));
        var factory = app.WithWebHostBuilder(b => b.UseSetting("Crawler:AllowPrivateHosts", "false").UseSetting("OpenRouter:ApiKey", "")
            .UseSetting("Ai:Provider", "other").UseSetting("Ai:BaseUrl", $"http://127.0.0.1:{site.Port}/v1").UseSetting("Ai:Model", "m"));
        using var scope = factory.Services.CreateScope();
        var ai = scope.ServiceProvider.GetRequiredService<Seo.Api.Providers.OpenRouter>();
        await Assert.ThrowsAnyAsync<Exception>(() => ai.Chat(new() { ["messages"] = new System.Text.Json.Nodes.JsonArray() }, "test"));
        Assert.Equal(0, site.Calls);
    }
}
