import type { z } from "zod";
import type { ComparePeriod } from "@/types/schemas/rank-tracking-search";
import type { getConfigTrendSchema, RankTrackingRow } from "@/types/schemas/rank-tracking";
export declare function getLatestResults(configId: string, projectId: string, comparePeriod?: ComparePeriod, { activeOnly }?: {
    activeOnly?: boolean | undefined;
}): Promise<{
    rows: RankTrackingRow[];
    run: {
        id: string;
        lastCheckedAt: string | null;
        completedAt: string | null;
        status: "pending" | "running" | "completed" | "failed";
        errorMessage: string | null;
    } | null;
}>;
export declare function requireConfig(configId: string, projectId: string, activeOnly?: boolean): Promise<{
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
export declare function loadRankConfigTrend(data: z.infer<typeof getConfigTrendSchema>, { activeOnly }?: {
    activeOnly?: boolean | undefined;
}): Promise<{
    runId: string;
    checkedAt: string;
    top3: number;
    top4to10: number;
    top11to20: number;
    notRanking: number;
    notChecked: number;
}[]>;
