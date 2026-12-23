import { organization } from "better-auth/plugins";
type OrganizationOptions = NonNullable<Parameters<typeof organization>[0]>;
export declare function createBaseAuthConfig(options?: {
    organization?: Pick<OrganizationOptions, "organizationHooks">;
}): {
    emailAndPassword: {
        enabled: boolean;
        disableSignUp: boolean;
        minPasswordLength: number;
        maxPasswordLength: number;
    };
    user: {
        additionalFields: {
            analyticsOptedOut: {
                type: "boolean";
                defaultValue: () => boolean;
                required: false;
                input: true;
            };
            termsAcceptedVersion: {
                type: "string";
                required: false;
                input: false;
            };
            termsAcceptedAt: {
                type: "date";
                required: false;
                input: false;
            };
            productUpdatesOptIn: {
                type: "boolean";
                required: false;
                input: false;
            };
            productUpdatesChangedAt: {
                type: "date";
                required: false;
                input: false;
            };
        };
    };
    session: {
        cookieCache: {
            enabled: boolean;
            maxAge: number;
            version: string;
        };
    };
    disabledPaths: string[];
    advanced: {
        ipAddress: {
            ipAddressHeaders: string[];
        };
        cookies: {
            state: {
                attributes: {
                    maxAge: number;
                };
            };
        };
    };
    account: {
        encryptOAuthTokens: boolean;
        accountLinking: {
            allowDifferentEmails: boolean;
        };
    };
    plugins: import("better-auth/plugins").DefaultOrganizationPlugin<{
        allowUserToCreateOrganization: false;
        ac: {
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
        roles: {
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
        disableOrganizationDeletion: true;
        invitationExpiresIn: number;
        cancelPendingInvitationsOnReInvite: true;
        invitationLimit: number;
        organizationHooks: {
            beforeCreateOrganization?: (data: {
                organization: {
                    name?: string;
                    slug?: string;
                    logo?: string | null;
                    metadata?: Record<string, any>;
                    [key: string]: any;
                };
                user: import("better-auth").User & Record<string, any>;
            }) => Promise<void | {
                data: Record<string, any>;
            }>;
            afterCreateOrganization?: (data: {
                organization: import("better-auth/plugins").Organization & Record<string, any>;
                member: import("better-auth/plugins").Member & Record<string, any>;
                user: import("better-auth").User & Record<string, any>;
            }) => Promise<void>;
            afterUpdateOrganization?: (data: {
                organization: (import("better-auth/plugins").Organization & Record<string, any>) | null;
                user: import("better-auth").User & Record<string, any>;
                member: import("better-auth/plugins").Member & Record<string, any>;
            }) => Promise<void>;
            beforeDeleteOrganization?: (data: {
                organization: import("better-auth/plugins").Organization & Record<string, any>;
                user: import("better-auth").User & Record<string, any>;
            }) => Promise<void>;
            afterDeleteOrganization?: (data: {
                organization: import("better-auth/plugins").Organization & Record<string, any>;
                user: import("better-auth").User & Record<string, any>;
            }) => Promise<void>;
            beforeAddMember?: (data: {
                member: {
                    userId: string;
                    organizationId: string;
                    role: string;
                    [key: string]: any;
                };
                user: import("better-auth").User & Record<string, any>;
                organization: import("better-auth/plugins").Organization & Record<string, any>;
            }) => Promise<void | {
                data: Record<string, any>;
            }>;
            afterAddMember?: (data: {
                member: import("better-auth/plugins").Member & Record<string, any>;
                user: import("better-auth").User & Record<string, any>;
                organization: import("better-auth/plugins").Organization & Record<string, any>;
            }) => Promise<void>;
            beforeRemoveMember?: (data: {
                member: import("better-auth/plugins").Member & Record<string, any>;
                user: import("better-auth").User & Record<string, any>;
                organization: import("better-auth/plugins").Organization & Record<string, any>;
            }) => Promise<void>;
            afterRemoveMember?: (data: {
                member: import("better-auth/plugins").Member & Record<string, any>;
                user: import("better-auth").User & Record<string, any>;
                organization: import("better-auth/plugins").Organization & Record<string, any>;
            }) => Promise<void>;
            beforeUpdateMemberRole?: (data: {
                member: import("better-auth/plugins").Member & Record<string, any>;
                newRole: string;
                user: import("better-auth").User & Record<string, any>;
                organization: import("better-auth/plugins").Organization & Record<string, any>;
            }) => Promise<void | {
                data: {
                    role: string;
                    [key: string]: any;
                };
            }>;
            afterUpdateMemberRole?: (data: {
                member: import("better-auth/plugins").Member & Record<string, any>;
                previousRole: string;
                user: import("better-auth").User & Record<string, any>;
                organization: import("better-auth/plugins").Organization & Record<string, any>;
            }) => Promise<void>;
            beforeCreateInvitation?: (data: {
                invitation: {
                    email: string;
                    role: string;
                    organizationId: string;
                    inviterId: string;
                    teamId?: string;
                    [key: string]: any;
                };
                inviter: import("better-auth").User & Record<string, any>;
                organization: import("better-auth/plugins").Organization & Record<string, any>;
            }) => Promise<void | {
                data: Record<string, any>;
            }>;
            afterCreateInvitation?: (data: {
                invitation: import("better-auth/plugins").Invitation & Record<string, any>;
                inviter: import("better-auth").User & Record<string, any>;
                organization: import("better-auth/plugins").Organization & Record<string, any>;
            }) => Promise<void>;
            beforeAcceptInvitation?: (data: {
                invitation: import("better-auth/plugins").Invitation & Record<string, any>;
                user: import("better-auth").User & Record<string, any>;
                organization: import("better-auth/plugins").Organization & Record<string, any>;
            }) => Promise<void>;
            afterAcceptInvitation?: (data: {
                invitation: import("better-auth/plugins").Invitation & Record<string, any>;
                member: import("better-auth/plugins").Member & Record<string, any>;
                user: import("better-auth").User & Record<string, any>;
                organization: import("better-auth/plugins").Organization & Record<string, any>;
            }) => Promise<void>;
            beforeRejectInvitation?: (data: {
                invitation: import("better-auth/plugins").Invitation & Record<string, any>;
                user: import("better-auth").User & Record<string, any>;
                organization: import("better-auth/plugins").Organization & Record<string, any>;
            }) => Promise<void>;
            afterRejectInvitation?: (data: {
                invitation: import("better-auth/plugins").Invitation & Record<string, any>;
                user: import("better-auth").User & Record<string, any>;
                organization: import("better-auth/plugins").Organization & Record<string, any>;
            }) => Promise<void>;
            beforeCancelInvitation?: (data: {
                invitation: import("better-auth/plugins").Invitation & Record<string, any>;
                cancelledBy: import("better-auth").User & Record<string, any>;
                organization: import("better-auth/plugins").Organization & Record<string, any>;
            }) => Promise<void>;
            afterCancelInvitation?: (data: {
                invitation: import("better-auth/plugins").Invitation & Record<string, any>;
                cancelledBy: import("better-auth").User & Record<string, any>;
                organization: import("better-auth/plugins").Organization & Record<string, any>;
            }) => Promise<void>;
            beforeCreateTeam?: (data: {
                team: {
                    name: string;
                    organizationId: string;
                    [key: string]: any;
                };
                user?: import("better-auth").User & Record<string, any>;
                organization: import("better-auth/plugins").Organization & Record<string, any>;
            }) => Promise<void | {
                data: Record<string, any>;
            }>;
            afterCreateTeam?: (data: {
                team: import("better-auth/plugins").Team & Record<string, any>;
                user?: import("better-auth").User & Record<string, any>;
                organization: import("better-auth/plugins").Organization & Record<string, any>;
            }) => Promise<void>;
            beforeUpdateTeam?: (data: {
                team: import("better-auth/plugins").Team & Record<string, any>;
                updates: {
                    name?: string;
                    [key: string]: any;
                };
                user: import("better-auth").User & Record<string, any>;
                organization: import("better-auth/plugins").Organization & Record<string, any>;
            }) => Promise<void | {
                data: Record<string, any>;
            }>;
            afterUpdateTeam?: (data: {
                team: (import("better-auth/plugins").Team & Record<string, any>) | null;
                user: import("better-auth").User & Record<string, any>;
                organization: import("better-auth/plugins").Organization & Record<string, any>;
            }) => Promise<void>;
            beforeDeleteTeam?: (data: {
                team: import("better-auth/plugins").Team & Record<string, any>;
                user?: import("better-auth").User & Record<string, any>;
                organization: import("better-auth/plugins").Organization & Record<string, any>;
            }) => Promise<void>;
            afterDeleteTeam?: (data: {
                team: import("better-auth/plugins").Team & Record<string, any>;
                user?: import("better-auth").User & Record<string, any>;
                organization: import("better-auth/plugins").Organization & Record<string, any>;
            }) => Promise<void>;
            beforeAddTeamMember?: (data: {
                teamMember: {
                    teamId: string;
                    userId: string;
                    [key: string]: any;
                };
                team: import("better-auth/plugins").Team & Record<string, any>;
                user: import("better-auth").User & Record<string, any>;
                organization: import("better-auth/plugins").Organization & Record<string, any>;
            }) => Promise<void | {
                data: Record<string, any>;
            }>;
            afterAddTeamMember?: (data: {
                teamMember: import("better-auth/plugins").TeamMember & Record<string, any>;
                team: import("better-auth/plugins").Team & Record<string, any>;
                user: import("better-auth").User & Record<string, any>;
                organization: import("better-auth/plugins").Organization & Record<string, any>;
            }) => Promise<void>;
            beforeRemoveTeamMember?: (data: {
                teamMember: import("better-auth/plugins").TeamMember & Record<string, any>;
                team: import("better-auth/plugins").Team & Record<string, any>;
                user: import("better-auth").User & Record<string, any>;
                organization: import("better-auth/plugins").Organization & Record<string, any>;
            }) => Promise<void>;
            afterRemoveTeamMember?: (data: {
                teamMember: import("better-auth/plugins").TeamMember & Record<string, any>;
                team: import("better-auth/plugins").Team & Record<string, any>;
                user: import("better-auth").User & Record<string, any>;
                organization: import("better-auth/plugins").Organization & Record<string, any>;
            }) => Promise<void>;
            beforeUpdateOrganization: ({ organization: changes }: {
                organization: {
                    name?: string;
                    slug?: string;
                    logo?: string | null;
                    metadata?: Record<string, any>;
                    [key: string]: any;
                };
                user: import("better-auth").User & Record<string, any>;
                member: import("better-auth/plugins").Member & Record<string, any>;
            }) => Promise<void>;
        };
    }>[];
};
export {};
