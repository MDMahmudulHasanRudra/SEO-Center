import { type StripeProjectsScope } from "./repository";
export declare const API_SERVICE_ID = "api";
export declare class StripeProjectsError extends Error {
    readonly code: string;
    readonly status: number;
    constructor(code: string, message: string, status?: number);
}
export declare function linkAccount(input: {
    email: string;
    name?: string;
    emailVerified: boolean;
    stripeAccountId: string;
}): Promise<{
    code: string;
}>;
export declare function exchangeCode(code: string): Promise<{
    account: {
        id: string;
        link_action: "created" | "linked_existing";
        payment_credentials: string;
    };
    token_type: string;
    access_token: string;
    refresh_token: string;
    expires_in: number;
}>;
export declare function refreshTokens(refreshToken: string): Promise<{
    token_type: string;
    access_token: string;
    refresh_token: string;
    expires_in: number;
}>;
export declare function authenticateBearer(accessToken: string): Promise<StripeProjectsScope | null>;
export declare function provisionResource(scope: StripeProjectsScope, serviceId: string, idempotencyKey: string | null): Promise<{
    id: string;
    apiKey: string;
}>;
export declare function requireResource(scope: StripeProjectsScope, id: string): Promise<{
    id: string;
    userId: string;
    organizationId: string;
    stripeAccountId: string;
    apiKeyId: string;
    createdAt: string;
}>;
export declare function rotateResourceCredentials(scope: StripeProjectsScope, id: string): Promise<{
    id: string;
    apiKey: string;
}>;
export declare function removeResource(scope: StripeProjectsScope, id: string): Promise<void>;
export declare function getMcpUrl(): string;
export declare function listStripeConnections(userId: string): Promise<{
    organizationId: string;
    stripeAccountId: string;
    createdAt: string;
}[]>;
export declare function disconnectStripeConnection(scope: StripeProjectsScope): Promise<void>;
export declare function createLoginLink(scope: StripeProjectsScope, path?: string): Promise<{
    url: string;
    expiresAt: string;
}>;
export declare function getLoginLinkAccount(token: string): Promise<{
    email: string;
} | null>;
