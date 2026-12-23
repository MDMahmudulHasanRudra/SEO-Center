import type { InferInsertModel } from "drizzle-orm";
import { rankTrackingConfigs, rankTrackingKeywords } from "@/db/schema";
import type { RankTrackingSkipReason } from "@/shared/rank-tracking";
import { getKeywordsForConfig, getTopKeywordsForProject, addKeywordsToConfig, removeKeywordsFromConfig, setKeywordsPinned, updateKeywordMetrics, getKeywordCountsForConfigs } from "./keywordQueries";
import { getLatestSnapshotsForKeywords, getBestPositionsForKeywords, getSnapshotsBeforeDate, getEarliestSnapshotsForKeywords, getEarliestSnapshotsSince, getKeywordHistory, getConfigTrend, getPositionMatrix } from "./snapshotQueries";
import { tryCreateRun, updateRun, getRunById, getLatestRunForConfig, getActiveRunForConfig, getConfigIdsWithActiveRun, getTaskUnitsInFlight, insertSnapshots, upsertSnapshots, updateSnapshotUrls, deleteNotFoundSnapshots, getSnapshotsForRun } from "./runQueries";
declare function getConfigsForProject(projectId: string): Promise<{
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
}[]>;
declare function getConfigById({ configId, projectId, }: {
    configId: string;
    projectId: string;
}): Promise<{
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
declare function getConfigByProjectDomainMarket(projectId: string, domain: string, locationCode: number, languageCode: string, locationName: string | null): Promise<{
    id: string;
    isActive: boolean;
    keywordIds: string;
}>;
declare function createConfig(data: InferInsertModel<typeof rankTrackingConfigs>): Promise<void>;
declare function createConfigWithKeywords(data: InferInsertModel<typeof rankTrackingConfigs>, keywords: (typeof rankTrackingKeywords.$inferInsert)[]): Promise<void>;
declare function updateConfig(configId: string, projectId: string, data: Partial<InferInsertModel<typeof rankTrackingConfigs>> & {
    reactivation?: {
        domain: string;
        keywordIds: string;
    };
}): Promise<void>;
declare function reactivateConfigWithKeywords(configId: string, projectId: string, data: Partial<InferInsertModel<typeof rankTrackingConfigs>>, keywords: (typeof rankTrackingKeywords.$inferInsert)[]): Promise<void>;
declare function getDueConfigsWithOrganization(nowIso: string): Promise<{
    id: string;
    projectId: string;
    domain: string;
    locationCode: number;
    languageCode: string;
    locationName: string | null;
    devices: "both" | "desktop" | "mobile";
    serpDepth: number;
    scheduleInterval: "daily" | "manual" | "monthly" | "weekly";
    nextCheckAt: string | null;
    organizationId: string;
}[]>;
/**
 * Conditionally advance a due config's schedule, returning false when the
 * config changed underneath us (manual edit, deactivation).
 *
 * `next_check_at` equality is the compare-and-set token. `schedule_interval` is
 * deliberately absent from the predicate: every schedule edit rewrites
 * `next_check_at` (updateConfig recomputes it, or nulls it for "manual"), so
 * the timestamp check already detects interval changes.
 *
 * `lastSkipReason` is written only when the caller passes it — the restore
 * path omits it so it can't clobber a reason the blocking run just wrote.
 */
declare function claimDueConfig(input: {
    configId: string;
    projectId: string;
    observedNextCheckAt: string;
    nextCheckAt: string;
    lastSkipReason?: RankTrackingSkipReason | null;
}): Promise<boolean>;
declare function getConfigSummaries(projectId: string): Promise<{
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
    keywordCount: number;
    lastRunCompletedAt: string | null;
    lastRunIncomplete: boolean;
    checkRunning: boolean;
}[]>;
export declare const RankTrackingRepository: {
    getConfigsForProject: typeof getConfigsForProject;
    getConfigById: typeof getConfigById;
    getConfigByProjectDomainMarket: typeof getConfigByProjectDomainMarket;
    createConfig: typeof createConfig;
    createConfigWithKeywords: typeof createConfigWithKeywords;
    updateConfig: typeof updateConfig;
    reactivateConfigWithKeywords: typeof reactivateConfigWithKeywords;
    getDueConfigsWithOrganization: typeof getDueConfigsWithOrganization;
    claimDueConfig: typeof claimDueConfig;
    tryCreateRun: typeof tryCreateRun;
    updateRun: typeof updateRun;
    getRunById: typeof getRunById;
    getLatestRunForConfig: typeof getLatestRunForConfig;
    getActiveRunForConfig: typeof getActiveRunForConfig;
    getConfigIdsWithActiveRun: typeof getConfigIdsWithActiveRun;
    getTaskUnitsInFlight: typeof getTaskUnitsInFlight;
    insertSnapshots: typeof insertSnapshots;
    upsertSnapshots: typeof upsertSnapshots;
    updateSnapshotUrls: typeof updateSnapshotUrls;
    deleteNotFoundSnapshots: typeof deleteNotFoundSnapshots;
    getSnapshotsForRun: typeof getSnapshotsForRun;
    getKeywordsForConfig: typeof getKeywordsForConfig;
    getTopKeywordsForProject: typeof getTopKeywordsForProject;
    addKeywordsToConfig: typeof addKeywordsToConfig;
    removeKeywordsFromConfig: typeof removeKeywordsFromConfig;
    setKeywordsPinned: typeof setKeywordsPinned;
    updateKeywordMetrics: typeof updateKeywordMetrics;
    getKeywordCountsForConfigs: typeof getKeywordCountsForConfigs;
    getConfigSummaries: typeof getConfigSummaries;
    getLatestSnapshotsForKeywords: typeof getLatestSnapshotsForKeywords;
    getBestPositionsForKeywords: typeof getBestPositionsForKeywords;
    getSnapshotsBeforeDate: typeof getSnapshotsBeforeDate;
    getEarliestSnapshotsForKeywords: typeof getEarliestSnapshotsForKeywords;
    getEarliestSnapshotsSince: typeof getEarliestSnapshotsSince;
    getKeywordHistory: typeof getKeywordHistory;
    getConfigTrend: typeof getConfigTrend;
    getPositionMatrix: typeof getPositionMatrix;
};
export {};
