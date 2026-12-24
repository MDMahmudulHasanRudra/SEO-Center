using System.Net;
using System.Net.Http.Json;
using System.Text.Json.Nodes;
using Microsoft.AspNetCore.Builder;
using Microsoft.AspNetCore.Hosting;
using Microsoft.AspNetCore.Http;
using Microsoft.AspNetCore.Mvc.Testing;
using Microsoft.Extensions.DependencyInjection;
using Npgsql;

// Hangfire keeps its storage in a static, so two apps running side by side in one process would mix up their jobs.
[assembly: CollectionBehavior(DisableTestParallelization = true)]

namespace Seo.Tests;

/// <summary>The real app on an empty database, with Google and the analytics tools played by this process.</summary>
public class App : WebApplicationFactory<Program>, IAsyncLifetime
{
    const string Server = "Host=localhost;Port=5434;Username=seo;Password=seo_local_dev";
    readonly string database = "seo_unit_" + Guid.NewGuid().ToString("N")[..8];
    readonly string files = Directory.CreateTempSubdirectory("seo-tests-").FullName;
    WebApplication tools = null!;
    public FakeGoogle Google { get; } = new();
    public FakeMail Mail { get; } = new();
    public string ToolsUrl { get; private set; } = "";
    /// <summary>Answers for PostHog, Umami and Plausible, by path.</summary>
    public Func<HttpRequest, JsonNode?, object?> Tools { get; set; } = (_, _) => null;
    public HttpClient Web { get; private set; } = null!;
    public string ProjectId { get; private set; } = "";

    protected override void ConfigureWebHost(IWebHostBuilder builder)
    {
        builder.UseSetting("ConnectionStrings:Db", $"{Server};Database={database}").UseSetting("DataForSeo:ApiKey", "sample").UseSetting("OpenRouter:ApiKey", "sample").UseSetting("Crawler:AllowPrivateHosts", "true")
            .UseSetting("Google:ClientId", "client").UseSetting("Google:ClientSecret", "secret").UseSetting("PublicUrl", "http://localhost").UseSetting("Smtp:Host", "127.0.0.1").UseSetting("Smtp:Port", Mail.Port.ToString()).UseSetting("Smtp:Tls", "false").UseSetting("Smtp:From", "seo@example.com").UseSetting("KeysFolder", Path.Combine(files, "keys"));
        builder.ConfigureServices(s => s.AddHttpClient("google").ConfigurePrimaryHttpMessageHandler(() => Google));
    }

    static async Task Sql(string sql)
    {
        await using var db = new NpgsqlConnection(Server + ";Database=postgres;Pooling=false");
        await db.OpenAsync();
        await using var command = new NpgsqlCommand(sql, db);
        await command.ExecuteNonQueryAsync();
    }

    public async Task InitializeAsync()
    {
        await Sql($"create database {database}");
        var host = WebApplication.CreateSlimBuilder();
        host.WebHost.UseUrls("http://127.0.0.1:0");
        tools = host.Build();
        tools.Map("/{**path}", async (HttpContext http) =>
        {
            if (http.Request.Headers.Authorization != "Bearer phx_goodkey12345") return Results.Unauthorized();
            var body = http.Request.HasJsonContentType() ? await http.Request.ReadFromJsonAsync<JsonNode>() : null;
            return Tools(http.Request, body) is { } answer ? Results.Json(answer) : Results.NotFound();
        });
        await tools.StartAsync();
        ToolsUrl = tools.Urls.First();

        Web = CreateClient(new() { AllowAutoRedirect = false });
        (await Web.PostAsJsonAsync("/api/auth/sign-up/email", new { email = "owner@example.com", password = "correct horse battery", name = "Owner" })).EnsureSuccessStatusCode();
        (await Web.PostAsJsonAsync("/api/auth/sign-in/email", new { email = "owner@example.com", password = "correct horse battery" })).EnsureSuccessStatusCode();
        ProjectId = (string)(await Call("projects/createProject", new { name = "Acme", domain = "acme.test" }))["id"]!;
    }

    async Task IAsyncLifetime.DisposeAsync()
    {
        await tools.StopAsync();
        await base.DisposeAsync();
        NpgsqlConnection.ClearAllPools();
        await Sql($"drop database {database} with (force)");
        Directory.Delete(files, true);
    }

    public async Task<(HttpStatusCode Status, JsonNode Body)> Try(string function, object? input = null)
    {
        var body = JsonNode.Parse(System.Text.Json.JsonSerializer.Serialize(input ?? new { }, System.Text.Json.JsonSerializerOptions.Web))!.AsObject();
        if (ProjectId != "" && !body.ContainsKey("projectId")) body["projectId"] = ProjectId;
        var response = await Web.PostAsJsonAsync("/api/rpc/" + function, body);
        var text = await response.Content.ReadAsStringAsync();
        return (response.StatusCode, text is "" or "null" ? new JsonObject() : JsonNode.Parse(text)!);
    }

    public async Task<JsonNode> Call(string function, object? input = null)
    {
        var (status, body) = await Try(function, input);
        Assert.True(status == HttpStatusCode.OK, $"{function}: {(int)status} {body.ToJsonString()}");
        return body;
    }

    /// <summary>Goes through the whole Google consent round trip.</summary>
    public async Task<string> ConnectGoogle(string product)
    {
        var url = (string)(await Call($"{product}/start{char.ToUpper(product[0])}{product[1..]}Link", new { callbackURL = "/back?x=1" }))["url"]!;
        var state = Microsoft.AspNetCore.WebUtilities.QueryHelpers.ParseQuery(new Uri(url).Query)["state"];
        var response = await Web.GetAsync($"/api/{product}/oauth/callback?code=good&state={state}");
        return response.Headers.Location!.ToString();
    }

    public T Get<T>() where T : notnull => Services.CreateScope().ServiceProvider.GetRequiredService<T>();
}

/// <summary>Google's answers, chosen by address.</summary>
public class FakeGoogle : HttpMessageHandler
{
    public Func<string, JsonNode?, object?>? Answer { get; set; }
    public List<string> Asked { get; } = [];
    /// <summary>What Google calls a consent the person gave.</summary>
    public bool Revoked { get; set; }
    /// <summary>What the next ID token says, when a test cares.</summary>
    public object? Claims { get; set; }
    protected override void Dispose(bool disposing) { }

    protected override async Task<HttpResponseMessage> SendAsync(HttpRequestMessage request, CancellationToken stop)
    {
        var url = request.RequestUri!.ToString();
        var text = request.Content is null ? "" : await request.Content.ReadAsStringAsync(stop);
        lock (Asked) Asked.Add(url);
        if (url.Contains("oauth2.googleapis.com/token"))
        {
            if (Revoked || text.Contains("connection-test")) return new(HttpStatusCode.BadRequest) { Content = JsonContent.Create(new { error = "invalid_grant" }) };
            var claims = Convert.ToBase64String(System.Text.Json.JsonSerializer.SerializeToUtf8Bytes(Claims ?? new { iss = "https://accounts.google.com", aud = "client", sub = "g-1", exp = DateTimeOffset.UtcNow.AddHours(1).ToUnixTimeSeconds() })).TrimEnd('=').Replace('+', '-').Replace('/', '_');
            return Json(new { access_token = "access", refresh_token = "refresh", expires_in = 3600, id_token = $"h.{claims}.s" });
        }
        if (url.Contains("/revoke")) return Json(new { });
        if (url.Contains("userinfo")) return Json(new { email = "person@example.com" });
        return Answer?.Invoke(url, text == "" ? null : JsonNode.Parse(text)) is { } answer ? answer as HttpResponseMessage ?? Json(answer) : new(HttpStatusCode.NotFound) { Content = new StringContent("{}") };
    }
    static HttpResponseMessage Json(object body) => new(HttpStatusCode.OK) { Content = JsonContent.Create(body) };
}

/// <summary>A mail server that keeps what it is given.</summary>
public class FakeMail
{
    readonly System.Net.Sockets.TcpListener listener = new(IPAddress.Loopback, 0);
    public List<string> Messages { get; } = [];
    public int Port => ((IPEndPoint)listener.LocalEndpoint).Port;
    public FakeMail() { listener.Start(); _ = Task.Run(async () => { while (true) _ = Serve(await listener.AcceptTcpClientAsync()); }); }

    async Task Serve(System.Net.Sockets.TcpClient client)
    {
        using var held = client;
        using var reader = new StreamReader(client.GetStream());
        await using var writer = new StreamWriter(client.GetStream()) { AutoFlush = true, NewLine = "\r\n" };
        await writer.WriteLineAsync("220 test");
        while (await reader.ReadLineAsync() is { } line)
        {
            if (line.StartsWith("DATA"))
            {
                await writer.WriteLineAsync("354 go on");
                var text = new System.Text.StringBuilder(line);
                while (await reader.ReadLineAsync() is { } part && part != ".") text.AppendLine(part);
                lock (Messages) Messages.Add(text.ToString());
            }
            await writer.WriteLineAsync(line.StartsWith("QUIT") ? "221 bye" : "250 ok");
            if (line.StartsWith("QUIT")) return;
        }
    }
}
