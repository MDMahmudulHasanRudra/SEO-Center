using System.Threading.RateLimiting;
using Hangfire;
using Hangfire.PostgreSql;
using Microsoft.AspNetCore.DataProtection;
using Microsoft.EntityFrameworkCore;
using Seo.Api.Auth;
using Seo.Api.Core;
using Seo.Api.Data;
using Seo.Api.Jobs;
using Seo.Api.Mcp;

var builder = WebApplication.CreateBuilder(args);
var connection = builder.Configuration.GetConnectionString("Db") ?? throw new InvalidOperationException("ConnectionStrings:Db is required");
// Npgsql otherwise tries Kerberos on every new connection, and on Alpine that crashes the whole app when several open at once.
var database = new Npgsql.NpgsqlConnectionStringBuilder(connection);
if (database.GssEncryptionMode != Npgsql.GssEncryptionMode.Require) database.GssEncryptionMode = Npgsql.GssEncryptionMode.Disable;
builder.Configuration["ConnectionStrings:Db"] = connection = database.ConnectionString;

// Values saved on the Integrations page win over .env and take effect at once.
var saved = new Seo.Api.Integrations.SavedConfiguration();
((IConfigurationBuilder)builder.Configuration).Add(saved);
builder.Services.AddSingleton(saved);
builder.Services.AddSingleton<Seo.Api.Integrations.SettingsStore>();
builder.Services.AddMarkedServices();
builder.Services.AddDbContext<SeoDb>(o => o.UseNpgsql(connection));
builder.Services.AddScoped<CallerService>();
builder.Services.AddRpc();
builder.Services.AddSeoMcp();
builder.Services.AddHttpClient();
// Bing takes its key in the address, so this client logs no requests.
builder.Services.AddHttpClient("bing", c => c.Timeout = TimeSpan.FromSeconds(30)).RemoveAllLoggers();
builder.Services.AddHttpClient("serpapi", c => c.Timeout = TimeSpan.FromSeconds(60)).RemoveAllLoggers();
builder.Services.AddMemoryCache();
builder.Services.AddSingleton<Cache>();
builder.Services.AddSingleton<Seo.Api.Providers.DataForSeo>();
builder.Services.AddScoped<Seo.Api.Providers.KeywordData>();
builder.Services.AddScoped<RankCheckJob>();
builder.Services.AddScoped<SiteAuditJob>();
builder.Services.AddScoped<AiVisibilityJob>();
builder.Services.AddSingleton<Seo.Api.Providers.AiCollector>();
builder.Services.AddScoped<PromptResearchJob>();
builder.Services.AddSingleton<Seo.Api.Providers.OpenRouter>();
builder.Services.AddSingleton<Seo.Api.Providers.SiteReader>();
builder.Services.AddScoped<Seo.Api.Providers.WebsiteResearch>();
// Each request has its own time limit; long answers can take minutes.
builder.Services.AddHttpClient("openrouter", c => c.Timeout = TimeSpan.FromMinutes(5))
    .ConfigurePrimaryHttpMessageHandler(services => services.GetRequiredService<Seo.Api.Crawl.PublicWeb>().ForTypedAddresses());
builder.Services.AddScoped<Notifier>();
builder.Services.AddSingleton<Mailer>();
builder.Services.AddScoped<WeeklyReport>();
builder.Services.AddScoped<ReadThrough>();
builder.Services.AddScoped<LocalRankJob>();
builder.Services.AddSingleton<Seo.Api.Providers.GoogleMaps>();
builder.Services.AddHttpClient("google-maps", c => c.Timeout = TimeSpan.FromSeconds(20));
builder.Services.AddScoped<SearchAlerts>();
builder.Services.AddScoped<Seo.Api.Crawl.ShopifySignature>();
builder.Services.AddScoped<Seo.Api.Features.Activation>();
builder.Services.AddScoped<Seo.Api.Providers.GoogleAuth>();
builder.Services.AddScoped<Seo.Api.Providers.SearchConsole>();
builder.Services.AddScoped<Seo.Api.Providers.Ga4>();
builder.Services.AddScoped<Seo.Api.Providers.Posthog>();
builder.Services.AddScoped<Seo.Api.Providers.Umami>();
builder.Services.AddScoped<Seo.Api.Providers.Plausible>();
builder.Services.AddHttpClient("google", c => c.Timeout = TimeSpan.FromSeconds(60));
builder.Services.AddScoped<Seo.Api.Autopilot.ISiteWriter>(s => s.GetRequiredService<Seo.Api.Autopilot.SiteWriter>());
builder.Services.AddHttpClient("github", c => c.Timeout = TimeSpan.FromSeconds(40));
builder.Services.AddSingleton<FileStore>();
builder.Services.AddSingleton<Secrets>();
builder.Services.AddSingleton<Seo.Api.Crawl.PublicWeb>();
builder.Services.AddSingleton<Seo.Api.Crawl.Renderer>();
// Keys that open stored credentials. Kept beside the app, not in the database; back this folder up.
builder.Services.AddDataProtection().SetApplicationName("seo").PersistKeysToFileSystem(new(Path.GetFullPath(builder.Configuration["KeysFolder"] ?? "keys", builder.Environment.ContentRootPath)));
builder.Services.AddHttpClient("dataforseo", c => c.Timeout = TimeSpan.FromSeconds(200))
    .ConfigurePrimaryHttpMessageHandler(() => new SocketsHttpHandler { AutomaticDecompression = System.Net.DecompressionMethods.All });
builder.Services.ConfigureHttpJsonOptions(o =>
{
    o.SerializerOptions.Encoder = Json.Options.Encoder;
    foreach (var converter in Json.Options.Converters) o.SerializerOptions.Converters.Add(converter);
});
builder.Services.AddRateLimiter(o =>
{
    o.RejectionStatusCode = 429;
    // Password guessing: ten tries a minute from one address.
    o.AddPolicy("credentials", http => RateLimitPartition.GetFixedWindowLimiter(http.Connection.RemoteIpAddress?.ToString() ?? "unknown",
        _ => new FixedWindowRateLimiterOptions { PermitLimit = 10, Window = TimeSpan.FromMinutes(1) }));
    o.AddPolicy("embeds", http => RateLimitPartition.GetFixedWindowLimiter(http.Request.RouteValues["token"]?.ToString() ?? "", _ => new FixedWindowRateLimiterOptions { PermitLimit = 120, Window = TimeSpan.FromMinutes(1) }));
});
builder.Services.AddHangfire(o => o
    .SetDataCompatibilityLevel(CompatibilityLevel.Version_180)
    .UseSimpleAssemblyNameTypeSerializer()
    .UseRecommendedSerializerSettings()
    // A job whose server died is handed out again after this long; a live one keeps renewing its claim.
    .UsePostgreSqlStorage(s => s.UseNpgsqlConnection(connection), new PostgreSqlStorageOptions
    {
        QueuePollInterval = TimeSpan.FromSeconds(1), UseSlidingInvisibilityTimeout = true,
        InvisibilityTimeout = TimeSpan.FromSeconds(builder.Configuration.GetValue("Jobs:LostAfterSeconds", 300)),
    })
    .UseFilter(new AutomaticRetryAttribute { Attempts = 3 })
    .UseFilter(new Seo.Api.Jobs.JobGuard(connection)));
builder.Services.AddHangfireServer();

builder.AddWebSecurity();

var app = builder.Build();
await SchemaInstaller.Install(app.Services, connection);
await app.Services.GetRequiredService<Seo.Api.Integrations.SettingsStore>().Load();

if (args is ["reset-password", var email, var password])
{
    using var scope = app.Services.CreateScope();
    await AuthEndpoints.ResetPassword(scope.ServiceProvider.GetRequiredService<SeoDb>(), email, password);
    Console.WriteLine("Password changed. Every session of that account was signed out.");
    return;
}

WebSecurity.CheckSetup(app.Configuration);
RecurringJobs.Register(app.Services);

app.UseProxyAndHeaders();
app.UseMiddleware<ErrorMiddleware>();
app.UseRequestChecks();
app.UseRateLimiter();
app.UseDefaultFiles();
app.UseStaticFiles();
app.MapGet("/api/health", () => new { status = "ok" });
app.MapAuth();
app.MapChithii();
app.MapRpc();
Seo.Api.Features.GoogleConnections.Map(app);
Seo.Api.Integrations.IntegrationsPage.Map(app);
Seo.Api.Features.AiVisibilityResults.Map(app);
Seo.Api.Features.LocalSeo.Map(app);
Seo.Api.Features.ReportPages.Map(app);
Seo.Api.Features.Embeds.Map(app);
Seo.Api.Features.AgentSkills.Map(app);
Seo.Api.Autopilot.Unsubscribe.Map(app);
Seo.Api.Autopilot.PublicForms.Map(app);
Seo.Api.Autopilot.WebsiteReturn.Map(app);
Seo.Api.Autopilot.ChithiiHooks.Map(app);
app.UseSeoMcp();
app.Map("/api/{**rest}", IResult () => throw AppError.NotFound());
app.MapFallbackToFile("index.html");
app.Run();

public partial class Program;
