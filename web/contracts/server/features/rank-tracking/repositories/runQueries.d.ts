import type { InferInsertModel } from "drizzle-orm";
import { rankCheckRuns, rankSnapshots } from "@/db/schema";
/**
 * Try to insert a new pending run. Returns true when inserted, or false if blocked
 * by the partial unique index on (config_id) WHERE status IN ('pending',
 * 'running') — i.e. another active run exists for this config.
 *
 * This is how duplicate-trigger protection is enforced: the DB rejects the
 * second insert rather than a separate lock table.
 */
export declare function tryCreateRun(data: {
    id: string;
    configId: string;
    projectId: string;
    keywordsTotal: number;
    isSubsetRun?: boolean;
}): Promise<boolean>;
/**
 * Updates a run that is still pending or running, and reports whether it did.
 * A completed or failed run is final: the stale-run cleanup and the workflow
 * can race, and the loser must not bring a finished run back to life.
 */
export declare function updateRun(runId: string, data: Partial<InferInsertModel<typeof rankCheckRuns>>): Promise<boolean>;
export declare function getRunById(runId: string): Promise<{
    id: string;
    configId: string;
    projectId: string;
    status: "completed" | "failed" | "pending" | "running";
    keywordsTotal: number;
    keywordsChecked: number;
    isSubsetRun: boolean;
    errorMessage: string | null;
    startedAt: string;
    completedAt: string | null;
}>;
export declare function getLatestRunForConfig(configId: string): Promise<{
    id: string;
    configId: string;
    projectId: string;
    status: "completed" | "failed" | "pending" | "running";
    keywordsTotal: number;
    keywordsChecked: number;
    isSubsetRun: boolean;
    errorMessage: string | null;
    startedAt: string;
    completedAt: string | null;
}>;
/**
 * Returns the currently active (pending or running) run for a config, if any.
 * At most one such row exists, enforced by the partial unique index.
 */
export declare function getActiveRunForConfig(configId: string): Promise<{
    id: string;
    configId: string;
    projectId: string;
    status: "completed" | "failed" | "pending" | "running";
    keywordsTotal: number;
    keywordsChecked: number;
    isSubsetRun: boolean;
    errorMessage: string | null;
    startedAt: string;
    completedAt: string | null;
}>;
/** The project's configs with a pending or running check. */
export declare function getConfigIdsWithActiveRun(projectId: string): Promise<Set<string>>;
/**
 * Task units (keywords × devices) of every check still pending or running,
 * across all organizations. Runs started before `since` are left out: a stuck
 * run stays "running" until its tracker is checked again.
 */
export declare function getTaskUnitsInFlight(since: Date): Promise<number>;
export declare function insertSnapshots(snapshots: Array<Omit<InferInsertModel<typeof rankSnapshots>, "id" | "checkedAt">>): Promise<void>;
/** Insert snapshots, replacing the result of any already saved for the pair. */
export declare function upsertSnapshots(snapshots: Array<Omit<InferInsertModel<typeof rankSnapshots>, "id" | "checkedAt">>): Promise<void>;
/** Replace the ranking URL of saved snapshots. */
export declare function updateSnapshotUrls(updates: Array<{
    id: number;
    url: string;
}>): Promise<void>;
/**
 * Delete "not found" snapshots, matched by run/keyword/device. A row that holds
 * a position is left alone.
 */
export declare function deleteNotFoundSnapshots(keys: Array<{
    runId: string;
    trackingKeywordId: string;
    device: "desktop" | "mobile";
}>): Promise<void>;
export declare function getSnapshotsForRun(runId: string): Promise<{
    id: number;
    runId: string;
    trackingKeywordId: string;
    keyword: string;
    device: "desktop" | "mobile";
    position: number | null;
    url: string | null;
    serpFeatures: string | null;
    checkedAt: string;
}[]>;
