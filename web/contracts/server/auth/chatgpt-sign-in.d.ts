import { z } from "zod";
type ChatGptEnv = {
    OPENAI_SIWC_CLIENT_ID?: string;
    OPENAI_SIWC_CLIENT_SECRET?: string;
};
/**
 * Whether Sign in with ChatGPT is on: the button shows and the server takes
 * its sign-ins. Production (the only place with feature flags) also needs its
 * flag on; local and preview builds need only a client ID.
 */
export declare function isChatGptSignInOffered(env: ChatGptEnv & {
    AUTH_MODE?: string;
    FLAGS?: unknown;
}): Promise<boolean>;
/**
 * Refuses to start or finish a ChatGPT sign-in while it is off, so hiding the
 * button is not the only thing keeping people out.
 */
export declare function assertChatGptSignInOffered(env: Parameters<typeof isChatGptSignInOffered>[0], ctx: {
    path?: string;
    body?: unknown;
    params?: unknown;
}): Promise<void>;
/**
 * "Continue with ChatGPT": OpenID Connect with PKCE against OpenAI. Optional:
 * with no client ID there is no plugin, and the sign-in pages show no button.
 * A client OpenAI registered as confidential also has a secret; a public one
 * has none.
 */
export declare function chatGptSignInPlugins(env: ChatGptEnv): {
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
}[];
/**
 * Refuses a new account for a ChatGPT address OpenAI has not verified. An
 * email sign-up verifies the address before its first session; without this,
 * someone could open an account on another person's address and still hold a
 * ChatGPT sign-in to it after that person takes the account over with a
 * password reset.
 */
export declare function assertChatGptSignUpEmailVerified(user: {
    emailVerified?: boolean;
}, path: string | undefined): void;
export {};
