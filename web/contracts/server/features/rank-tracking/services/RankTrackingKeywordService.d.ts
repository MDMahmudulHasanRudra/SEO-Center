import { type BillingCustomerContext } from "@/server/billing/subscription";
declare function addKeywords(tracker: {
    configId: string;
    projectId: string;
    organizationId: string;
}, keywords: string[], approval: {
    kind: "direct_user_action";
} | {
    kind: "credit_ceiling";
    maxEstimatedScheduledCheckCredits?: number;
}, matchCase?: boolean): Promise<{
    added: number;
    addedIds: string[];
    scheduledEstimate: {
        scheduleInterval: "daily" | "monthly" | "weekly";
        costUsd: number;
        costCredits: number;
        checksPerMonth: number;
        monthlyCostUsd: number;
        monthlyCostCredits: number;
    } | undefined;
    overLimit: {
        limit: number;
        notAdded: number;
    } | undefined;
}>;
declare function removeKeywords(configId: string, projectId: string, keywordIds: string[]): Promise<{
    removed: number;
    removedIds: string[];
}>;
declare function setKeywordsPinned(configId: string, projectId: string, keywordIds: string[], pinned: boolean): Promise<{
    updated: number;
    updatedIds: string[];
}>;
declare function estimateCost(configId: string, projectId: string, organizationId: string, additionalKeywords?: readonly string[], requestedSchedule?: "daily" | "weekly" | "monthly"): Promise<{
    costUsd: number;
    costCredits: number;
    keywordCount: number;
    devicesCount: number;
    totalChecks: number;
    existingKeywordCount: number;
    additionalKeywordCount: number;
    scheduledEstimate: {
        scheduleInterval: "daily" | "monthly" | "weekly";
        costUsd: number;
        costCredits: number;
        checksPerMonth: number;
        monthlyCostUsd: number;
        monthlyCostCredits: number;
    } | undefined;
}>;
declare function previewCost(input: {
    projectId: string;
    configId?: string;
    locationCode: number;
    devices: "desktop" | "mobile" | "both";
    serpDepth: number;
}): Promise<{
    keywordCount: number;
    perCheck: number;
    perScheduledCheck: number;
}>;
export declare function getValidatedConfig(configId: string, projectId: string): Promise<{
    id: string;
    projectId: string;
    domain: string;
    locationCode: number;
    languageCode: string;
    devices: "both" | "desktop" | "mobile";
    serpDepth: number;
    scheduleInterval: "daily" | "manual" | "monthly" | "weekly";
    locationName: string | null;
    isActive: boolean;
    lastCheckedAt: string | null;
    nextCheckAt: string | null;
    lastSkipReason: string | null;
    createdAt: string;
}>;
declare function prepareCopiedKeywords(input: {
    sourceConfigId: string;
    targetConfigId: string;
    targetLanguageCode: string;
    projectId: string;
    organizationId: string;
    loadExistingTargetKeywords: boolean;
}): Promise<{
    rows: {
        configId: string;
        cpc?: number | null | undefined;
        createdAt?: string | undefined;
        id: string;
        keyword: string;
        keywordDifficulty?: number | null | undefined;
        matchCase?: boolean | undefined;
        metricsFetchedAt?: string | null | undefined;
        pinnedAt?: string | null | undefined;
        searchVolume?: number | null | undefined;
    }[];
    overLimit: {
        limit: number;
        notAdded: number;
    } | undefined;
}>;
export declare function requireRankCheckAccess(organizationId: string): Promise<void>;
declare function refreshKeywordMetrics(configId: string, projectId: string, billingCustomer: BillingCustomerContext): Promise<{
    updated: number;
}>;
export declare const RankTrackingKeywordService: {
    previewCost: typeof previewCost;
    addKeywords: typeof addKeywords;
    prepareCopiedKeywords: typeof prepareCopiedKeywords;
    removeKeywords: typeof removeKeywords;
    setKeywordsPinned: typeof setKeywordsPinned;
    estimateCost: typeof estimateCost;
    refreshKeywordMetrics: typeof refreshKeywordMetrics;
};
export {};
