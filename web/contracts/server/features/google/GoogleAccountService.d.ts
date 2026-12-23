type AccountInput = {
    userId: string;
    provider: "gsc" | "ga4";
    accountId: string;
};
declare function getRemovalImpact(input: AccountInput): Promise<{
    projectCount: number;
}>;
declare function remove(input: AccountInput): Promise<{
    removed: true;
}>;
/**
 * Deletes (and revokes) Search Console / Analytics grants that no project
 * uses. The grace period covers the gap between linking a Google account and
 * picking a site or property for it.
 */
declare function purgeUnusedGrants(updatedBefore: Date, deadline?: number): Promise<number>;
/**
 * A member leaving an organization takes their Google grant with them: the
 * organization's Search Console and GA4 mappings read their account, not the
 * organization's, so they stop, along with the data cached from them.
 */
declare function disconnectMember(userId: string, organizationId: string): Promise<void>;
export declare const GoogleAccountService: {
    getRemovalImpact: typeof getRemovalImpact;
    remove: typeof remove;
    disconnectMember: typeof disconnectMember;
    purgeUnusedGrants: typeof purgeUnusedGrants;
};
export {};
