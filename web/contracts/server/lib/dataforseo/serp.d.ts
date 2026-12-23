import { z } from "zod";
import { type DataforseoApiResponse } from "@/server/lib/dataforseo/envelope";
import { type RankCheckTaskOutcome } from "@/server/lib/serp-results";
export declare const SERP_ANALYSIS_DEPTH = 10;
export declare const serpSnapshotItemSchema: z.ZodPipe<z.ZodObject<{
    type: z.ZodString;
    rank_group: z.ZodOptional<z.ZodNullable<z.ZodNumber>>;
    rank_absolute: z.ZodOptional<z.ZodNullable<z.ZodNumber>>;
    domain: z.ZodOptional<z.ZodNullable<z.ZodString>>;
    title: z.ZodOptional<z.ZodNullable<z.ZodString>>;
    url: z.ZodOptional<z.ZodNullable<z.ZodString>>;
    description: z.ZodOptional<z.ZodNullable<z.ZodString>>;
    breadcrumb: z.ZodOptional<z.ZodNullable<z.ZodString>>;
    etv: z.ZodOptional<z.ZodNullable<z.ZodNumber>>;
    estimated_paid_traffic_cost: z.ZodOptional<z.ZodNullable<z.ZodNumber>>;
    backlinks_info: z.ZodOptional<z.ZodNullable<z.ZodObject<{
        referring_domains: z.ZodOptional<z.ZodNullable<z.ZodNumber>>;
        backlinks: z.ZodOptional<z.ZodNullable<z.ZodNumber>>;
    }, z.core.$loose>>>;
    rank_changes: z.ZodOptional<z.ZodNullable<z.ZodObject<{
        previous_rank_absolute: z.ZodOptional<z.ZodNullable<z.ZodNumber>>;
        is_new: z.ZodOptional<z.ZodNullable<z.ZodBoolean>>;
        is_up: z.ZodOptional<z.ZodNullable<z.ZodBoolean>>;
        is_down: z.ZodOptional<z.ZodNullable<z.ZodBoolean>>;
    }, z.core.$loose>>>;
}, z.core.$loose>, z.ZodTransform<{
    [x: string]: unknown;
    type: string;
    rank_group?: number | null | undefined;
    rank_absolute?: number | null | undefined;
    domain?: string | null | undefined;
    title?: string | null | undefined;
    url?: string | null | undefined;
    description?: string | null | undefined;
    breadcrumb?: string | null | undefined;
    etv?: number | null | undefined;
    estimated_paid_traffic_cost?: number | null | undefined;
    backlinks_info?: {
        [x: string]: unknown;
        referring_domains?: number | null | undefined;
        backlinks?: number | null | undefined;
    } | null | undefined;
    rank_changes?: {
        [x: string]: unknown;
        previous_rank_absolute?: number | null | undefined;
        is_new?: boolean | null | undefined;
        is_up?: boolean | null | undefined;
        is_down?: boolean | null | undefined;
    } | null | undefined;
} & {
    domain?: string | null;
}, {
    [x: string]: unknown;
    type: string;
    rank_group?: number | null | undefined;
    rank_absolute?: number | null | undefined;
    domain?: string | null | undefined;
    title?: string | null | undefined;
    url?: string | null | undefined;
    description?: string | null | undefined;
    breadcrumb?: string | null | undefined;
    etv?: number | null | undefined;
    estimated_paid_traffic_cost?: number | null | undefined;
    backlinks_info?: {
        [x: string]: unknown;
        referring_domains?: number | null | undefined;
        backlinks?: number | null | undefined;
    } | null | undefined;
    rank_changes?: {
        [x: string]: unknown;
        previous_rank_absolute?: number | null | undefined;
        is_new?: boolean | null | undefined;
        is_up?: boolean | null | undefined;
        is_down?: boolean | null | undefined;
    } | null | undefined;
}>>;
export type SerpLiveItem = z.infer<typeof serpSnapshotItemSchema>;
export interface SerpQuery {
    keyword: string;
    locationCode: number;
    languageCode: string;
    depth?: number;
    /** Canonical DataForSEO name of a city, county, or region for a local SERP. */
    locationName?: string;
    device?: "desktop" | "mobile";
}
export declare function fetchLiveSerp(input: SerpQuery): Promise<DataforseoApiResponse<SerpLiveItem[]>>;
export interface RankCheckResult {
    keywordId: string;
    keyword: string;
    position: number | null;
    url: string | null;
    serpFeatures: string[];
}
export interface RankCheckTaskInput {
    keyword: string;
    keywordId: string;
    device: "desktop" | "mobile";
}
export interface PostedRankCheckTask extends RankCheckTaskInput {
    taskId: string;
    /** Absent on tasks persisted before multi-provider SERP support (DataForSEO). */
    provider?: "dataforseo" | "cloro";
    /** Open Autumn hold lockId covering this Cloro task until terminal poll. */
    holdLockId?: string;
    /** Older rank receipts could use a terminal quote when no charge was reported. */
    confirmedChargesOnly?: true;
}
export interface RankCheckPostInput {
    onUpstreamFailure?: (task: RankCheckTaskInput) => void;
    tasks: RankCheckTaskInput[];
    locationCode: number;
    languageCode: string;
    locationName?: string;
    depth: number;
}
export declare function postRankCheckTasks(input: RankCheckPostInput): Promise<DataforseoApiResponse<PostedRankCheckTask[]>>;
/**
 * Collect one queued task's result. Deliberately not metered and not wrapped
 * in the billing envelope: collection is free (the task was charged at
 * task_post), so running it through the metering seam would charge the customer
 * twice.
 */
export declare function fetchRankCheckTaskResult(input: {
    taskId: string;
    keywordId: string;
    keyword: string;
    targetDomain: string;
}): Promise<RankCheckTaskOutcome>;
export type QueuedSerpOutcome<T> = {
    status: "pending";
} | {
    status: "failed";
    message: string;
    upstreamFailure: boolean;
} | {
    status: "completed";
    items: T[];
};
/** Collects one queued organic SERP task. Free, so not metered (see above). */
export declare function fetchSerpTaskResult(taskId: string, signal?: AbortSignal): Promise<QueuedSerpOutcome<SerpLiveItem>>;
export interface SerpTaskQuery extends SerpQuery {
    /**
     * Post the search on the standard queue. A high-priority search is back in
     * seconds with its URLs wrapped in google.com/goto; a standard-queue search
     * takes minutes and carries each page's own URL, at half the price.
     */
    finalUrls?: boolean;
}
/** Posts one query's search and returns its task id. */
export declare function postSerpTask(input: SerpTaskQuery): Promise<DataforseoApiResponse<string>>;
/** Google Jobs bills per 10 jobs and reads at most 200. */
export declare const GOOGLE_JOBS_MAX_DEPTH = 200;
export declare const googleJobsItemSchema: z.ZodObject<{
    type: z.ZodString;
    rank_group: z.ZodOptional<z.ZodNullable<z.ZodNumber>>;
    title: z.ZodOptional<z.ZodNullable<z.ZodString>>;
    employer_name: z.ZodOptional<z.ZodNullable<z.ZodString>>;
    employer_url: z.ZodOptional<z.ZodNullable<z.ZodString>>;
    location: z.ZodOptional<z.ZodNullable<z.ZodString>>;
    source_name: z.ZodOptional<z.ZodNullable<z.ZodString>>;
    source_url: z.ZodOptional<z.ZodNullable<z.ZodString>>;
    salary: z.ZodOptional<z.ZodNullable<z.ZodString>>;
    contract_type: z.ZodOptional<z.ZodNullable<z.ZodString>>;
    time_ago: z.ZodOptional<z.ZodNullable<z.ZodString>>;
    timestamp: z.ZodOptional<z.ZodNullable<z.ZodString>>;
}, z.core.$strip>;
export type GoogleJobsItem = z.infer<typeof googleJobsItemSchema>;
export interface GoogleJobsQuery {
    keyword: string;
    locationCode: number;
    languageCode: string;
    /** Canonical DataForSEO name of a city, county, or region. */
    locationName?: string;
    /** Search radius around the location, in kilometres (up to 300). */
    radiusKm?: number;
    /** A multiple of 10 up to GOOGLE_JOBS_MAX_DEPTH. */
    depth: number;
}
/** Posts one Google Jobs search at high priority and returns its task id. */
export declare function postGoogleJobsTask(input: GoogleJobsQuery): Promise<DataforseoApiResponse<string>>;
/** Collects one queued Google Jobs search. Free, so not metered. */
export declare function fetchGoogleJobsTaskResult(taskId: string, signal?: AbortSignal): Promise<QueuedSerpOutcome<GoogleJobsItem>>;
export declare function fetchLocalSerp(input: {
    keyword: string;
    locationCoordinate?: string;
    /** A DataForSEO location name, for a search across a whole city. */
    locationName?: string;
    languageCode: string;
    searchType: "maps" | "local_finder";
    device: "desktop" | "mobile";
    depth: number;
    searchPlaces?: boolean;
}): Promise<DataforseoApiResponse<Record<string, unknown>[]>>;
/**
 * Posts one Maps task per coordinate and returns the task ids in input
 * order, null where DataForSEO rejected an entry.
 */
export declare function postLocalSerpTasks(input: {
    keyword: string;
    locationCoordinates: string[];
    languageCode: string;
    device: "desktop" | "mobile";
    depth: number;
}): Promise<DataforseoApiResponse<Array<string | null>>>;
export interface LocalRankCheckTaskInput {
    tag: string;
    keyword: string;
    locationCoordinate: string;
}
export interface PostedLocalRankCheckTask {
    tag: string;
    taskId: string;
}
/**
 * Posts up to MAX_TASKS_PER_POST Google Maps searches on DataForSEO's standard
 * queue (no priority bump, half the high-priority rate) for scheduled local
 * rank checks.
 */
export declare function postLocalRankCheckTasks(input: {
    tasks: LocalRankCheckTaskInput[];
    languageCode: string;
    device: "desktop" | "mobile";
    depth: number;
}): Promise<DataforseoApiResponse<PostedLocalRankCheckTask[]>>;
export type LocalSerpTaskOutcome = {
    status: "pending";
} | {
    status: "failed";
    message: string;
} | {
    status: "completed";
    items: Record<string, unknown>[];
};
/**
 * Collects one queued Maps task. Not metered, like fetchRankCheckTaskResult:
 * the task was charged at task_post.
 */
export declare function fetchLocalSerpTaskResult(taskId: string, options?: {
    maxServerErrorRetries?: number;
}): Promise<LocalSerpTaskOutcome>;
