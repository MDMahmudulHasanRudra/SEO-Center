import { stripeProjectsGrants, stripeProjectsResources } from "@/db/schema";
type Grant = typeof stripeProjectsGrants.$inferSelect;
type Resource = typeof stripeProjectsResources.$inferSelect;
export type StripeProjectsScope = Pick<Grant, "userId" | "organizationId" | "stripeAccountId">;
declare function insertGrant(grant: Grant): Promise<void>;
declare function findGrantByAccessToken(accessTokenHash: string, now: string): Promise<{
    id: string;
    userId: string;
    organizationId: string;
    stripeAccountId: string;
    accessTokenHash: string;
    accessTokenExpiresAt: string;
    refreshTokenHash: string;
    createdAt: string;
}>;
declare function rotateGrantTokens(refreshTokenHash: string, next: Pick<Grant, "accessTokenHash" | "accessTokenExpiresAt" | "refreshTokenHash">): Promise<boolean>;
declare function listGrantsForUser(userId: string): Promise<{
    organizationId: string;
    stripeAccountId: string;
    createdAt: string;
}[]>;
declare function deleteGrants(scope: StripeProjectsScope): Promise<void>;
declare function insertResource(resource: Resource): Promise<void>;
declare function findResource(scope: StripeProjectsScope, id: string): Promise<{
    id: string;
    userId: string;
    organizationId: string;
    stripeAccountId: string;
    apiKeyId: string;
    createdAt: string;
}>;
declare function setResourceApiKey(scope: StripeProjectsScope, id: string, apiKeyId: string): Promise<boolean>;
declare function deleteResources(scope: StripeProjectsScope, id?: string): Promise<string[]>;
declare function deleteApiKeys(userId: string, apiKeyIds: string[]): Promise<void>;
export declare const StripeProjectsRepository: {
    readonly insertGrant: typeof insertGrant;
    readonly findGrantByAccessToken: typeof findGrantByAccessToken;
    readonly rotateGrantTokens: typeof rotateGrantTokens;
    readonly listGrantsForUser: typeof listGrantsForUser;
    readonly deleteGrants: typeof deleteGrants;
    readonly insertResource: typeof insertResource;
    readonly findResource: typeof findResource;
    readonly setResourceApiKey: typeof setResourceApiKey;
    readonly deleteResources: typeof deleteResources;
    readonly deleteApiKeys: typeof deleteApiKeys;
};
export {};
