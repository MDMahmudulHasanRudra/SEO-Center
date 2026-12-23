import type { GA4_OAUTH_PROVIDER_ID } from "@/shared/ga4";
import type { GSC_OAUTH_PROVIDER_ID } from "@/shared/gsc";
/** What an account erasure removes outside the database. */
type StorageErasureInput = {
    userId: string;
    organizationIds: string[];
    /** Every project of the erased organizations. */
    projectIds: string[];
    retiredChatIds: string[];
    auditIds: string[];
    activeAuditWorkflowIds: string[];
    activeRankWorkflowIds: string[];
    activeAiVisibilityWorkflowIds: string[];
    activeLocalRankWorkflowIds: string[];
    r2Keys: string[];
    googleAccounts: {
        providerId: typeof GSC_OAUTH_PROVIDER_ID | typeof GA4_OAUTH_PROVIDER_ID;
        accountId: string;
    }[];
};
type GoogleRevocationResult = {
    providerId: string;
    accountId: string;
    status: "revoked" | "token_unavailable";
};
export declare function deleteOauthGrants(namespace: KVNamespace, userId: string): Promise<{
    deletedGrants: number;
    deletedTokens: number;
}>;
export declare function eraseAccountStorage(env: Env, payload: StorageErasureInput): Promise<{
    workflows: {
        auditTerminated: number;
        rankTerminated: number;
        aiVisibilityTerminated: number;
        localRankTerminated: number;
    };
    durableObjects: {
        retiredChats: number;
        auditScratchpads: number;
    };
    kv: {
        auditProgress: number;
        oauthGrants: number;
        oauthTokens: number;
    };
    r2Objects: number;
    aiVisibilityObjects: number;
    searchConsoleCacheObjects: number;
    siteAuditObjects: number;
    googleRevocations: GoogleRevocationResult[];
}>;
export {};
