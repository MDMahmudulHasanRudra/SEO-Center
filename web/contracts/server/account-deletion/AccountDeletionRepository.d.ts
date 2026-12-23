import { GA4_OAUTH_PROVIDER_ID } from "@/shared/ga4";
import { GSC_OAUTH_PROVIDER_ID } from "@/shared/gsc";
type GoogleProviderId = typeof GSC_OAUTH_PROVIDER_ID | typeof GA4_OAUTH_PROVIDER_ID;
declare function getRequest(userId: string): Promise<{
    requestedAt: string;
    deleteAfter: string;
}>;
/** The user's organizations with each one's member count, oldest first. */
declare function listOrganizations(userId: string): Promise<{
    id: string;
    name: string;
    role: string;
    memberCount: number;
}[]>;
/**
 * Records the request and, in the same batch, ends every way back into the
 * account: sessions, API keys, and pending invitations into the workspaces
 * that will be deleted with it (so nobody joins one in the meantime).
 */
declare function createRequest(input: {
    userId: string;
    requestedAt: string;
    deleteAfter: string;
    soloOrganizationIds: string[];
}): Promise<void>;
declare function listDueUserIds(now: string, limit: number): Promise<string[]>;
/** Moves a failed erasure behind the rest of the queue. */
declare function postponeRequest(userId: string, deleteAfter: string): Promise<void>;
declare function countRequestedBefore(cutoff: string): Promise<number>;
/**
 * Everything outside the database that has to be erased before the rows that
 * point to it are gone: Workflow instances, Durable Objects, R2 and KV keys,
 * and Google grants.
 */
declare function buildInventory(userId: string, organizationIds: string[]): Promise<{
    projectIds: string[];
    retiredChatIds: string[];
    auditIds: string[];
    r2Keys: string[];
    googleAccounts: {
        providerId: GoogleProviderId;
        accountId: string;
    }[];
    activeAuditWorkflowIds: string[];
    activeRankWorkflowIds: string[];
    activeAiVisibilityWorkflowIds: string[];
    activeLocalRankWorkflowIds: string[];
}>;
/**
 * Deletes the user and the workspaces only they belong to in one atomic
 * batch. Rows without a user foreign key are cleaned up explicitly; project
 * data cascades with the organization.
 */
declare function eraseUser(input: {
    userId: string;
    email: string;
    organizationIds: string[];
}): Promise<void>;
declare function getUser(userId: string): Promise<{
    id: string;
    email: string;
}>;
export declare const AccountDeletionRepository: {
    getRequest: typeof getRequest;
    getUser: typeof getUser;
    listOrganizations: typeof listOrganizations;
    createRequest: typeof createRequest;
    listDueUserIds: typeof listDueUserIds;
    postponeRequest: typeof postponeRequest;
    countRequestedBefore: typeof countRequestedBefore;
    buildInventory: typeof buildInventory;
    eraseUser: typeof eraseUser;
};
export {};
