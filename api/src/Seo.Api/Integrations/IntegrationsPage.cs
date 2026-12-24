using System.ComponentModel.DataAnnotations;
using System.Text.RegularExpressions;
using Microsoft.EntityFrameworkCore;
using Seo.Api.Auth;
using Seo.Api.Core;
using Seo.Api.Data;

namespace Seo.Api.Integrations;

/// <summary>The Integrations page: what can be connected, what is, and whether it still works.</summary>
public partial class IntegrationsPage(SeoDb db, IConfiguration config, SettingsStore store, IServiceProvider services, ILogger<IntegrationsPage> log)
{
    static readonly Type[] Known = typeof(IIntegration).Assembly.GetTypes().Where(t => t.IsClass && !t.IsAbstract && t.IsAssignableTo(typeof(IIntegration))).ToArray();
    static readonly TimeSpan TestTime = TimeSpan.FromSeconds(25);

    public record IdInput([Required] string Id);
    /// <param name="Values">Typed values by field key. Leave a field out to keep what is saved.</param>
    /// <param name="Anyway">Save although the test failed, for instance while the service is down.</param>
    public record SaveInput([Required] string Id, [Required] Dictionary<string, string?> Values, bool Anyway = false);

    IEnumerable<IIntegration> All => Known.Select(t => (IIntegration)ActivatorUtilities.CreateInstance(services, t)).OrderBy(i => i.Info.Order);
    IIntegration Find(string id) => All.FirstOrDefault(i => i.Info.Id == id) ?? throw AppError.NotFound();
    bool On(IIntegration i) => i.Ready ?? On(i.Info) || i.OlderKeys.Any(Has);
    bool On(Integration info) => info.Fields.Any(f => Has(f.Key)) && info.Fields.Where(f => f.Required).All(f => Has(f.Key) || f.Default is not null);
    bool Has(string key) => !string.IsNullOrWhiteSpace(config[key]);

    // One server has one set of keys, so only the organization that set the server up may change them.
    async Task<bool> MayManage(Ctx ctx) => Permissions.Can(ctx.Role, Permissions.ManageIntegrations)
        && await db.Organizations.OrderBy(o => o.CreatedAt).ThenBy(o => o.Id).Select(o => o.Id).FirstOrDefaultAsync() == ctx.OrganizationId;
    async Task MustManage(Ctx ctx) { if (!await MayManage(ctx)) throw new AppError("FORBIDDEN", "Only an administrator can change integrations."); }

    [Rpc("integrations/list", Scope.User)]
    public async Task<object> List(Ctx ctx)
    {
        var history = await store.History();
        var manage = await MayManage(ctx);
        // Others learn only what is switched on: no part of a key, no account or server names, no check messages.
        return new { CanManage = manage, Items = All.Select(i => View(i, history[i.Info.Id].ToList(), manage)).ToList() };
    }

    object View(IIntegration integration, List<SettingsStore.Past> checks, bool manage)
    {
        var info = integration.Info;
        var saved = info.Fields.Select(f => f.Key).Concat(integration.OlderKeys).Select(store.Find).OfType<SettingsStore.Saved>().ToList();
        var lost = saved.Any(s => s.Value is null);
        var on = On(integration);
        return new
        {
            info.Id, info.Name, info.Group, info.Summary, info.Unlocks, info.Cost, info.CostNote, info.Steps, info.Recommended, info.Rank, info.Minutes, info.KeyPage,
            Fields = info.Fields.Select(f => new
            {
                f.Key, f.Label, f.Kind, f.Placeholder, f.Help, f.Required, f.Pattern, f.PatternHelp, f.Choices, f.Default,
                IsSet = Has(f.Key), Hint = !Has(f.Key) ? null : manage ? SettingsStore.Hint(config[f.Key], f.Kind is "secret" or "file") : "••••",
            }),
            Status = lost ? "problem" : !on ? "off" : checks is [{ Ok: false }, ..] ? "problem" : "on",
            Message = !manage ? null : lost ? "The saved value can no longer be read. Enter it again." : on ? checks.FirstOrDefault()?.Message : null,
            // Keys written in the .env file work too, but can't be changed from here, only replaced.
            FromFile = on && saved.All(s => string.IsNullOrEmpty(s.Value)),
            UpdatedAt = saved.Count == 0 ? (DateTime?)null : saved.Max(s => s.UpdatedAt),
            CheckedAt = checks.FirstOrDefault()?.At,
            Checks = checks.Where(_ => manage).Select(c => new { c.Ok, c.Message, c.At }),
        };
    }

    async Task<object> One(string id) => View(Find(id), (await store.History())[id].ToList(), true);

    [Rpc("integrations/save", Scope.User)]
    public async Task<object> Save(Ctx ctx, SaveInput input, CancellationToken stop)
    {
        await MustManage(ctx);
        var integration = Find(input.Id);
        var fields = integration.Info.Fields;
        var typed = new Dictionary<string, string?>(StringComparer.OrdinalIgnoreCase);
        foreach (var (key, value) in input.Values)
        {
            var field = fields.FirstOrDefault(f => f.Key.Equals(key, StringComparison.OrdinalIgnoreCase)) ?? throw AppError.Invalid($"{key} does not belong to {integration.Info.Name}.");
            var text = value?.Trim() ?? "";
            if (text.Length > 20_000) throw AppError.Invalid($"{field.Label} is too long.");
            if (text != "" && field.Pattern is { } pattern && !Regex.IsMatch(text, pattern, RegexOptions.None, TimeSpan.FromSeconds(1))) return new { Ok = false, Message = field.PatternHelp ?? $"{field.Label} doesn't look right.", Fix = (string?)null, CanSaveAnyway = false };
            if (text != "" && field.Choices is { } choices && choices.All(c => c.Value != text)) throw AppError.Invalid($"{field.Label} has an unknown choice.");
            typed[field.Key] = text;
        }
        string? Read(string key) => typed.TryGetValue(key, out var value) ? value : config[key];
        if (fields.FirstOrDefault(f => f.Required && f.Default is null && string.IsNullOrWhiteSpace(Read(f.Key))) is { } missing) return new { Ok = false, Message = $"{missing.Label} is needed.", Fix = (string?)null, CanSaveAnyway = false };

        var check = await Try(integration, new Values(Read), stop);
        if (!check.Ok && !input.Anyway) return new { Ok = false, check.Message, check.Fix, CanSaveAnyway = true };
        foreach (var (key, value) in check.Found ?? []) typed[key] = value;
        await store.Save(typed.ToDictionary(t => t.Key, t => (t.Value, fields.FirstOrDefault(f => f.Key == t.Key)?.Kind is "secret" or "file")), ctx.UserEmail);
        await store.Record(input.Id, check);
        log.LogInformation("{User} saved integration {Id}", ctx.UserId, input.Id);
        return new { check.Ok, check.Message, check.Fix, CanSaveAnyway = false, Item = await One(input.Id) };
    }

    [Rpc("integrations/test", Scope.User)]
    public async Task<object> Test(Ctx ctx, IdInput input, CancellationToken stop)
    {
        await MustManage(ctx);
        var integration = Find(input.Id);
        if (!On(integration)) throw AppError.Invalid($"{integration.Info.Name} is not connected yet.");
        var check = await Try(integration, new Values(key => config[key]), stop);
        await store.Record(input.Id, check);
        return new { check.Ok, check.Message, check.Fix, Item = await One(input.Id) };
    }

    [Rpc("integrations/remove", Scope.User)]
    public async Task<object> Remove(Ctx ctx, IdInput input)
    {
        await MustManage(ctx);
        var integration = Find(input.Id);
        var keys = integration.Info.Fields.Select(f => f.Key).Concat(integration.OlderKeys).ToList();
        await store.Save(keys.ToDictionary(k => k, _ => ((string?)null, false)), ctx.UserEmail);
        // What the .env file still sets has to be switched off, or Remove would seem to do nothing.
        var left = keys.Where(Has).ToDictionary(k => k, _ => ((string?)"", false));
        if (left.Count > 0) await store.Save(left, ctx.UserEmail);
        await store.Forget(input.Id);
        log.LogInformation("{User} removed integration {Id}", ctx.UserId, input.Id);
        return await One(input.Id);
    }

    async Task<Check> Try(IIntegration integration, Values values, CancellationToken stop)
    {
        using var limit = CancellationTokenSource.CreateLinkedTokenSource(stop);
        limit.CancelAfter(TestTime);
        try { return await integration.Test(values, limit.Token); }
        catch (OperationCanceledException) when (!stop.IsCancellationRequested) { return Check.Bad($"{integration.Info.Name} took too long to answer.", "Try again in a minute."); }
        catch (HttpRequestException e) { log.LogInformation(e, "Test of {Id} could not connect", integration.Info.Id); return Check.Bad($"Couldn't reach {integration.Info.Name}.", "Check this computer's internet connection, then try again."); }
        // The page shows a plain sentence; what went wrong is in the log, never the values themselves.
        catch (Exception e) when (e is not OperationCanceledException) { log.LogError(e, "Test of {Id} failed", integration.Info.Id); return Check.Bad($"{integration.Info.Name} gave an answer we didn't understand.", "Try again. If it keeps happening, make a new key."); }
    }

    /// <summary>Checks everything that is connected, so a key that stopped working shows before someone needs it.</summary>
    [Every("23 */6 * * *")]
    public async Task CheckAll()
    {
        var before = await store.History(1);
        foreach (var integration in All.Where(On))
        {
            var check = await Try(integration, new Values(key => config[key]), CancellationToken.None);
            await store.Record(integration.Info.Id, check);
            if (!check.Ok && before[integration.Info.Id].FirstOrDefault() is not { Ok: false }) log.LogWarning("Integration {Id} stopped working: {Message}", integration.Info.Id, check.Message);
        }
    }
}
