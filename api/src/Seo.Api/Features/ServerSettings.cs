using Microsoft.EntityFrameworkCore;
using Seo.Api.Auth;
using Seo.Api.Core;
using Seo.Api.Data;
using Seo.Api.Integrations;

namespace Seo.Api.Features;

/// <summary>What only the team that runs this server decides: whether other people may start a team of their own here.</summary>
public class ServerSettings(SeoDb db, IConfiguration config, SettingsStore store)
{
    public const string OpenKey = "SignUp:Open";
    public static bool OpenSignUp(IConfiguration config) => string.Equals(config[OpenKey]?.Trim(), "true", StringComparison.OrdinalIgnoreCase);

    public record OpenInput(bool Open);

    void MustRun(Ctx ctx)
    {
        ctx.Require(Permissions.ManageIntegrations);
        if (!store.RunsServer(ctx.OrganizationId)) throw new AppError("FORBIDDEN", "Only the team that runs this server can change this.");
    }

    [Rpc("server/getSettings", Scope.User)]
    public async Task<object> Get(Ctx ctx)
    {
        MustRun(ctx);
        // A number only: what other teams do here is theirs.
        return new { OpenSignUp = OpenSignUp(config), OtherTeams = await db.Organizations.CountAsync(o => o.Id != ctx.OrganizationId) };
    }

    [Rpc("server/setOpenSignUp", Scope.User)]
    public async Task<object> SetOpen(Ctx ctx, OpenInput input)
    {
        MustRun(ctx);
        await store.Save(ctx.OrganizationId, new Dictionary<string, (string?, bool)> { [OpenKey] = (input.Open ? "true" : "false", false) }, ctx.UserEmail);
        return await Get(ctx);
    }
}
