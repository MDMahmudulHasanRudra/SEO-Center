/** What the project's team did in OpenSEO since `sinceDate` (YYYY-MM-DD,
 *  which sorts before any timestamp on that day in both dialects), counted
 *  per day. */
declare function getActivity(projectId: string, sinceDate: string): Promise<{
    audits: number;
    pagesCrawled: number;
    rankChecks: number;
    aiChecks: number;
    reports: number;
    savedKeywords: number;
    /** Actions per day, for the days that had any. */
    days: {
        [k: string]: number;
    };
}>;
declare function hasSeen(userId: string): Promise<boolean>;
declare function markSeen(userId: string, organizationId: string): Promise<void>;
export declare const WrappedRepository: {
    getActivity: typeof getActivity;
    hasSeen: typeof hasSeen;
    markSeen: typeof markSeen;
};
export {};
