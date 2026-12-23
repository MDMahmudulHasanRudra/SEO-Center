import { z } from "zod";
import { type BillingCustomerContext } from "@/server/billing/subscription";
import { LocalCheckTrigger } from "@/shared/local-seo";
import { type createLocalTrackerSchema, type startLocalCheckSchema, type updateLocalKeywordsSchema, type updateLocalSettingsSchema } from "@/types/schemas/local-seo";
/** The Google Maps listings matching a business name in a city, so the user
 *  can pick their branch of a chain. */
declare function lookupBusiness(projectId: string, query: string, locationName: string, languageCode: string, customer: BillingCustomerContext): Promise<{
    business: {
        title: string;
        cid: string | null;
        placeId: string | null;
        address: string | null;
        latitude: number;
        longitude: number;
    };
    category: string | null;
    rating: number | null;
    reviews: number | null;
    suggestedKeywords: string[];
}[]>;
declare function createTracker(input: z.infer<typeof createLocalTrackerSchema>, languageCode: string): Promise<{
    title: string;
    cid: string | null;
    placeId: string | null;
    address: string | null;
    latitude: number;
    longitude: number;
    id: `${string}-${string}-${string}-${string}-${string}`;
    projectId: string;
    gridSize: 3 | 5;
    spacingKm: number;
    languageCode: string;
    scheduleInterval: "daily" | "manual" | "monthly" | "weekly";
    nextCheckAt: string | null;
    lastSkipReason: null;
    createdAt: string;
}>;
declare function getTracker(projectId: string, trackerId: string): Promise<{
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
    keywords: {
        id: string;
        trackerId: string;
        keyword: string;
        archivedAt: string | null;
    }[];
    checks: {
        completedAt: string | null;
        createdAt: string;
        error: string | null;
        id: string;
        projectId: string;
        status: import("@/shared/local-seo").LocalScanStatus;
        trackerId: string;
        trigger: LocalCheckTrigger;
    }[];
    scans: {
        id: string;
        checkId: string;
        projectId: string;
        trackerId: string;
        keywordId: string;
        status: import("@/shared/local-seo").LocalScanStatus;
        error: string | null;
        createdAt: string;
        completedAt: string | null;
        summary: {
            total: number;
            completed: number;
            found: number;
            top3: number;
            top3Percent: number | null;
            averageRank: number | null;
        } | undefined;
    }[];
    estimate: {
        costCredits: number;
        costUsd: number;
        keywords: number;
        points: number;
        searches: number;
    };
}>;
/** The tracker's check that is still running, per its workflow. */
export declare function getRunningLocalCheck(projectId: string, trackerId: string): Promise<{
    id: string;
    projectId: string;
    trackerId: string;
    trigger: LocalCheckTrigger;
    status: import("@/shared/local-seo").LocalScanStatus;
    error: string | null;
    createdAt: string;
    completedAt: string | null;
} | null>;
/** In-flight checks use the area, but never read the schedule. */
declare function updateSettings(input: z.infer<typeof updateLocalSettingsSchema>): Promise<void>;
/**
 * Whether the tracker was deleted: false, with nothing deleted, while a check
 * is running. The list this is called from cannot know about the check, so it
 * gets an answer to explain instead of an error code.
 */
declare function deleteTracker(projectId: string, trackerId: string): Promise<boolean>;
declare function updateKeywords(input: z.infer<typeof updateLocalKeywordsSchema>): Promise<void>;
declare function startCheck(input: z.infer<typeof startLocalCheckSchema>, customer: BillingCustomerContext): Promise<{
    completedAt: string | null;
    createdAt: string;
    error: string | null;
    id: string;
    projectId: string;
    status: import("@/shared/local-seo").LocalScanStatus;
    trackerId: string;
    trigger: LocalCheckTrigger;
}>;
declare function getScan(projectId: string, scanId: string): Promise<{
    scan: {
        id: string;
        checkId: string;
        projectId: string;
        trackerId: string;
        keywordId: string;
        status: import("@/shared/local-seo").LocalScanStatus;
        error: string | null;
        createdAt: string;
        completedAt: string | null;
    };
    points: {
        id: string;
        scanId: string;
        row: number;
        col: number;
        latitude: number;
        longitude: number;
        status: import("@/shared/local-seo").LocalPointStatus;
        rank: number | null;
        resultsCount: number | null;
        error: string | null;
        collectedAt: string | null;
    }[];
    results: {
        pointId: string;
        id: string;
        title: string;
        cid: string | null;
        placeId: string | null;
        address: string | null;
        rating: number | null;
        reviews: number | null;
        rank: number;
    }[];
}>;
export declare const LocalSeoService: {
    listTrackers: (projectId: string) => Promise<{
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
    }[]>;
    lookupBusiness: typeof lookupBusiness;
    createTracker: typeof createTracker;
    getTracker: typeof getTracker;
    updateSettings: typeof updateSettings;
    deleteTracker: typeof deleteTracker;
    updateKeywords: typeof updateKeywords;
    startCheck: typeof startCheck;
    getScan: typeof getScan;
    getScanPoints: (projectId: string, scanIds: string[]) => Promise<{
        scanId: string;
        row: number;
        col: number;
        latitude: number;
        longitude: number;
        status: import("@/shared/local-seo").LocalPointStatus;
        rank: number | null;
    }[]>;
};
export {};
