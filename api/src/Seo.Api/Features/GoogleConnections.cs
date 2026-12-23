using System.ComponentModel.DataAnnotations;
using Microsoft.EntityFrameworkCore;
using Seo.Api.Auth;
using Seo.Api.Core;
using Seo.Api.Data;
using Seo.Api.Providers;

namespace Seo.Api.Features;

/// <summary>Connecting a project to Search Console and Google Analytics.</summary>
public class GoogleConnections(SeoDb db, GoogleAuth google, SearchConsole console, Ga4 ga4, Cache cache)
{
    public record StartInput([Required] string CallbackURL);
    public record SiteInput([Required] string AccountId, [Required] string SiteUrl);
    public record PropertyInput([Required] string AccountId, [Required, RegularExpression(@"^properties/\d+$")] string PropertyId);
    public record AccountInput([Required, AllowedValues("gsc", "ga4")] string Provider, [Required] string AccountId, bool Confirmed = false);

    /// <summary>Dashboard figures from Search Console are kept a while; a changed connection makes them wrong.</summary>
    public static string DashboardKey(string projectId) => "dashboard:gsc:" + projectId;

    async Task<bool> HasGrant(GoogleProduct product, string userId) => (await google.AccountIds(product, userId)).Count > 0;

    [Rpc("gsc/getGscGrantStatus", Scope.User)]
    public async Task<object> SearchGrant(Ctx ctx) => new { connected = await HasGrant(GoogleProduct.SearchConsole, ctx.UserId) };

    [Rpc("gsc/startGscLink", Scope.User)]
    public async Task<object> StartSearch(Ctx ctx, StartInput input, HttpContext http) => new { url = await google.StartUrl(GoogleProduct.SearchConsole, ctx, http, input.CallbackURL) };
    [Rpc("ga4/startGa4Link", Scope.User)]
    public async Task<object> StartAnalytics(Ctx ctx, StartInput input, HttpContext http) => new { url = await google.StartUrl(GoogleProduct.Analytics, ctx, http, input.CallbackURL) };

    [Rpc("gsc/getGscConnection")]
    public async Task<object> SearchConnection(Ctx ctx)
    {
        var c = await console.Connection(ctx.ProjectId);
        return new
        {
            connected = c is not null, canManage = Permissions.Can(ctx.Role, Permissions.ManageIntegrations), currentUserHasGrant = await HasGrant(GoogleProduct.SearchConsole, ctx.UserId), googleOAuthConfigured = google.Configured,
            siteUrl = c?.SiteUrl, platform = c?.Platform, platformHandle = c?.PlatformHandle, connectedByEmail = c?.ConnectedAccountEmail, connectedAt = c?.CreatedAt,
        };
    }

    [Rpc("gsc/listGscSites")]
    public async Task<object> Sites(Ctx ctx)
    {
        var connection = await console.Connection(ctx.ProjectId);
        var accounts = new List<object>();
        foreach (var id in await google.AccountIds(GoogleProduct.SearchConsole, ctx.UserId))
        {
            var (email, sites, code) = ((string?)null, new List<SearchSite>(), (string?)null);
            try
            {
                var token = await console.Token(ctx.UserId, id);
                sites = await console.Sites(token);
                email = await google.Email(token);
            }
            catch (AppError e) { code = e.Code; }
            accounts.Add(new
            {
                accountId = id, email, requiresReconnect = code == "gsc_reconnect_required", propertiesUnavailable = code is not null and not "gsc_reconnect_required", apiDisabled = code == "gsc_api_disabled",
                sites = sites.Select(s => new { s.SiteUrl, s.PermissionLevel, s.PlatformProperty, selectable = s.PermissionLevel != "siteUnverifiedUser", isSelected = connection?.SiteUrl == s.SiteUrl && connection.GscAccountId == id }),
            });
        }
        return new { accounts };
    }

    static AppError NotYours => new("NOT_FOUND", "That Google account isn't connected to your account.");

    [Rpc("gsc/setGscSite")]
    public async Task<object> SetSite(Ctx ctx, SiteInput input)
    {
        ctx.Require(Permissions.ManageIntegrations);
        if (!(await google.AccountIds(GoogleProduct.SearchConsole, ctx.UserId)).Contains(input.AccountId)) throw NotYours;
        var token = await console.Token(ctx.UserId, input.AccountId);
        var site = (await console.Sites(token)).FirstOrDefault(s => s.SiteUrl == input.SiteUrl) ?? throw new AppError("NOT_FOUND", "That Search Console property isn't available on your connected Google account.");
        if (site.PermissionLevel == "siteUnverifiedUser") throw new AppError("FORBIDDEN", "You don't have verified access to that Search Console property.");
        var email = await google.Email(token);
        // A new property gets a new row, so notices about the old one don't carry over.
        await db.GscConnections.Where(c => c.ProjectId == ctx.ProjectId && c.SiteUrl != input.SiteUrl).ExecuteDeleteAsync();
        var c = await db.GscConnections.FirstOrDefaultAsync(c => c.ProjectId == ctx.ProjectId);
        if (c is null) db.Add(c = new() { Id = Guid.NewGuid().ToString(), ProjectId = ctx.ProjectId, CreatedAt = Clock.NowIso() });
        (c.OrganizationId, c.SiteUrl, c.Platform, c.PlatformHandle, c.ConnectedByUserId, c.GscAccountId, c.ConnectedAccountEmail, c.UpdatedAt) =
            (ctx.OrganizationId, input.SiteUrl, site.PlatformProperty?.Platform, site.PlatformProperty?.Handle, ctx.UserId, input.AccountId, email, Clock.NowIso());
        await db.SaveChangesAsync();
        await cache.Remove(DashboardKey(ctx.ProjectId));
        return new { connected = true, c.SiteUrl, c.Platform, c.PlatformHandle, connectedByEmail = email, connectedAt = c.CreatedAt };
    }

    [Rpc("gsc/disconnectGsc")]
    public async Task<object> DisconnectSearch(Ctx ctx)
    {
        ctx.Require(Permissions.ManageIntegrations);
        await db.GscConnections.Where(c => c.ProjectId == ctx.ProjectId).ExecuteDeleteAsync();
        await cache.Remove(DashboardKey(ctx.ProjectId));
        return new { connected = false };
    }

    [Rpc("ga4/getGa4Connection")]
    public async Task<object> AnalyticsConnection(Ctx ctx)
    {
        var c = await ga4.Find(ctx.ProjectId);
        return new
        {
            connected = c is not null, canManage = Permissions.Can(ctx.Role, Permissions.ManageIntegrations), currentUserHasGrant = await HasGrant(GoogleProduct.Analytics, ctx.UserId), googleOAuthConfigured = google.Configured,
            propertyId = c?.PropertyId, propertyDisplayName = c?.PropertyDisplayName, propertyTimeZone = c?.PropertyTimeZone, propertyCurrencyCode = c?.PropertyCurrencyCode, connectedByEmail = c?.ConnectedAccountEmail, connectedAt = c?.CreatedAt,
        };
    }

    [Rpc("ga4/listGa4Properties")]
    public async Task<object> Properties(Ctx ctx)
    {
        var connection = await ga4.Find(ctx.ProjectId);
        var accounts = new List<object>();
        foreach (var id in await google.AccountIds(GoogleProduct.Analytics, ctx.UserId))
        {
            var (email, properties, code) = ((string?)null, new List<Ga4.PropertySummary>(), (string?)null);
            try
            {
                var token = await ga4.Token(ctx.UserId, id);
                properties = await ga4.Properties(token);
                email = await google.Email(token);
            }
            catch (AppError e) { code = e.Code; }
            accounts.Add(new
            {
                accountId = id, email, requiresReconnect = code == "ga4_reconnect_required", propertiesUnavailable = code is not null and not "ga4_reconnect_required",
                properties = properties.Select(p => new { p.PropertyId, p.DisplayName, p.AccountDisplayName, isSelected = connection?.PropertyId == p.PropertyId && connection.Ga4AccountId == id }),
            });
        }
        return new { accounts };
    }

    [Rpc("ga4/setGa4Property")]
    public async Task<object> SetProperty(Ctx ctx, PropertyInput input)
    {
        ctx.Require(Permissions.ManageIntegrations);
        if (!(await google.AccountIds(GoogleProduct.Analytics, ctx.UserId)).Contains(input.AccountId)) throw NotYours;
        var token = await ga4.Token(ctx.UserId, input.AccountId);
        if ((await ga4.Properties(token)).All(p => p.PropertyId != input.PropertyId)) throw new AppError("NOT_FOUND", "That Google Analytics property isn't available on your connected Google account.");
        var property = await ga4.Property(token, input.PropertyId);
        var email = await google.Email(token);
        var c = await db.Ga4Connections.FirstOrDefaultAsync(c => c.ProjectId == ctx.ProjectId);
        if (c is null) db.Add(c = new() { Id = Guid.NewGuid().ToString(), ProjectId = ctx.ProjectId, CreatedAt = Clock.NowIso() });
        (c.OrganizationId, c.PropertyId, c.PropertyDisplayName, c.PropertyTimeZone, c.PropertyCurrencyCode, c.ConnectedByUserId, c.Ga4AccountId, c.ConnectedAccountEmail, c.UpdatedAt) =
            (ctx.OrganizationId, property.Name, property.DisplayName, property.TimeZone, property.CurrencyCode, ctx.UserId, input.AccountId, email, Clock.NowIso());
        await db.SaveChangesAsync();
        await db.Projects.Where(p => p.Id == ctx.ProjectId).ExecuteUpdateAsync(s => s.SetProperty(p => p.AnalyticsProvider, Ga4.Id));
        return new { connected = true, c.PropertyId, c.PropertyDisplayName, c.PropertyTimeZone, c.PropertyCurrencyCode, connectedByEmail = email, connectedAt = c.CreatedAt };
    }

    [Rpc("ga4/disconnectGa4")]
    public async Task<object> DisconnectAnalytics(Ctx ctx)
    {
        ctx.Require(Permissions.ManageIntegrations);
        await db.Ga4Connections.Where(c => c.ProjectId == ctx.ProjectId).ExecuteDeleteAsync();
        return new { connected = false };
    }

    IQueryable<string> SearchProjects(Ctx ctx, string account) => db.GscConnections.Where(c => c.ConnectedByUserId == ctx.UserId && (c.GscAccountId == account || c.GscAccountId == null)).Select(c => c.ProjectId);

    [Rpc("googleAccounts/getGoogleAccountRemovalImpact", Scope.User)]
    public async Task<object> RemovalImpact(Ctx ctx, AccountInput input) => new
    {
        projectCount = input.Provider == "gsc" ? await SearchProjects(ctx, input.AccountId).CountAsync() : await db.Ga4Connections.CountAsync(c => c.ConnectedByUserId == ctx.UserId && c.Ga4AccountId == input.AccountId),
    };

    [Rpc("googleAccounts/removeGoogleAccount", Scope.User)]
    public async Task<object> Remove(Ctx ctx, AccountInput input)
    {
        if (!input.Confirmed) throw AppError.Invalid("Confirm the removal first.");
        var product = GoogleProduct.Of(input.Provider);
        string? token = null;
        try { token = await google.AccessToken(product, ctx.UserId, input.AccountId); }
        catch (Exception e) when (e is GoogleTokenException or AppError or HttpRequestException or TaskCanceledException) { } // Already dead: nothing to revoke.
        var projects = input.Provider == "gsc" ? await SearchProjects(ctx, input.AccountId).ToListAsync() : [];
        await using (var tx = await db.Database.BeginTransactionAsync())
        {
            if (input.Provider == "gsc") await db.GscConnections.Where(c => projects.Contains(c.ProjectId)).ExecuteDeleteAsync();
            else await db.Ga4Connections.Where(c => c.ConnectedByUserId == ctx.UserId && c.Ga4AccountId == input.AccountId).ExecuteDeleteAsync();
            await db.Accounts.Where(a => a.UserId == ctx.UserId && a.ProviderId == product.ProviderId && a.AccountId == input.AccountId).ExecuteDeleteAsync();
            await tx.CommitAsync();
        }
        foreach (var project in projects) await cache.Remove(DashboardKey(project));
        await google.RevokeIfLast(input.AccountId, token);
        return new { removed = true };
    }

    /// <summary>The addresses Google returns people to.</summary>
    public static void Map(WebApplication app)
    {
        foreach (var product in new[] { GoogleProduct.SearchConsole, GoogleProduct.Analytics })
            app.MapGet(product.CallbackPath, async (HttpContext http, CallerService caller, GoogleAuth google) => Results.LocalRedirect(await google.Finish(product, (await caller.CurrentSession(http))?.UserId, http)));
    }
}
