declare const statement: {
    readonly organization: readonly ["update", "delete"];
    readonly member: readonly ["create", "update", "delete"];
    readonly invitation: readonly ["create", "cancel"];
    readonly team: readonly ["create", "update", "delete"];
    readonly ac: readonly ["create", "read", "update", "delete"];
    readonly billing: readonly ["manage"];
    readonly project: readonly ["create", "delete", "accessAll"];
    readonly integration: readonly ["manage"];
};
export declare const orgAccessControl: {
    newRole<const TRoleStatements extends import("better-auth/plugins").Statements>(statements: import("better-auth/plugins").RoleInput<{
        readonly organization: readonly ["update", "delete"];
        readonly member: readonly ["create", "update", "delete"];
        readonly invitation: readonly ["create", "cancel"];
        readonly team: readonly ["create", "update", "delete"];
        readonly ac: readonly ["create", "read", "update", "delete"];
        readonly billing: readonly ["manage"];
        readonly project: readonly ["create", "delete", "accessAll"];
        readonly integration: readonly ["manage"];
    }, TRoleStatements>): import("better-auth/plugins").Role<import("better-auth/plugins").ExactRoleStatements<TRoleStatements>, {
        readonly organization: readonly ["update", "delete"];
        readonly member: readonly ["create", "update", "delete"];
        readonly invitation: readonly ["create", "cancel"];
        readonly team: readonly ["create", "update", "delete"];
        readonly ac: readonly ["create", "read", "update", "delete"];
        readonly billing: readonly ["manage"];
        readonly project: readonly ["create", "delete", "accessAll"];
        readonly integration: readonly ["manage"];
    }>;
    statements: {
        readonly organization: readonly ["update", "delete"];
        readonly member: readonly ["create", "update", "delete"];
        readonly invitation: readonly ["create", "cancel"];
        readonly team: readonly ["create", "update", "delete"];
        readonly ac: readonly ["create", "read", "update", "delete"];
        readonly billing: readonly ["manage"];
        readonly project: readonly ["create", "delete", "accessAll"];
        readonly integration: readonly ["manage"];
    };
};
export declare const orgRoles: {
    owner: import("better-auth/plugins").Role<import("better-auth/plugins").ExactRoleStatements<{
        readonly organization: readonly ["update", "delete"];
        readonly member: readonly ["create", "update", "delete"];
        readonly invitation: readonly ["create", "cancel"];
        readonly team: readonly ["create", "update", "delete"];
        readonly ac: readonly ["create", "read", "update", "delete"];
        readonly billing: ["manage"];
        readonly project: ["create", "delete", "accessAll"];
        readonly integration: ["manage"];
    }>, {
        readonly organization: readonly ["update", "delete"];
        readonly member: readonly ["create", "update", "delete"];
        readonly invitation: readonly ["create", "cancel"];
        readonly team: readonly ["create", "update", "delete"];
        readonly ac: readonly ["create", "read", "update", "delete"];
        readonly billing: readonly ["manage"];
        readonly project: readonly ["create", "delete", "accessAll"];
        readonly integration: readonly ["manage"];
    }>;
    admin: import("better-auth/plugins").Role<import("better-auth/plugins").ExactRoleStatements<{
        readonly organization: readonly ["update"];
        readonly invitation: readonly ["create", "cancel"];
        readonly member: readonly ["create", "update", "delete"];
        readonly team: readonly ["create", "update", "delete"];
        readonly ac: readonly ["create", "read", "update", "delete"];
        readonly project: ["create", "delete", "accessAll"];
        readonly integration: ["manage"];
    }>, {
        readonly organization: readonly ["update", "delete"];
        readonly member: readonly ["create", "update", "delete"];
        readonly invitation: readonly ["create", "cancel"];
        readonly team: readonly ["create", "update", "delete"];
        readonly ac: readonly ["create", "read", "update", "delete"];
        readonly billing: readonly ["manage"];
        readonly project: readonly ["create", "delete", "accessAll"];
        readonly integration: readonly ["manage"];
    }>;
    member: import("better-auth/plugins").Role<import("better-auth/plugins").ExactRoleStatements<{
        readonly organization: readonly [];
        readonly member: readonly [];
        readonly invitation: readonly [];
        readonly team: readonly [];
        readonly ac: readonly ["read"];
    }>, {
        readonly organization: readonly ["update", "delete"];
        readonly member: readonly ["create", "update", "delete"];
        readonly invitation: readonly ["create", "cancel"];
        readonly team: readonly ["create", "update", "delete"];
        readonly ac: readonly ["create", "read", "update", "delete"];
        readonly billing: readonly ["manage"];
        readonly project: readonly ["create", "delete", "accessAll"];
        readonly integration: readonly ["manage"];
    }>;
};
export type OrgPermissionRequest = Partial<{
    [K in keyof typeof statement]: Array<(typeof statement)[K][number]>;
}>;
export declare function hasOrgPermission(role: string, permissions: OrgPermissionRequest): boolean;
export {};
