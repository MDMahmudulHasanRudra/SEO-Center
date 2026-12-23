using Seo.Api.Core;

namespace Seo.Api.Auth;

/// <summary>What each organization role may do. Must agree with web/src/lib/org-permissions.ts.</summary>
public static class Permissions
{
    public const string ManageBilling = "billing:manage", CreateProject = "project:create", DeleteProject = "project:delete",
        AllProjects = "project:accessAll", ManageIntegrations = "integration:manage", Invite = "invitation:create",
        CancelInvite = "invitation:cancel", UpdateMember = "member:update", RemoveMember = "member:delete",
        UpdateOrganization = "organization:update";

    static readonly HashSet<string> Admin = [CreateProject, DeleteProject, AllProjects, ManageIntegrations, Invite,
        CancelInvite, UpdateMember, RemoveMember, UpdateOrganization];

    /// <summary>Roles are comma separated and any one may grant. Unknown names grant nothing.</summary>
    public static bool Can(string role, string permission) => role.Split(',').Any(name => name.Trim() switch
    {
        "owner" => permission == ManageBilling || Admin.Contains(permission),
        "admin" => Admin.Contains(permission),
        _ => false,
    });

    public static void Require(this Ctx ctx, string permission)
    {
        if (!Can(ctx.Role, permission))
            throw new AppError("FORBIDDEN", "Your organization role does not allow this action.");
    }
}
