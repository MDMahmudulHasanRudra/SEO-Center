import { waitUntil } from "cloudflare:workers";
import { z } from "zod";
export declare function getHostedBaseUrl(): string;
export declare function hasBetterAuthConfig(): boolean;
export declare function getAuth(): import("better-auth").Auth<{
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
    disabledPaths: string[];
    account: {
        encryptOAuthTokens: boolean;
        accountLinking: {
            allowDifferentEmails: boolean;
        };
    };
    baseURL: string;
    secret: string;
    logger: {
        log: (level: "debug" | "error" | "info" | "warn", message: string, ...args: unknown[]) => void;
    };
    session: {
        cookieCache: {
            enabled: boolean;
            maxAge: number;
            version: string;
        };
    } | {
        cookieCache: {
            enabled: false;
        };
    };
    rateLimit?: {
        enabled: true;
    } | undefined;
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
        backgroundTasks?: {
            handler: typeof waitUntil;
        } | undefined;
    };
    emailAndPassword: {
        enabled: boolean;
        disableSignUp: boolean;
        minPasswordLength: number;
        maxPasswordLength: number;
        requireEmailVerification: boolean;
        resetPasswordTokenExpiresIn: number;
        revokeSessionsOnPasswordReset: true;
        autoSignIn: false;
    } | {
        enabled: boolean;
        disableSignUp: boolean;
        minPasswordLength: number;
        maxPasswordLength: number;
        requireEmailVerification: boolean;
        resetPasswordTokenExpiresIn: number;
        revokeSessionsOnPasswordReset: true;
        sendResetPassword: ({ user, url }: {
            user: import("better-auth").User;
            url: string;
            token: string;
        }) => Promise<void>;
    };
    emailVerification: {
        sendOnSignUp: true;
        autoSignInAfterVerification: true;
        sendVerificationEmail: ({ user, url }: {
            user: import("better-auth").User;
            url: string;
            token: string;
        }) => Promise<void>;
    } | undefined;
    socialProviders: {
        google?: undefined;
    } | {
        google: {
            clientId: string;
            clientSecret: string;
            mapProfileToUser: (profile: {
                name?: string;
            }) => {
                name: string | undefined;
            };
        };
    };
    onAPIError: {
        errorURL: string;
    };
    trustedOrigins: string[];
    database: import("better-auth").DBAdapterInstance<import("better-auth").BetterAuthOptions>;
    plugins: [...(import("better-auth/plugins").DefaultOrganizationPlugin<{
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
    }> | {
        id: "api-key";
        version: string;
        $ERROR_CODES: {
            INVALID_METADATA_TYPE: import("better-auth").RawError<"INVALID_METADATA_TYPE">;
            REFILL_AMOUNT_AND_INTERVAL_REQUIRED: import("better-auth").RawError<"REFILL_AMOUNT_AND_INTERVAL_REQUIRED">;
            REFILL_INTERVAL_AND_AMOUNT_REQUIRED: import("better-auth").RawError<"REFILL_INTERVAL_AND_AMOUNT_REQUIRED">;
            USER_BANNED: import("better-auth").RawError<"USER_BANNED">;
            UNAUTHORIZED_SESSION: import("better-auth").RawError<"UNAUTHORIZED_SESSION">;
            KEY_NOT_FOUND: import("better-auth").RawError<"KEY_NOT_FOUND">;
            KEY_DISABLED: import("better-auth").RawError<"KEY_DISABLED">;
            KEY_EXPIRED: import("better-auth").RawError<"KEY_EXPIRED">;
            USAGE_EXCEEDED: import("better-auth").RawError<"USAGE_EXCEEDED">;
            KEY_NOT_RECOVERABLE: import("better-auth").RawError<"KEY_NOT_RECOVERABLE">;
            EXPIRES_IN_IS_TOO_SMALL: import("better-auth").RawError<"EXPIRES_IN_IS_TOO_SMALL">;
            EXPIRES_IN_IS_TOO_LARGE: import("better-auth").RawError<"EXPIRES_IN_IS_TOO_LARGE">;
            INVALID_REMAINING: import("better-auth").RawError<"INVALID_REMAINING">;
            INVALID_PREFIX_LENGTH: import("better-auth").RawError<"INVALID_PREFIX_LENGTH">;
            INVALID_NAME_LENGTH: import("better-auth").RawError<"INVALID_NAME_LENGTH">;
            METADATA_DISABLED: import("better-auth").RawError<"METADATA_DISABLED">;
            RATE_LIMIT_EXCEEDED: import("better-auth").RawError<"RATE_LIMIT_EXCEEDED">;
            NO_VALUES_TO_UPDATE: import("better-auth").RawError<"NO_VALUES_TO_UPDATE">;
            KEY_DISABLED_EXPIRATION: import("better-auth").RawError<"KEY_DISABLED_EXPIRATION">;
            INVALID_API_KEY: import("better-auth").RawError<"INVALID_API_KEY">;
            INVALID_USER_ID_FROM_API_KEY: import("better-auth").RawError<"INVALID_USER_ID_FROM_API_KEY">;
            INVALID_REFERENCE_ID_FROM_API_KEY: import("better-auth").RawError<"INVALID_REFERENCE_ID_FROM_API_KEY">;
            INVALID_API_KEY_GETTER_RETURN_TYPE: import("better-auth").RawError<"INVALID_API_KEY_GETTER_RETURN_TYPE">;
            SERVER_ONLY_PROPERTY: import("better-auth").RawError<"SERVER_ONLY_PROPERTY">;
            FAILED_TO_UPDATE_API_KEY: import("better-auth").RawError<"FAILED_TO_UPDATE_API_KEY">;
            NAME_REQUIRED: import("better-auth").RawError<"NAME_REQUIRED">;
            ORGANIZATION_ID_REQUIRED: import("better-auth").RawError<"ORGANIZATION_ID_REQUIRED">;
            USER_NOT_MEMBER_OF_ORGANIZATION: import("better-auth").RawError<"USER_NOT_MEMBER_OF_ORGANIZATION">;
            INSUFFICIENT_API_KEY_PERMISSIONS: import("better-auth").RawError<"INSUFFICIENT_API_KEY_PERMISSIONS">;
            NO_DEFAULT_API_KEY_CONFIGURATION_FOUND: import("better-auth").RawError<"NO_DEFAULT_API_KEY_CONFIGURATION_FOUND">;
            ORGANIZATION_PLUGIN_REQUIRED: import("better-auth").RawError<"ORGANIZATION_PLUGIN_REQUIRED">;
        };
        hooks: {
            before: {
                matcher: (ctx: import("better-auth").HookEndpointContext) => boolean;
                handler: (inputContext: import("better-auth").MiddlewareInputContext<import("better-auth").MiddlewareOptions>) => Promise<{
                    user: {
                        id: string;
                        createdAt: Date;
                        updatedAt: Date;
                        email: string;
                        emailVerified: boolean;
                        name: string;
                        image?: string | null | undefined;
                    };
                    session: {
                        id: string;
                        token: string;
                        userId: string;
                        userAgent: string | null;
                        ipAddress: string | null;
                        createdAt: Date;
                        updatedAt: Date;
                        expiresAt: Date;
                    };
                } | {
                    context: import("better-auth").MiddlewareContext<import("better-auth").MiddlewareOptions, {
                        returned?: unknown | undefined;
                        responseHeaders?: Headers | undefined;
                    } & import("better-auth").PluginContext<import("better-auth").BetterAuthOptions> & import("better-auth").InfoContext & {
                        options: import("better-auth").BetterAuthOptions;
                        trustedOrigins: string[];
                        trustedProviders: string[];
                        isTrustedOrigin: (url: string, settings?: {
                            allowRelativePaths: boolean;
                        }) => boolean;
                        oauthConfig: {
                            skipStateCookieCheck?: boolean | undefined;
                            storeStateStrategy: "database" | "cookie";
                        };
                        newSession: {
                            session: {
                                id: string;
                                createdAt: Date;
                                updatedAt: Date;
                                userId: string;
                                expiresAt: Date;
                                token: string;
                                ipAddress?: string | null | undefined;
                                userAgent?: string | null | undefined;
                            } & Record<string, any>;
                            user: {
                                id: string;
                                createdAt: Date;
                                updatedAt: Date;
                                email: string;
                                emailVerified: boolean;
                                name: string;
                                image?: string | null | undefined;
                            } & Record<string, any>;
                        } | null;
                        session: {
                            session: {
                                id: string;
                                createdAt: Date;
                                updatedAt: Date;
                                userId: string;
                                expiresAt: Date;
                                token: string;
                                ipAddress?: string | null | undefined;
                                userAgent?: string | null | undefined;
                            } & Record<string, any>;
                            user: {
                                id: string;
                                createdAt: Date;
                                updatedAt: Date;
                                email: string;
                                emailVerified: boolean;
                                name: string;
                                image?: string | null | undefined;
                            } & Record<string, any>;
                        } | null;
                        setNewSession: (session: {
                            session: {
                                id: string;
                                createdAt: Date;
                                updatedAt: Date;
                                userId: string;
                                expiresAt: Date;
                                token: string;
                                ipAddress?: string | null | undefined;
                                userAgent?: string | null | undefined;
                            } & Record<string, any>;
                            user: {
                                id: string;
                                createdAt: Date;
                                updatedAt: Date;
                                email: string;
                                emailVerified: boolean;
                                name: string;
                                image?: string | null | undefined;
                            } & Record<string, any>;
                        } | null) => void;
                        socialProviders: import("better-auth").OAuthProvider[];
                        authCookies: import("better-auth").BetterAuthCookies;
                        logger: ReturnType<(options?: import("better-auth").Logger | undefined) => import("better-auth").InternalLogger>;
                        rateLimit: {
                            enabled: boolean;
                            window: number;
                            max: number;
                            storage: "memory" | "database" | "secondary-storage";
                        } & Omit<import("better-auth").BetterAuthRateLimitOptions, "enabled" | "window" | "max" | "storage">;
                        adapter: import("better-auth").DBAdapter<import("better-auth").BetterAuthOptions>;
                        internalAdapter: import("better-auth").InternalAdapter<import("better-auth").BetterAuthOptions>;
                        createAuthCookie: (cookieName: string, overrideAttributes?: Partial<import("better-auth").CookieOptions> | undefined) => import("better-auth").BetterAuthCookie;
                        secret: string;
                        secretConfig: string | import("better-auth").SecretConfig;
                        sessionConfig: {
                            updateAge: number;
                            expiresIn: number;
                            freshAge: number;
                            cookieRefreshCache: false | {
                                enabled: true;
                                updateAge: number;
                            };
                        };
                        generateId: (options: {
                            model: import("better-auth").ModelNames;
                            size?: number | undefined;
                        }) => string | false;
                        secondaryStorage: import("better-auth").SecondaryStorage | undefined;
                        password: {
                            hash: (password: string) => Promise<string>;
                            verify: (data: {
                                password: string;
                                hash: string;
                            }) => Promise<boolean>;
                            config: {
                                minPasswordLength: number;
                                maxPasswordLength: number;
                            };
                            checkPassword: (userId: string, ctx: import("better-auth").GenericEndpointContext<import("better-auth").BetterAuthOptions>) => Promise<boolean>;
                        };
                        tables: import("better-auth").BetterAuthDBSchema;
                        runMigrations: () => Promise<void>;
                        publishTelemetry: (event: {
                            type: string;
                            anonymousId?: string | undefined;
                            payload: Record<string, any>;
                        }) => Promise<void>;
                        skipOriginCheck: boolean | string[];
                        skipCSRFCheck: boolean;
                        runInBackground: (promise: Promise<unknown>) => void;
                        runInBackgroundOrAwait: (promise: Promise<unknown> | void) => import("better-auth").Awaitable<unknown>;
                    }>;
                }>;
            }[];
        };
        endpoints: {
            createApiKey: import("better-auth").StrictEndpoint<"/api-key/create", {
                method: "POST";
                body: z.ZodObject<{
                    configId: z.ZodOptional<z.ZodString>;
                    name: z.ZodOptional<z.ZodString>;
                    expiresIn: z.ZodDefault<z.ZodNullable<z.ZodOptional<z.ZodNumber>>>;
                    prefix: z.ZodOptional<z.ZodString>;
                    remaining: z.ZodDefault<z.ZodNullable<z.ZodOptional<z.ZodNumber>>>;
                    metadata: z.ZodOptional<z.ZodAny>;
                    refillAmount: z.ZodOptional<z.ZodNumber>;
                    refillInterval: z.ZodOptional<z.ZodNumber>;
                    rateLimitTimeWindow: z.ZodOptional<z.ZodNumber>;
                    rateLimitMax: z.ZodOptional<z.ZodNumber>;
                    rateLimitEnabled: z.ZodOptional<z.ZodBoolean>;
                    permissions: z.ZodOptional<z.ZodRecord<z.ZodString, z.ZodArray<z.ZodString>>>;
                    userId: z.ZodOptional<z.ZodCoercedString<unknown>>;
                    organizationId: z.ZodOptional<z.ZodCoercedString<unknown>>;
                }, z.core.$strip>;
                metadata: {
                    openapi: {
                        description: string;
                        responses: {
                            "200": {
                                description: string;
                                content: {
                                    "application/json": {
                                        schema: {
                                            type: "object";
                                            properties: {
                                                id: {
                                                    type: string;
                                                    description: string;
                                                };
                                                createdAt: {
                                                    type: string;
                                                    format: string;
                                                    description: string;
                                                };
                                                updatedAt: {
                                                    type: string;
                                                    format: string;
                                                    description: string;
                                                };
                                                name: {
                                                    type: string;
                                                    nullable: boolean;
                                                    description: string;
                                                };
                                                prefix: {
                                                    type: string;
                                                    nullable: boolean;
                                                    description: string;
                                                };
                                                start: {
                                                    type: string;
                                                    nullable: boolean;
                                                    description: string;
                                                };
                                                key: {
                                                    type: string;
                                                    description: string;
                                                };
                                                enabled: {
                                                    type: string;
                                                    description: string;
                                                };
                                                expiresAt: {
                                                    type: string;
                                                    format: string;
                                                    nullable: boolean;
                                                    description: string;
                                                };
                                                referenceId: {
                                                    type: string;
                                                    description: string;
                                                };
                                                lastRefillAt: {
                                                    type: string;
                                                    format: string;
                                                    nullable: boolean;
                                                    description: string;
                                                };
                                                lastRequest: {
                                                    type: string;
                                                    format: string;
                                                    nullable: boolean;
                                                    description: string;
                                                };
                                                metadata: {
                                                    type: string;
                                                    nullable: boolean;
                                                    additionalProperties: boolean;
                                                    description: string;
                                                };
                                                rateLimitMax: {
                                                    type: string;
                                                    nullable: boolean;
                                                    description: string;
                                                };
                                                rateLimitTimeWindow: {
                                                    type: string;
                                                    nullable: boolean;
                                                    description: string;
                                                };
                                                remaining: {
                                                    type: string;
                                                    nullable: boolean;
                                                    description: string;
                                                };
                                                refillAmount: {
                                                    type: string;
                                                    nullable: boolean;
                                                    description: string;
                                                };
                                                refillInterval: {
                                                    type: string;
                                                    nullable: boolean;
                                                    description: string;
                                                };
                                                rateLimitEnabled: {
                                                    type: string;
                                                    description: string;
                                                };
                                                requestCount: {
                                                    type: string;
                                                    description: string;
                                                };
                                                permissions: {
                                                    type: string;
                                                    nullable: boolean;
                                                    additionalProperties: {
                                                        type: string;
                                                        items: {
                                                            type: string;
                                                        };
                                                    };
                                                    description: string;
                                                };
                                            };
                                            required: string[];
                                        };
                                    };
                                };
                            };
                        };
                    };
                };
            }, {
                key: string;
                metadata: any;
                permissions: any;
                id: string;
                configId: string;
                name: string | null;
                start: string | null;
                prefix: string | null;
                referenceId: string;
                refillInterval: number | null;
                refillAmount: number | null;
                lastRefillAt: Date | null;
                enabled: boolean;
                rateLimitEnabled: boolean;
                rateLimitTimeWindow: number | null;
                rateLimitMax: number | null;
                requestCount: number;
                remaining: number | null;
                lastRequest: Date | null;
                expiresAt: Date | null;
                createdAt: Date;
                updatedAt: Date;
            }>;
            verifyApiKey: import("better-auth").StrictEndpoint<string, {
                method: "POST";
                body: z.ZodObject<{
                    configId: z.ZodOptional<z.ZodString>;
                    key: z.ZodString;
                    permissions: z.ZodOptional<z.ZodRecord<z.ZodString, z.ZodArray<z.ZodString>>>;
                }, z.core.$strip>;
            }, {
                valid: boolean;
                error: {
                    message: import("better-auth").RawError<"INVALID_API_KEY">;
                    code: "KEY_NOT_FOUND";
                };
                key: null;
            } | {
                valid: boolean;
                error: {
                    message: string | undefined;
                    code: string;
                    cause?: unknown;
                };
                key: null;
            } | {
                valid: boolean;
                error: {
                    message: import("better-auth").RawError<"INVALID_API_KEY">;
                    code: "INVALID_API_KEY";
                };
                key: null;
            } | {
                valid: boolean;
                error: null;
                key: Omit<import("@better-auth/api-key").ApiKey, "key"> | null;
            }>;
            getApiKey: import("better-auth").StrictEndpoint<"/api-key/get", {
                method: "GET";
                query: z.ZodObject<{
                    configId: z.ZodOptional<z.ZodString>;
                    id: z.ZodString;
                }, z.core.$strip>;
                use: ((inputContext: import("better-auth").MiddlewareInputContext<import("better-auth").MiddlewareOptions>) => Promise<{
                    session: {
                        session: Record<string, any> & {
                            id: string;
                            createdAt: Date;
                            updatedAt: Date;
                            userId: string;
                            expiresAt: Date;
                            token: string;
                            ipAddress?: string | null | undefined;
                            userAgent?: string | null | undefined;
                        };
                        user: Record<string, any> & {
                            id: string;
                            createdAt: Date;
                            updatedAt: Date;
                            email: string;
                            emailVerified: boolean;
                            name: string;
                            image?: string | null | undefined;
                        };
                    };
                }>)[];
                metadata: {
                    openapi: {
                        description: string;
                        responses: {
                            "200": {
                                description: string;
                                content: {
                                    "application/json": {
                                        schema: {
                                            type: "object";
                                            properties: {
                                                id: {
                                                    type: string;
                                                    description: string;
                                                };
                                                name: {
                                                    type: string;
                                                    nullable: boolean;
                                                    description: string;
                                                };
                                                start: {
                                                    type: string;
                                                    nullable: boolean;
                                                    description: string;
                                                };
                                                prefix: {
                                                    type: string;
                                                    nullable: boolean;
                                                    description: string;
                                                };
                                                userId: {
                                                    type: string;
                                                    description: string;
                                                };
                                                refillInterval: {
                                                    type: string;
                                                    nullable: boolean;
                                                    description: string;
                                                };
                                                refillAmount: {
                                                    type: string;
                                                    nullable: boolean;
                                                    description: string;
                                                };
                                                lastRefillAt: {
                                                    type: string;
                                                    format: string;
                                                    nullable: boolean;
                                                    description: string;
                                                };
                                                enabled: {
                                                    type: string;
                                                    description: string;
                                                    default: boolean;
                                                };
                                                rateLimitEnabled: {
                                                    type: string;
                                                    description: string;
                                                };
                                                rateLimitTimeWindow: {
                                                    type: string;
                                                    nullable: boolean;
                                                    description: string;
                                                };
                                                rateLimitMax: {
                                                    type: string;
                                                    nullable: boolean;
                                                    description: string;
                                                };
                                                requestCount: {
                                                    type: string;
                                                    description: string;
                                                };
                                                remaining: {
                                                    type: string;
                                                    nullable: boolean;
                                                    description: string;
                                                };
                                                lastRequest: {
                                                    type: string;
                                                    format: string;
                                                    nullable: boolean;
                                                    description: string;
                                                };
                                                expiresAt: {
                                                    type: string;
                                                    format: string;
                                                    nullable: boolean;
                                                    description: string;
                                                };
                                                createdAt: {
                                                    type: string;
                                                    format: string;
                                                    description: string;
                                                };
                                                updatedAt: {
                                                    type: string;
                                                    format: string;
                                                    description: string;
                                                };
                                                metadata: {
                                                    type: string;
                                                    nullable: boolean;
                                                    additionalProperties: boolean;
                                                    description: string;
                                                };
                                                permissions: {
                                                    type: string;
                                                    nullable: boolean;
                                                    description: string;
                                                };
                                            };
                                            required: string[];
                                        };
                                    };
                                };
                            };
                        };
                    };
                };
            }, {
                metadata: Record<string, any> | null;
                permissions: {
                    [key: string]: string[];
                } | null;
                id: string;
                configId: string;
                name: string | null;
                start: string | null;
                prefix: string | null;
                referenceId: string;
                refillInterval: number | null;
                refillAmount: number | null;
                lastRefillAt: Date | null;
                enabled: boolean;
                rateLimitEnabled: boolean;
                rateLimitTimeWindow: number | null;
                rateLimitMax: number | null;
                requestCount: number;
                remaining: number | null;
                lastRequest: Date | null;
                expiresAt: Date | null;
                createdAt: Date;
                updatedAt: Date;
            }>;
            updateApiKey: import("better-auth").StrictEndpoint<"/api-key/update", {
                method: "POST";
                body: z.ZodObject<{
                    configId: z.ZodOptional<z.ZodString>;
                    keyId: z.ZodString;
                    userId: z.ZodOptional<z.ZodCoercedString<unknown>>;
                    name: z.ZodOptional<z.ZodString>;
                    enabled: z.ZodOptional<z.ZodBoolean>;
                    remaining: z.ZodOptional<z.ZodNumber>;
                    refillAmount: z.ZodOptional<z.ZodNumber>;
                    refillInterval: z.ZodOptional<z.ZodNumber>;
                    metadata: z.ZodOptional<z.ZodAny>;
                    expiresIn: z.ZodNullable<z.ZodOptional<z.ZodNumber>>;
                    rateLimitEnabled: z.ZodOptional<z.ZodBoolean>;
                    rateLimitTimeWindow: z.ZodOptional<z.ZodNumber>;
                    rateLimitMax: z.ZodOptional<z.ZodNumber>;
                    permissions: z.ZodNullable<z.ZodOptional<z.ZodRecord<z.ZodString, z.ZodArray<z.ZodString>>>>;
                }, z.core.$strip>;
                metadata: {
                    openapi: {
                        description: string;
                        responses: {
                            "200": {
                                description: string;
                                content: {
                                    "application/json": {
                                        schema: {
                                            type: "object";
                                            properties: {
                                                id: {
                                                    type: string;
                                                    description: string;
                                                };
                                                name: {
                                                    type: string;
                                                    nullable: boolean;
                                                    description: string;
                                                };
                                                start: {
                                                    type: string;
                                                    nullable: boolean;
                                                    description: string;
                                                };
                                                prefix: {
                                                    type: string;
                                                    nullable: boolean;
                                                    description: string;
                                                };
                                                userId: {
                                                    type: string;
                                                    description: string;
                                                };
                                                refillInterval: {
                                                    type: string;
                                                    nullable: boolean;
                                                    description: string;
                                                };
                                                refillAmount: {
                                                    type: string;
                                                    nullable: boolean;
                                                    description: string;
                                                };
                                                lastRefillAt: {
                                                    type: string;
                                                    format: string;
                                                    nullable: boolean;
                                                    description: string;
                                                };
                                                enabled: {
                                                    type: string;
                                                    description: string;
                                                    default: boolean;
                                                };
                                                rateLimitEnabled: {
                                                    type: string;
                                                    description: string;
                                                };
                                                rateLimitTimeWindow: {
                                                    type: string;
                                                    nullable: boolean;
                                                    description: string;
                                                };
                                                rateLimitMax: {
                                                    type: string;
                                                    nullable: boolean;
                                                    description: string;
                                                };
                                                requestCount: {
                                                    type: string;
                                                    description: string;
                                                };
                                                remaining: {
                                                    type: string;
                                                    nullable: boolean;
                                                    description: string;
                                                };
                                                lastRequest: {
                                                    type: string;
                                                    format: string;
                                                    nullable: boolean;
                                                    description: string;
                                                };
                                                expiresAt: {
                                                    type: string;
                                                    format: string;
                                                    nullable: boolean;
                                                    description: string;
                                                };
                                                createdAt: {
                                                    type: string;
                                                    format: string;
                                                    description: string;
                                                };
                                                updatedAt: {
                                                    type: string;
                                                    format: string;
                                                    description: string;
                                                };
                                                metadata: {
                                                    type: string;
                                                    nullable: boolean;
                                                    additionalProperties: boolean;
                                                    description: string;
                                                };
                                                permissions: {
                                                    type: string;
                                                    nullable: boolean;
                                                    description: string;
                                                };
                                            };
                                            required: string[];
                                        };
                                    };
                                };
                            };
                        };
                    };
                };
            }, {
                metadata: Record<string, any> | null;
                permissions: {
                    [key: string]: string[];
                } | null;
                id: string;
                configId: string;
                name: string | null;
                start: string | null;
                prefix: string | null;
                referenceId: string;
                refillInterval: number | null;
                refillAmount: number | null;
                lastRefillAt: Date | null;
                enabled: boolean;
                rateLimitEnabled: boolean;
                rateLimitTimeWindow: number | null;
                rateLimitMax: number | null;
                requestCount: number;
                remaining: number | null;
                lastRequest: Date | null;
                expiresAt: Date | null;
                createdAt: Date;
                updatedAt: Date;
            }>;
            deleteApiKey: import("better-auth").StrictEndpoint<"/api-key/delete", {
                method: "POST";
                body: z.ZodObject<{
                    configId: z.ZodOptional<z.ZodString>;
                    keyId: z.ZodString;
                }, z.core.$strip>;
                use: ((inputContext: import("better-auth").MiddlewareInputContext<import("better-auth").MiddlewareOptions>) => Promise<{
                    session: {
                        session: Record<string, any> & {
                            id: string;
                            createdAt: Date;
                            updatedAt: Date;
                            userId: string;
                            expiresAt: Date;
                            token: string;
                            ipAddress?: string | null | undefined;
                            userAgent?: string | null | undefined;
                        };
                        user: Record<string, any> & {
                            id: string;
                            createdAt: Date;
                            updatedAt: Date;
                            email: string;
                            emailVerified: boolean;
                            name: string;
                            image?: string | null | undefined;
                        };
                    };
                }>)[];
                metadata: {
                    openapi: {
                        description: string;
                        requestBody: {
                            content: {
                                "application/json": {
                                    schema: {
                                        type: "object";
                                        properties: {
                                            keyId: {
                                                type: string;
                                                description: string;
                                            };
                                        };
                                        required: string[];
                                    };
                                };
                            };
                        };
                        responses: {
                            "200": {
                                description: string;
                                content: {
                                    "application/json": {
                                        schema: {
                                            type: "object";
                                            properties: {
                                                success: {
                                                    type: string;
                                                    description: string;
                                                };
                                            };
                                            required: string[];
                                        };
                                    };
                                };
                            };
                        };
                    };
                };
            }, {
                success: boolean;
            }>;
            listApiKeys: import("better-auth").StrictEndpoint<"/api-key/list", {
                method: "GET";
                use: ((inputContext: import("better-auth").MiddlewareInputContext<import("better-auth").MiddlewareOptions>) => Promise<{
                    session: {
                        session: Record<string, any> & {
                            id: string;
                            createdAt: Date;
                            updatedAt: Date;
                            userId: string;
                            expiresAt: Date;
                            token: string;
                            ipAddress?: string | null | undefined;
                            userAgent?: string | null | undefined;
                        };
                        user: Record<string, any> & {
                            id: string;
                            createdAt: Date;
                            updatedAt: Date;
                            email: string;
                            emailVerified: boolean;
                            name: string;
                            image?: string | null | undefined;
                        };
                    };
                }>)[];
                query: z.ZodOptional<z.ZodObject<{
                    configId: z.ZodOptional<z.ZodString>;
                    organizationId: z.ZodOptional<z.ZodString>;
                    limit: z.ZodOptional<z.ZodCoercedNumber<unknown>>;
                    offset: z.ZodOptional<z.ZodCoercedNumber<unknown>>;
                    sortBy: z.ZodOptional<z.ZodString>;
                    sortDirection: z.ZodOptional<z.ZodEnum<{
                        asc: "asc";
                        desc: "desc";
                    }>>;
                }, z.core.$strip>>;
                metadata: {
                    openapi: {
                        description: string;
                        responses: {
                            "200": {
                                description: string;
                                content: {
                                    "application/json": {
                                        schema: {
                                            type: "object";
                                            properties: {
                                                apiKeys: {
                                                    type: string;
                                                    items: {
                                                        type: string;
                                                        properties: {
                                                            id: {
                                                                type: string;
                                                                description: string;
                                                            };
                                                            name: {
                                                                type: string;
                                                                nullable: boolean;
                                                                description: string;
                                                            };
                                                            start: {
                                                                type: string;
                                                                nullable: boolean;
                                                                description: string;
                                                            };
                                                            prefix: {
                                                                type: string;
                                                                nullable: boolean;
                                                                description: string;
                                                            };
                                                            userId: {
                                                                type: string;
                                                                description: string;
                                                            };
                                                            refillInterval: {
                                                                type: string;
                                                                nullable: boolean;
                                                                description: string;
                                                            };
                                                            refillAmount: {
                                                                type: string;
                                                                nullable: boolean;
                                                                description: string;
                                                            };
                                                            lastRefillAt: {
                                                                type: string;
                                                                format: string;
                                                                nullable: boolean;
                                                                description: string;
                                                            };
                                                            enabled: {
                                                                type: string;
                                                                description: string;
                                                                default: boolean;
                                                            };
                                                            rateLimitEnabled: {
                                                                type: string;
                                                                description: string;
                                                            };
                                                            rateLimitTimeWindow: {
                                                                type: string;
                                                                nullable: boolean;
                                                                description: string;
                                                            };
                                                            rateLimitMax: {
                                                                type: string;
                                                                nullable: boolean;
                                                                description: string;
                                                            };
                                                            requestCount: {
                                                                type: string;
                                                                description: string;
                                                            };
                                                            remaining: {
                                                                type: string;
                                                                nullable: boolean;
                                                                description: string;
                                                            };
                                                            lastRequest: {
                                                                type: string;
                                                                format: string;
                                                                nullable: boolean;
                                                                description: string;
                                                            };
                                                            expiresAt: {
                                                                type: string;
                                                                format: string;
                                                                nullable: boolean;
                                                                description: string;
                                                            };
                                                            createdAt: {
                                                                type: string;
                                                                format: string;
                                                                description: string;
                                                            };
                                                            updatedAt: {
                                                                type: string;
                                                                format: string;
                                                                description: string;
                                                            };
                                                            metadata: {
                                                                type: string;
                                                                nullable: boolean;
                                                                additionalProperties: boolean;
                                                                description: string;
                                                            };
                                                            permissions: {
                                                                type: string;
                                                                nullable: boolean;
                                                                description: string;
                                                            };
                                                        };
                                                        required: string[];
                                                    };
                                                };
                                                total: {
                                                    type: string;
                                                    description: string;
                                                };
                                                limit: {
                                                    type: string;
                                                    nullable: boolean;
                                                    description: string;
                                                };
                                                offset: {
                                                    type: string;
                                                    nullable: boolean;
                                                    description: string;
                                                };
                                            };
                                            required: string[];
                                        };
                                    };
                                };
                            };
                        };
                    };
                };
            }, {
                apiKeys: {
                    metadata: Record<string, any> | null;
                    permissions: {
                        [key: string]: string[];
                    } | null;
                    id: string;
                    configId: string;
                    name: string | null;
                    start: string | null;
                    prefix: string | null;
                    referenceId: string;
                    refillInterval: number | null;
                    refillAmount: number | null;
                    lastRefillAt: Date | null;
                    enabled: boolean;
                    rateLimitEnabled: boolean;
                    rateLimitTimeWindow: number | null;
                    rateLimitMax: number | null;
                    requestCount: number;
                    remaining: number | null;
                    lastRequest: Date | null;
                    expiresAt: Date | null;
                    createdAt: Date;
                    updatedAt: Date;
                }[];
                total: number;
                limit: number | undefined;
                offset: number | undefined;
            }>;
            deleteAllExpiredApiKeys: import("better-auth").StrictEndpoint<string, {
                method: "POST";
            }, {
                success: boolean;
                error: unknown;
            }>;
        };
        schema: {
            apikey: {
                fields: {
                    configId: {
                        type: "string";
                        required: true;
                        defaultValue: string;
                        input: false;
                        index: true;
                    };
                    name: {
                        type: "string";
                        required: false;
                        input: false;
                    };
                    start: {
                        type: "string";
                        required: false;
                        input: false;
                    };
                    referenceId: {
                        type: "string";
                        required: true;
                        input: false;
                        index: true;
                    };
                    prefix: {
                        type: "string";
                        required: false;
                        input: false;
                    };
                    key: {
                        type: "string";
                        required: true;
                        input: false;
                        index: true;
                    };
                    refillInterval: {
                        type: "number";
                        required: false;
                        input: false;
                    };
                    refillAmount: {
                        type: "number";
                        required: false;
                        input: false;
                    };
                    lastRefillAt: {
                        type: "date";
                        required: false;
                        input: false;
                    };
                    enabled: {
                        type: "boolean";
                        required: false;
                        input: false;
                        defaultValue: true;
                    };
                    rateLimitEnabled: {
                        type: "boolean";
                        required: false;
                        input: false;
                        defaultValue: true;
                    };
                    rateLimitTimeWindow: {
                        type: "number";
                        required: false;
                        input: false;
                        defaultValue: number;
                    };
                    rateLimitMax: {
                        type: "number";
                        required: false;
                        input: false;
                        defaultValue: number;
                    };
                    requestCount: {
                        type: "number";
                        required: false;
                        input: false;
                        defaultValue: number;
                    };
                    remaining: {
                        type: "number";
                        required: false;
                        input: false;
                    };
                    lastRequest: {
                        type: "date";
                        required: false;
                        input: false;
                    };
                    expiresAt: {
                        type: "date";
                        required: false;
                        input: false;
                    };
                    createdAt: {
                        type: "date";
                        required: true;
                        input: false;
                    };
                    updatedAt: {
                        type: "date";
                        required: true;
                        input: false;
                    };
                    permissions: {
                        type: "string";
                        required: false;
                        input: false;
                    };
                    metadata: {
                        type: "string";
                        required: false;
                        input: true;
                        transform: {
                            input(value: import("better-auth").DBPrimitive): string;
                            output(value: import("better-auth").DBPrimitive): any;
                        };
                    };
                };
            };
        };
    } | {
        id: "captcha";
        version: string;
        $ERROR_CODES: {
            VERIFICATION_FAILED: import("better-auth").RawError<"VERIFICATION_FAILED">;
            MISSING_RESPONSE: import("better-auth").RawError<"MISSING_RESPONSE">;
            UNKNOWN_ERROR: import("better-auth").RawError<"UNKNOWN_ERROR">;
        };
        onRequest: (request: Request, ctx: import("better-auth").AuthContext) => Promise<{
            response: Response;
        } | undefined>;
        options: import("better-auth/plugins").CaptchaOptions;
    } | {
        id: "generic-oauth";
        version: string;
        init: (ctx: import("better-auth").AuthContext) => {
            context: {
                socialProviders: import("better-auth").OAuthProvider<Record<string, any>, Partial<import("better-auth").ProviderOptions<any>>>[];
            };
        };
        endpoints: {
            signInWithOAuth2: import("better-auth").StrictEndpoint<"/sign-in/oauth2", {
                method: "POST";
                body: z.ZodObject<{
                    providerId: z.ZodString;
                    callbackURL: z.ZodOptional<z.ZodString>;
                    errorCallbackURL: z.ZodOptional<z.ZodString>;
                    newUserCallbackURL: z.ZodOptional<z.ZodString>;
                    disableRedirect: z.ZodOptional<z.ZodBoolean>;
                    scopes: z.ZodOptional<z.ZodArray<z.ZodString>>;
                    requestSignUp: z.ZodOptional<z.ZodBoolean>;
                    additionalData: z.ZodOptional<z.ZodRecord<z.ZodString, z.ZodAny>>;
                }, z.core.$strip>;
                metadata: {
                    openapi: {
                        description: string;
                        responses: {
                            200: {
                                description: string;
                                content: {
                                    "application/json": {
                                        schema: {
                                            type: "object";
                                            properties: {
                                                url: {
                                                    type: string;
                                                };
                                                redirect: {
                                                    type: string;
                                                };
                                            };
                                        };
                                    };
                                };
                            };
                        };
                    };
                };
            }, {
                url: string;
                redirect: boolean;
            }>;
            oAuth2Callback: import("better-auth").StrictEndpoint<"/oauth2/callback/:providerId", {
                method: "GET";
                query: z.ZodObject<{
                    code: z.ZodOptional<z.ZodString>;
                    error: z.ZodOptional<z.ZodString>;
                    error_description: z.ZodOptional<z.ZodString>;
                    state: z.ZodOptional<z.ZodString>;
                    iss: z.ZodOptional<z.ZodString>;
                }, z.core.$strip>;
                metadata: {
                    allowedMediaTypes: string[];
                    openapi: {
                        description: string;
                        responses: {
                            200: {
                                description: string;
                                content: {
                                    "application/json": {
                                        schema: {
                                            type: "object";
                                            properties: {
                                                url: {
                                                    type: string;
                                                };
                                            };
                                        };
                                    };
                                };
                            };
                        };
                    };
                    scope: "server";
                };
            }, never>;
            oAuth2LinkAccount: import("better-auth").StrictEndpoint<"/oauth2/link", {
                method: "POST";
                body: z.ZodObject<{
                    providerId: z.ZodString;
                    callbackURL: z.ZodString;
                    scopes: z.ZodOptional<z.ZodArray<z.ZodString>>;
                    errorCallbackURL: z.ZodOptional<z.ZodString>;
                }, z.core.$strip>;
                use: ((inputContext: import("better-auth").MiddlewareInputContext<import("better-auth").MiddlewareOptions>) => Promise<{
                    session: {
                        session: Record<string, any> & {
                            id: string;
                            createdAt: Date;
                            updatedAt: Date;
                            userId: string;
                            expiresAt: Date;
                            token: string;
                            ipAddress?: string | null | undefined;
                            userAgent?: string | null | undefined;
                        };
                        user: Record<string, any> & {
                            id: string;
                            createdAt: Date;
                            updatedAt: Date;
                            email: string;
                            emailVerified: boolean;
                            name: string;
                            image?: string | null | undefined;
                        };
                    };
                }>)[];
                metadata: {
                    openapi: {
                        description: string;
                        responses: {
                            "200": {
                                description: string;
                                content: {
                                    "application/json": {
                                        schema: {
                                            type: "object";
                                            properties: {
                                                url: {
                                                    type: string;
                                                    format: string;
                                                    description: string;
                                                };
                                                redirect: {
                                                    type: string;
                                                    description: string;
                                                    enum: boolean[];
                                                };
                                            };
                                            required: string[];
                                        };
                                    };
                                };
                            };
                        };
                    };
                };
            }, {
                url: string;
                redirect: boolean;
            }>;
        };
        options: import("better-auth/plugins").GenericOAuthOptions;
        $ERROR_CODES: {
            INVALID_OAUTH_CONFIGURATION: import("better-auth").RawError<"INVALID_OAUTH_CONFIGURATION">;
            TOKEN_URL_NOT_FOUND: import("better-auth").RawError<"TOKEN_URL_NOT_FOUND">;
            PROVIDER_CONFIG_NOT_FOUND: import("better-auth").RawError<"PROVIDER_CONFIG_NOT_FOUND">;
            PROVIDER_ID_REQUIRED: import("better-auth").RawError<"PROVIDER_ID_REQUIRED">;
            INVALID_OAUTH_CONFIG: import("better-auth").RawError<"INVALID_OAUTH_CONFIG">;
            SESSION_REQUIRED: import("better-auth").RawError<"SESSION_REQUIRED">;
            ISSUER_MISMATCH: import("better-auth").RawError<"ISSUER_MISMATCH">;
            ISSUER_MISSING: import("better-auth").RawError<"ISSUER_MISSING">;
        };
    } | {
        id: "stripe-projects-login";
        endpoints: {
            stripeProjectsLogin: import("better-auth").StrictEndpoint<"/stripe-projects/login", {
                method: "POST";
                body: z.ZodObject<{
                    token: z.ZodString;
                }, z.core.$strip>;
            }, {
                path: string;
            }>;
        };
    })[], {
        id: "tanstack-start-cookies";
        version: string;
        hooks: {
            after: {
                matcher(ctx: import("better-auth").HookEndpointContext): true;
                handler: (inputContext: import("better-auth").MiddlewareInputContext<import("better-auth").MiddlewareOptions>) => Promise<void>;
            }[];
        };
    }];
    hooks: {
        before: (inputContext: import("better-auth").MiddlewareInputContext<import("better-auth").MiddlewareOptions>) => Promise<void | {
            context: {
                body: {
                    metadata: {
                        organizationId: string;
                    };
                };
            };
        }>;
        after: (inputContext: import("better-auth").MiddlewareInputContext<import("better-auth").MiddlewareOptions>) => Promise<void>;
    };
    databaseHooks: {
        user: {
            create: {
                before: (user: {
                    id: string;
                    createdAt: Date;
                    updatedAt: Date;
                    email: string;
                    emailVerified: boolean;
                    name: string;
                    image?: string | null | undefined;
                } & Record<string, unknown>, ctx: import("better-auth").GenericEndpointContext | null) => Promise<{
                    data: {
                        id: string;
                        createdAt: Date;
                        updatedAt: Date;
                        email: string;
                        emailVerified: boolean;
                        name: string;
                        image?: string | null | undefined;
                    } & Record<string, unknown>;
                }>;
                after: (user: {
                    id: string;
                    createdAt: Date;
                    updatedAt: Date;
                    email: string;
                    emailVerified: boolean;
                    name: string;
                    image?: string | null | undefined;
                } & Record<string, unknown>, ctx: import("better-auth").GenericEndpointContext | null) => Promise<void>;
            };
        };
        session: {
            create: {
                before: (session: {
                    id: string;
                    createdAt: Date;
                    updatedAt: Date;
                    userId: string;
                    expiresAt: Date;
                    token: string;
                    ipAddress?: string | null | undefined;
                    userAgent?: string | null | undefined;
                } & Record<string, unknown>) => Promise<{
                    data: {
                        id: string;
                        createdAt: Date;
                        updatedAt: Date;
                        userId: string;
                        expiresAt: Date;
                        token: string;
                        ipAddress?: string | null | undefined;
                        userAgent?: string | null | undefined;
                        activeOrganizationId: string | null;
                    };
                }>;
            };
        };
    };
}>;
