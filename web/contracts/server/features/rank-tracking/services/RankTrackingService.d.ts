import type { BillingCustomerContext } from "@/server/billing/subscription";
import type { RankCheckScheduleTime, RankTrackingConfig, RankCheckTriggerResult } from "@/types/schemas/rank-tracking";
import { requireRankCheckAccess } from "./RankTrackingKeywordService";
type CreateConfigInput = {
    projectId: string;
    projectMarket: {
        locationCode: number;
        languageCode: string;
    };
    domain: string;
    locationCode?: number;
    languageCode?: string;
    locationName?: string;
    devices?: RankTrackingConfig["devices"];
    serpDepth: number;
    scheduleInterval?: RankTrackingConfig["scheduleInterval"];
    scheduleTime?: RankCheckScheduleTime;
};
declare function createConfig(input: CreateConfigInput): Promise<{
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
declare function createConfigWithCopiedKeywords(input: CreateConfigInput & {
    copyKeywordsFrom?: {
        configId: string;
        organizationId: string;
    };
}): Promise<{
    config: {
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
    };
    copiedKeywords: number;
    overLimit: {
        limit: number;
        notAdded: number;
    } | undefined;
}>;
declare function updateConfig(configId: string, projectId: string, input: {
    domain?: string;
    locationCode?: number;
    languageCode?: string;
    locationName?: string | null;
    devices?: RankTrackingConfig["devices"];
    serpDepth?: number;
    scheduleInterval?: RankTrackingConfig["scheduleInterval"];
    scheduleTime?: RankCheckScheduleTime;
    isActive?: boolean;
}): Promise<void>;
declare function triggerCheck(input: {
    configId: string;
    projectId: string;
    billingCustomer: BillingCustomerContext;
    keywordIds?: string[];
    maxCostCredits?: number;
}): Promise<RankCheckTriggerResult>;
declare function triggerAutoCheck(input: {
    configId: string;
    projectId: string;
    billingCustomer: BillingCustomerContext;
    keywordIds?: string[];
}): Promise<RankCheckTriggerResult | {
    ok: false;
    reason: "scheduled_soon" | "no_keywords";
}>;
declare function getLatestRun(configId: string, projectId: string): Promise<{
    id: string;
    status: "completed" | "failed" | "pending" | "running";
    keywordsTotal: number;
    keywordsChecked: number;
    isSubsetRun: boolean;
    errorMessage: string | null;
    startedAt: string;
    completedAt: string | null;
    isDelayed: boolean;
    maybeStale: boolean;
    staleReason: string | null;
} | null>;
/**
 * The project's trackers, oldest first, except that the project's own site
 * comes first when it has a tracker: it is the one a reader expects to see.
 */
declare function getConfigs(projectId: string, projectDomain: string | null): Promise<{
    id: string;
    projectId: string;
    domain: string;
    locationCode: number;
    languageCode: string;
    devices: "both" | "desktop" | "mobile";
    scheduleInterval: "daily" | "manual" | "monthly" | "weekly";
    locationName: string | null;
    isActive: boolean;
    lastCheckedAt: string | null;
    nextCheckAt: string | null;
    lastSkipReason: string | null;
    createdAt: string;
    serpDepth: number;
    scheduledCheckQueued: boolean;
}[]>;
declare function getTracker(configId: string, projectId: string): Promise<{
    config: {
        id: string;
        projectId: string;
        domain: string;
        locationCode: number;
        languageCode: string;
        devices: "both" | "desktop" | "mobile";
        scheduleInterval: "daily" | "manual" | "monthly" | "weekly";
        locationName: string | null;
        isActive: boolean;
        lastCheckedAt: string | null;
        nextCheckAt: string | null;
        lastSkipReason: string | null;
        createdAt: string;
        serpDepth: number;
    };
    results: {
        rows: import("@/types/schemas/rank-tracking").RankTrackingRow[];
        run: {
            id: string;
            lastCheckedAt: string | null;
            completedAt: string | null;
            status: "pending" | "running" | "completed" | "failed";
            errorMessage: string | null;
        } | null;
    };
}>;
/**
 * Position history for one device over a tracker's last `runLimit` completed
 * full runs, plus the keywords it currently tracks so callers can name rows.
 */
declare function getPositionHistory(input: {
    configId: string;
    projectId: string;
    /** Defaults to desktop, or mobile for a mobile-only tracker. */
    device?: "desktop" | "mobile";
    runLimit: number;
}): Promise<{
    config: {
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
    };
    device: "desktop" | "mobile";
    keywords: {
        id: string;
        configId: string;
        keyword: string;
        matchCase: boolean;
        searchVolume: number | null;
        keywordDifficulty: number | null;
        cpc: number | null;
        metricsFetchedAt: string | null;
        pinnedAt: string | null;
        createdAt: string;
    }[];
    cells: {
        runId: string;
        checkedAt: string;
        trackingKeywordId: string;
        position: number | null;
        checked: boolean;
    }[];
}>;
export declare const RankTrackingService: {
    createConfig: typeof createConfig;
    createConfigWithCopiedKeywords: typeof createConfigWithCopiedKeywords;
    updateConfig: typeof updateConfig;
    addKeywords: (tracker: {
        configId: string;
        projectId: string;
        organizationId: string;
    }, keywords: string[], approval: {
        kind: "direct_user_action";
    } | {
        kind: "credit_ceiling";
        maxEstimatedScheduledCheckCredits?: number;
    }, matchCase?: boolean) => Promise<{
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
    removeKeywords: (configId: string, projectId: string, keywordIds: string[]) => Promise<{
        removed: number;
        removedIds: string[];
    }>;
    triggerCheck: typeof triggerCheck;
    triggerAutoCheck: typeof triggerAutoCheck;
    getLatestRun: typeof getLatestRun;
    estimateCost: (configId: string, projectId: string, organizationId: string, additionalKeywords?: readonly string[], requestedSchedule?: "daily" | "weekly" | "monthly") => Promise<{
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
    refreshKeywordMetrics: (configId: string, projectId: string, billingCustomer: BillingCustomerContext) => Promise<{
        updated: number;
    }>;
    getConfigs: typeof getConfigs;
    getTracker: typeof getTracker;
    getPositionHistory: typeof getPositionHistory;
    requireRankCheckAccess: typeof requireRankCheckAccess;
};
export {};
