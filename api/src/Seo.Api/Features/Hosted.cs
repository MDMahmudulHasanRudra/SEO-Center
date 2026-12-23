using Microsoft.EntityFrameworkCore;
using Seo.Api.Core;
using Seo.Api.Auth;
using Seo.Api.Data;

namespace Seo.Api.Features;

/// <summary>
/// Functions that belong to a paid, hosted service. This install has nobody to bill, so the payment ones say so;
/// the usage one reports what the data providers really charged.
/// </summary>
public class Hosted(SeoDb db)
{
    const int UsageDays = 30;

    static AppError NoBilling() => new("NOT_FOUND", "This install has no plans or payments. Data providers bill their own accounts directly.");

    public record UsageInput(string Timezone);
    record Spend(DateTime Day, string Provider, string Operation, string? ProjectId, double Usd);
    public record Bar(long Date, double Usd);
    public record Share(string Label, double Usd);
    public record Usage(List<Bar> Days, List<Share> Features, List<Share> Projects);

    [Rpc("billing/getBillingAccount", Scope.User)]
    public object Account() => new
    {
        PlanStatus = "paid", PaidPlanId = (string?)null, PaidPlanName = (string?)null, MonthlyCreditsUsd = 0, MonthlyRemainingUsd = 0,
        TopUpRemainingUsd = 0, HasManagedAccess = true, IsPastDue = false, MonthlyRefillsAt = (long?)null, InvoiceEmailsEnabled = false,
        AutoReload = (object?)null, AutoReloadPrimesOnEnable = false,
    };

    [Rpc("billing/getBillingUsage", Scope.User)]
    public async Task<Usage> GetUsage(Ctx ctx, UsageInput input)
    {
        // Spend is listed by project name, so people limited to some projects cannot see it.
        ctx.Require(Permissions.AllProjects);
        if (!TimeZoneInfo.TryFindSystemTimeZoneById(input.Timezone, out var zone)) throw AppError.Invalid("Unknown time zone");
        var today = TimeZoneInfo.ConvertTimeFromUtc(DateTime.UtcNow, zone).Date;
        DateTime Start(DateTime day) => new DateTimeOffset(day, zone.GetUtcOffset(day)).UtcDateTime;
        var from = Start(today.AddDays(-UsageDays));
        var rows = await db.Database.SqlQuery<Spend>($"""
            select date_trunc('hour', created_at) as "Day", provider as "Provider", operation as "Operation", project_id as "ProjectId", sum(usd)::float8 as "Usd"
            from provider_costs where organization_id = {ctx.OrganizationId} and created_at >= {from} group by 1, 2, 3, 4
            """).ToListAsync();
        var names = await db.Projects.AsNoTracking().Where(p => p.OrganizationId == ctx.OrganizationId)
            .ToDictionaryAsync(p => p.Id, p => p.ArchivedAt is null ? p.Name : $"{p.Name} (archived)");
        var byDay = rows.ToLookup(r => TimeZoneInfo.ConvertTimeFromUtc(DateTime.SpecifyKind(r.Day, DateTimeKind.Utc), zone).Date, r => r.Usd);
        static List<Share> Shares(IEnumerable<IGrouping<string, Spend>> groups) =>
            groups.Select(g => new Share(g.Key, g.Sum(r => r.Usd))).Where(s => s.Usd > 0).OrderByDescending(s => s.Usd).ToList();
        return new(
            Enumerable.Range(0, UsageDays + 1).Select(i => today.AddDays(i - UsageDays))
                .Select(day => new Bar(new DateTimeOffset(Start(day)).ToUnixTimeMilliseconds(), byDay[day].Sum())).ToList(),
            Shares(rows.GroupBy(r => Feature(r.Provider, r.Operation))),
            Shares(rows.GroupBy(r => r.ProjectId is null ? "Workspace" : names.GetValueOrDefault(r.ProjectId, "Other"))));
    }

    static string Feature(string provider, string path) => provider switch
    {
        "openrouter" => "AI model",
        "context.dev" => "Web page reading",
        _ when path.Contains("/backlinks/") => "Backlinks",
        _ when path.Contains("/ai_optimization/") => "AI visibility",
        _ when path.Contains("/business_data/") || path.Contains("/maps/") || path.Contains("local_finder") => "Local SEO",
        _ when path.Contains("/on_page/") => "Site audit",
        _ when path.Contains("/serp/") => "Google results and rank checks",
        _ when path.Contains("/dataforseo_labs/") || path.Contains("/keywords_data/") => "Keywords and domains",
        _ => "Other",
    };

    [Rpc("billing/listBillingInvoices", Scope.User)] public object Invoices() => new { Invoices = Array.Empty<object>(), HasMore = false };
    [Rpc("billing/createPlanCheckout", Scope.User)] public object PlanCheckout() => throw NoBilling();
    [Rpc("billing/createTopUpCheckout", Scope.User)] public object TopUpCheckout() => throw NoBilling();
    [Rpc("billing/createBillingPortalSession", Scope.User)] public object Portal() => throw NoBilling();
    [Rpc("billing/previewPlanUpgrade", Scope.User)] public object PreviewUpgrade() => throw NoBilling();
    [Rpc("billing/upgradePlan", Scope.User)] public object Upgrade() => throw NoBilling();
    [Rpc("billing/setAutoReload", Scope.User)] public object AutoReload() => throw NoBilling();
    [Rpc("billing/setInvoiceEmails", Scope.User)] public object InvoiceEmails() => throw NoBilling();
    [Rpc("billing/reportCheckoutStart", Scope.User)] public object? CheckoutStart() => null;

    // As in the original, whoever runs the server owns its accounts: an admin removes people from the team page.
    [Rpc("account-deletion/getAccountDeletionStatus", Scope.User)] public object DeletionStatus() => throw AppError.NotFound();
    [Rpc("account-deletion/requestAccountDeletion", Scope.User)] public object RequestDeletion() => throw AppError.NotFound();

    // Sign-in through outside gateways, which this install does not use.
    [Rpc("everyApp/getEveryAppAccount", Scope.User)] public object? Gateway() => null;
    [Rpc("stripe-projects/getStripeProjectsLoginAccount", Scope.Public)] public object? StripeLogin() => null;
}
