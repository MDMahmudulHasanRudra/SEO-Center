import type { BillingCustomerContext } from "@/server/billing/subscription";
import { type LocalCheckTrigger, LocalPointStatus, LocalScanStatus } from "@/shared/local-seo";
import { type LocalPointRow, type LocalTrackerRow } from "../repositories/LocalSeoRepository";
/** Builds the check, per-keyword scan, and grid-point rows for a new check. */
export declare function buildLocalCheckPayload(projectId: string, tracker: LocalTrackerRow, keywords: {
    id: string;
}[], checkId: string, trigger: LocalCheckTrigger): {
    check: {
        completedAt: string | null;
        createdAt: string;
        error: string | null;
        id: string;
        projectId: string;
        status: LocalScanStatus;
        trackerId: string;
        trigger: LocalCheckTrigger;
    };
    scans: {
        id: `${string}-${string}-${string}-${string}-${string}`;
        checkId: string;
        projectId: string;
        trackerId: string;
        keywordId: string;
        status: LocalScanStatus;
        error: null;
        createdAt: string;
        completedAt: null;
    }[];
    points: {
        row: number;
        col: number;
        latitude: number;
        longitude: number;
        id: `${string}-${string}-${string}-${string}-${string}`;
        scanId: `${string}-${string}-${string}-${string}-${string}`;
        status: LocalPointStatus;
    }[];
};
export declare function prepareLocalCheck(projectId: string, checkId: string): Promise<{
    trigger: LocalCheckTrigger;
    tracker: {
        id: string;
        projectId: string;
        title: string;
        address: string | null;
        cid: string | null;
        placeId: string | null;
        latitude: number;
        longitude: number;
        gridSize: number;
        spacingKm: number;
        languageCode: string;
        scheduleInterval: "daily" | "manual" | "monthly" | "weekly";
        nextCheckAt: string | null;
        lastSkipReason: string | null;
        createdAt: string;
    };
    plans: {
        scanId: string;
        tracker: {
            id: string;
            projectId: string;
            title: string;
            address: string | null;
            cid: string | null;
            placeId: string | null;
            latitude: number;
            longitude: number;
            gridSize: number;
            spacingKm: number;
            languageCode: string;
            scheduleInterval: "daily" | "manual" | "monthly" | "weekly";
            nextCheckAt: string | null;
            lastSkipReason: string | null;
            createdAt: string;
        };
        keyword: string;
        points: {
            id: string;
            scanId: string;
            row: number;
            col: number;
            latitude: number;
            longitude: number;
            status: LocalPointStatus;
            rank: number | null;
            resultsCount: number | null;
            error: string | null;
            collectedAt: string | null;
        }[];
    }[];
}>;
type LocalScanPlan = Awaited<ReturnType<typeof prepareLocalCheck>>["plans"][number];
export type LocalQueuedPoint = {
    pointId: string;
    scanId: string;
    keyword: string;
    latitude: number;
    longitude: number;
};
export type LocalPendingTask = {
    pointId: string;
    scanId: string;
    taskId: string;
};
/** Runs one paid live search per point and saves each point as it returns. */
export declare function searchLocalPoints(plan: LocalScanPlan, points: LocalPointRow[], customer: BillingCustomerContext): Promise<void>;
export type LocalQueuedPostResult = {
    status: "ok";
    tasks: LocalPendingTask[];
    rejectedPointIds: string[];
} | {
    status: "insufficient_credits";
};
/**
 * Posts one standard-queue batch of Maps tasks (up to 100 points across
 * keywords) for a scheduled check. Performs no DB writes so a transient DB
 * error can never discard paid task IDs; callers mark `rejectedPointIds` in a
 * separate retryable step. Returns a typed credit refusal before the Workflow
 * step boundary can strip the error code.
 */
export declare function postLocalQueuedBatch(tracker: LocalTrackerRow, points: LocalQueuedPoint[], customer: BillingCustomerContext): Promise<LocalQueuedPostResult>;
/**
 * Polls pending standard-queue Maps tasks in waves of six, saving completed
 * points and returning the tasks still in progress.
 */
export declare function collectLocalQueuedRound(tracker: LocalTrackerRow, tasks: LocalPendingTask[]): Promise<LocalPendingTask[]>;
export declare function failLocalPoints(points: {
    id: string;
}[], error?: string): Promise<void>;
export declare function finalizeLocalCheck(projectId: string, checkId: string, error?: string, options?: {
    preservePendingTimeout?: boolean;
}): Promise<void>;
export {};
