using Microsoft.EntityFrameworkCore;
using Microsoft.Extensions.Caching.Memory;
using Seo.Api.Core;
using Seo.Api.Auth;
using Seo.Api.Data;
using Seo.Api.Providers;

namespace Seo.Api.Features;

/// <summary>
/// Functions that belong to a paid, hosted service. This install has nobody to bill, so the payment ones say so;
/// the usage one reports what the data providers really charged.
/// </summary>
public class Hosted(SeoDb db, CallerService caller, GoogleAuth google, Secrets secrets, FileStore files, IMemoryCache memory, Integrations.SettingsStore store)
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

    public record Blocker(string OrganizationName, int OtherMemberCount);
    public record DeletionState(List<Blocker> Blockers, List<string> WorkspacesDeleted, bool HasPassword, bool SignedInRecently, string Email);
    public record DeletionInput(string? ConfirmEmail, string? Password);
    public record Deletion(bool Ok, string Message);
    record Workspace(string Id, string Name, bool Mine, int Others, string? Heir);

    [Rpc("account-deletion/getAccountDeletionStatus", Scope.User)]
    public async Task<DeletionState> DeletionStatus(Ctx ctx, HttpContext http)
    {
        var session = await caller.CurrentSession(http) ?? throw new AppError("UNAUTHENTICATED");
        var workspaces = await Workspaces(ctx.UserId);
        return new(Blockers(workspaces), workspaces.Where(w => w.Others == 0).Select(w => w.Name).ToList(),
            await AuthEndpoints.PasswordAccount(db, ctx.UserId) is not null, AuthEndpoints.SignedInRecently(session), session.User.Email);
    }

    static List<Blocker> Blockers(List<Workspace> all) => all.Where(w => w.Mine && w.Heir is null && w.Others > 0).Select(w => new Blocker(w.Name, w.Others)).ToList();

    async Task<List<Workspace>> Workspaces(string userId)
    {
        var mine = await db.Members.AsNoTracking().Include(m => m.Organization).Where(m => m.UserId == userId).ToListAsync();
        var ids = mine.Select(m => m.OrganizationId).ToList();
        var others = await db.Members.AsNoTracking().Where(m => ids.Contains(m.OrganizationId) && m.UserId != userId).ToListAsync();
        return mine.Select(m =>
        {
            var rest = others.Where(o => o.OrganizationId == m.OrganizationId).ToList();
            return new Workspace(m.OrganizationId, m.Organization.Name, Permissions.Can(m.Role, Permissions.ManageBilling), rest.Count,
                rest.FirstOrDefault(o => Permissions.Can(o.Role, Permissions.ManageBilling))?.UserId
                ?? (Permissions.Can(m.Role, Permissions.ManageBilling) ? null : rest.FirstOrDefault()?.UserId));
        }).ToList();
    }

    /// <summary>Removes the person at once. Workspaces others belong to stay whole; ones with nobody else go with them.</summary>
    [Rpc("account-deletion/requestAccountDeletion", Scope.User)]
    public async Task<Deletion> RequestDeletion(Ctx ctx, DeletionInput input, HttpContext http)
    {
        var session = await caller.CurrentSession(http) ?? throw new AppError("UNAUTHENTICATED");
        var user = session.User;
        if (!string.Equals(input.ConfirmEmail?.Trim(), user.Email, StringComparison.OrdinalIgnoreCase))
            return new(false, "Type your own email address to confirm.");
        if (await AuthEndpoints.PasswordAccount(db, user.Id) is { } account)
        {
            // A stolen session must not be able to guess the password here.
            var tries = memory.GetOrCreate(("delete-tries", user.Id), e => { e.AbsoluteExpirationRelativeToNow = TimeSpan.FromMinutes(5); return new int[1]; })!;
            if (Interlocked.Increment(ref tries[0]) > 5) return new(false, "Too many tries. Wait five minutes and try again.");
            if (!AuthEndpoints.PasswordMatches(user, account, input.Password)) return new(false, "The password is not right.");
        }
        else if (!AuthEndpoints.SignedInRecently(session))
            return new(false, "For your security, sign out, sign in with Google again, then delete your account.");

        var grants = await db.Accounts.AsNoTracking().Where(a => a.UserId == user.Id && a.ProviderId.StartsWith("google-")).ToListAsync();
        await using var tx = await db.Database.BeginTransactionAsync();
        // Locks everyone in these workspaces, so two owners can't both leave at once.
        await db.Database.ExecuteSqlAsync($"select 1 from member where organization_id in (select organization_id from member where user_id = {user.Id}) for update");
        var workspaces = await Workspaces(user.Id);
        if (Blockers(workspaces) is [var first, ..])
            return new(false, $"You are the only owner of \"{first.OrganizationName}\". Make someone else the owner, or remove the other people, then try again.");

        // Its keys and the sign-in of every other team hang on this one, and nobody could run the server any more.
        if (workspaces.FirstOrDefault(w => w.Others == 0 && store.RunsServer(w.Id)) is { } server && await db.Organizations.AnyAsync(o => o.Id != server.Id))
            return new(false, $"\"{server.Name}\" runs this server for other teams. Make someone else its owner first, then try again.");

        foreach (var w in workspaces.Where(w => w.Others > 0))
        {
            // These would be deleted with the person, but they belong to the workspace.
            await db.Database.ExecuteSqlAsync($"update project_embeds set created_by_user_id = {w.Heir} where created_by_user_id = {user.Id} and project_id in (select id from projects where organization_id = {w.Id})");
            await db.Database.ExecuteSqlAsync($"update invitation set inviter_id = {w.Heir} where inviter_id = {user.Id} and organization_id = {w.Id}");
        }
        var alone = workspaces.Where(w => w.Others == 0).Select(w => w.Id).ToList();
        var projects = await db.Projects.Where(p => alone.Contains(p.OrganizationId)).Select(p => p.Id).ToListAsync();
        await db.Organizations.Where(o => alone.Contains(o.Id)).ExecuteDeleteAsync();
        await db.GscConnections.Where(c => c.ConnectedByUserId == user.Id).ExecuteDeleteAsync();
        await db.Ga4Connections.Where(c => c.ConnectedByUserId == user.Id).ExecuteDeleteAsync();
        await db.AnalyticsKeyConnections.Where(c => c.ConnectedByUserId == user.Id).ExecuteDeleteAsync();
        await db.Apikeys.Where(k => k.ReferenceId == user.Id).ExecuteDeleteAsync();
        await db.Verifications.Where(v => v.Value == user.Id).ExecuteDeleteAsync();
        await db.Invitations.Where(i => i.Email.ToLower() == user.Email).ExecuteDeleteAsync();
        await db.Database.ExecuteSqlAsync($"delete from app_addresses where user_id = {user.Id}");
        // Sessions, sign-ins, memberships, chats and AI connections go with the row.
        await db.Users.Where(u => u.Id == user.Id).ExecuteDeleteAsync();
        await tx.CommitAsync();
        // Files are kept by name, not by a link to the project, so they do not go with it.
        foreach (var id in projects)
        {
            await files.DeletePrefix($"site-audit/{id}/");
            await files.DeletePrefix($"{AiVisibilityResults.ExportPrefix}{id}/");
        }
        foreach (var grant in grants) await google.RevokeIfLast(grant.AccountId, secrets.Open(grant.RefreshToken) ?? secrets.Open(grant.AccessToken));
        http.Response.Cookies.Delete(CallerService.Cookie);
        return new(true, "Your account was deleted.");
    }

    // Sign-in through outside gateways, which this install does not use.
    [Rpc("everyApp/getEveryAppAccount", Scope.User)] public object? Gateway() => null;
    [Rpc("stripe-projects/getStripeProjectsLoginAccount", Scope.Public)] public object? StripeLogin() => null;
}
