/** They own a workspace other people still use. */
type Blocker = {
    kind: "shared_workspace";
    organizationName: string;
    otherMemberCount: number;
};
declare function getStatus(input: {
    userId: string;
    headers: Headers;
}): Promise<{
    blockers: Blocker[];
    billingToStop: {
        organizationName: string;
        renewingPlan: boolean;
        autoReload: boolean;
    }[];
    signedInRecently: boolean;
    deletionDelayDays: number;
}>;
/**
 * Schedules the account for deletion and signs it out everywhere. Sign-in
 * stays blocked until the cron erases it; support can cancel by deleting the
 * request row.
 */
declare function requestDeletion(input: {
    userId: string;
    userEmail: string;
    confirmEmail: string;
    headers: Headers;
}): Promise<{
    deleteAfter: string;
}>;
/** Daily cron body: erases every account whose waiting period is over. */
declare function runDueDeletions(): Promise<{
    erased: number;
    failed: number;
    overdue: number;
}>;
export declare const AccountDeletionService: {
    getStatus: typeof getStatus;
    requestDeletion: typeof requestDeletion;
    runDueDeletions: typeof runDueDeletions;
};
export {};
