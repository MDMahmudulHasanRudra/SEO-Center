import { type LocalSkipReason } from "@/shared/local-seo";
export declare function listDueTrackersWithOrganization(nowIso: string): Promise<{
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
    organizationId: string;
}[]>;
/**
 * Conditionally advance a due tracker's schedule, returning false when the
 * tracker changed concurrently (schedule edit, manual toggle, deletion).
 * `lastSkipReason` is written only when passed so the restore path can't
 * overwrite a reason written by another path.
 */
export declare function claimDueTracker(input: {
    trackerId: string;
    projectId: string;
    observedNextCheckAt: string;
    nextCheckAt: string;
    lastSkipReason?: LocalSkipReason | null;
}): Promise<boolean>;
export declare function getKeywordCountsForTrackers(trackerIds: string[]): Promise<Map<string, number>>;
/** Marks pending points failed in bounded IN-clause updates (safe for D1 bind limits). */
export declare function failPointsByIds(pointIds: string[], error: string): Promise<void>;
/** Records a skip reason only while the tracker is still scheduled. */
export declare function recordScheduledSkipReason(projectId: string, trackerId: string, reason: LocalSkipReason): Promise<void>;
