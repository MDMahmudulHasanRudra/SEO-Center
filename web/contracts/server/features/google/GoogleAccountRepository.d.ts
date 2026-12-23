type AccountInput = {
    userId: string;
    provider: "gsc" | "ga4";
    accountId: string;
};
declare function getRemovalImpact(input: AccountInput): Promise<{
    projectCount: number;
}>;
declare function remove(input: AccountInput): Promise<void>;
declare function listGscProjectIds(input: AccountInput): Promise<string[]>;
/** Search Console / Analytics grants no project uses, last touched before the cutoff. */
declare function listUnusedGrants(updatedBefore: Date, limit: number): Promise<{
    id: string;
    userId: string;
    providerId: string;
    accountId: string;
}[]>;
/** Deletes the grant unless a project started using it since it was listed. */
declare function deleteUnusedGrant(id: string): Promise<boolean>;
/** Whether any OpenSEO user still stores a data grant for this Google account. */
declare function hasDataGrantsForGoogleAccount(accountId: string): Promise<boolean>;
/**
 * Drops the organization's Search Console and GA4 mappings that read through
 * a member's own Google grants, and returns the Search Console projects whose
 * cached data came from them. Their other organizations keep theirs.
 */
declare function removeMemberConnections(userId: string, organizationId: string): Promise<string[]>;
export declare const GoogleAccountRepository: {
    getRemovalImpact: typeof getRemovalImpact;
    remove: typeof remove;
    removeMemberConnections: typeof removeMemberConnections;
    listGscProjectIds: typeof listGscProjectIds;
    listUnusedGrants: typeof listUnusedGrants;
    deleteUnusedGrant: typeof deleteUnusedGrant;
    hasDataGrantsForGoogleAccount: typeof hasDataGrantsForGoogleAccount;
};
export {};
