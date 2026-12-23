using System.ComponentModel.DataAnnotations;
using System.Text.Json;
using Microsoft.EntityFrameworkCore;
using Microsoft.Extensions.Caching.Memory;
using Seo.Api.Core;
using Seo.Api.Data;
using Seo.Api.Data.Entities;

namespace Seo.Api.Features;

/// <summary>Personal settings and onboarding answers.</summary>
public class Settings(SeoDb db, IConfiguration config, IHttpClientFactory http, IMemoryCache cache, ILogger<Settings> log)
{
    public record CurrencyInput([Required, AllowedValues("usd", "eur", "gbp")] string Currency);
    public record UnitInput([Required, AllowedValues("km", "mi")] string Unit);
    public record OptInInput(bool OptIn);
    public record AnswersInput(string[]? InterestedFeatures, string? WorkFor, string? ClientWebsiteCount, string? FoundVia, bool? Completed);

    [Rpc("config/getSeoApiKeyStatus", Scope.User)]
    public object ApiKeyStatus() => new { Configured = Providers.DataForSeo.KeyFrom(k => config[k]) is not null };

    [Rpc("currency/getCurrency", Scope.User)]
    public async Task<object> GetCurrency(Ctx ctx)
    {
        var currency = await db.Users.Where(u => u.Id == ctx.UserId).Select(u => u.Currency).FirstOrDefaultAsync() ?? "usd";
        if (currency == "usd") return new { Currency = currency, PerUsd = 1d };
        try
        {
            var rates = await cache.GetOrCreateAsync("exchange-rates", async entry =>
            {
                entry.AbsoluteExpirationRelativeToNow = TimeSpan.FromHours(24);
                var answer = await http.CreateClient().GetFromJsonAsync<JsonElement>("https://api.frankfurter.dev/v1/latest?base=USD&symbols=EUR,GBP");
                return answer.GetProperty("rates").Deserialize<Dictionary<string, double>>()!;
            });
            return new { Currency = currency, PerUsd = rates![currency.ToUpperInvariant()] };
        }
        catch (Exception e)
        {
            // Costs are stored in dollars, so dollars are always correct.
            log.LogWarning(e, "Exchange rate lookup failed; showing US dollars");
            return new { Currency = "usd", PerUsd = 1d };
        }
    }

    [Rpc("currency/setCurrency", Scope.User)]
    public Task SetCurrency(Ctx ctx, CurrencyInput input) => Me(ctx).ExecuteUpdateAsync(s => s.SetProperty(u => u.Currency, input.Currency));

    [Rpc("distance-unit/getDistanceUnit", Scope.User)]
    public async Task<string> GetUnit(Ctx ctx) => await Me(ctx).Select(u => u.DistanceUnit).FirstOrDefaultAsync() ?? "km";

    [Rpc("distance-unit/setDistanceUnit", Scope.User)]
    public Task SetUnit(Ctx ctx, UnitInput input) => Me(ctx).ExecuteUpdateAsync(s => s.SetProperty(u => u.DistanceUnit, input.Unit));

    [Rpc("terms/acceptTermsUpdate", Scope.User)]
    public Task AcceptTerms(Ctx ctx) => Me(ctx).ExecuteUpdateAsync(s => s
        .SetProperty(u => u.TermsAcceptedVersion, "2026-11").SetProperty(u => u.TermsAcceptedAt, Clock.Now()));

    [Rpc("product-updates/setProductUpdatesOptIn", Scope.User)]
    public Task SetOptIn(Ctx ctx, OptInInput input) => Me(ctx).ExecuteUpdateAsync(s => s
        .SetProperty(u => u.ProductUpdatesOptIn, input.OptIn).SetProperty(u => u.ProductUpdatesChangedAt, Clock.Now()));

    IQueryable<User> Me(Ctx ctx) => db.Users.Where(u => u.Id == ctx.UserId);

    [Rpc("onboarding/getOnboardingAnswers", Scope.User)]
    public async Task<object> GetAnswers(Ctx ctx)
    {
        var a = await db.UserOnboardingAnswers.AsNoTracking().FirstOrDefaultAsync(x => x.UserId == ctx.UserId);
        var created = await Me(ctx).Select(u => u.CreatedAt).SingleAsync();
        return new
        {
            a?.CompletedAt, a?.GscNudgeDismissedAt, a?.SidebarNoticeDismissedAt, UserCreatedAt = Clock.Iso(created),
            Answers = new { InterestedFeatures = Json.Read<string[]>(a?.InterestedFeatures) ?? [], a?.WorkFor, a?.ClientWebsiteCount, a?.FoundVia },
        };
    }

    [Rpc("onboarding/saveOnboardingAnswers", Scope.User)]
    public async Task<object> SaveAnswers(Ctx ctx, AnswersInput input)
    {
        var row = await Answers(ctx);
        if (input.InterestedFeatures is { } features) row.InterestedFeatures = Json.Write(features);
        row.WorkFor = input.WorkFor ?? row.WorkFor;
        row.ClientWebsiteCount = input.ClientWebsiteCount ?? row.ClientWebsiteCount;
        row.FoundVia = input.FoundVia ?? row.FoundVia;
        if (input.Completed == true) { row.CompletedAt ??= row.UpdatedAt; row.GscNudgeDismissedAt = row.UpdatedAt; }
        await db.SaveChangesAsync();
        return new { Ok = true };
    }

    [Rpc("onboarding/dismissGscNudge", Scope.User)]
    public async Task<object> DismissGscNudge(Ctx ctx)
    {
        var row = await Answers(ctx);
        row.GscNudgeDismissedAt = row.UpdatedAt;
        await db.SaveChangesAsync();
        return new { Ok = true };
    }

    [Rpc("onboarding/dismissSidebarNotice", Scope.User)]
    public async Task<string> DismissSidebarNotice(Ctx ctx)
    {
        var row = await Answers(ctx);
        row.SidebarNoticeDismissedAt = row.UpdatedAt;
        await db.SaveChangesAsync();
        return row.UpdatedAt;
    }

    async Task<UserOnboardingAnswer> Answers(Ctx ctx)
    {
        var row = await db.UserOnboardingAnswers.FindAsync(ctx.UserId);
        if (row is null) db.Add(row = new() { UserId = ctx.UserId, OrganizationId = ctx.OrganizationId, InterestedFeatures = "[]" });
        row.UpdatedAt = Clock.NowIso();
        return row;
    }

    // Only the Cloudflare edition ever had per-user workspaces to fold together.
    [Rpc("workspace/getWorkspaceMergeStatus", Scope.User)]
    public object MergeStatus() => new { LegacyWorkspaceCount = 0 };
    [Rpc("workspace/mergeLegacyWorkspaces", Scope.User)]
    public object Merge() => new { MergedWorkspaceCount = 0 };
}
