export declare function enqueueSearchNotifications(env: Pick<Env, "SEARCH_NOTIFICATIONS_WORKFLOW">, now: Date): Promise<void>;
export declare enum SearchQuota {
    Daily = "daily",
    Temporary = "temporary"
}
export declare function processSearchBatch(endDate: string, after: string | undefined, scheduledAt: number, through?: string): Promise<{
    checked: number;
    advanced: number;
    events: number;
    failed: number;
    lastClaimed: string;
    more: boolean;
    quota: null;
}>;
