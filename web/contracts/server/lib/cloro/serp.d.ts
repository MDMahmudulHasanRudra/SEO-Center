import type { DataforseoApiResponse } from "@/server/lib/dataforseo/envelope";
import { type RankCheckTaskOutcome } from "@/server/lib/serp-results";
import { type PostedRankCheckTask, type RankCheckPostInput, type SerpLiveItem, type SerpQuery } from "@/server/lib/dataforseo/serp";
import type { RankTrackingConfig } from "@/types/schemas/rank-tracking";
export declare function cloroGoogleAsyncUsd(depth: number): number;
export declare function cloroGoogleSyncUsd(depth: number): number;
/** Use the Enterprise rate for the asynchronous tasks a rank check posts. */
export declare function estimateCloroRankCheckCredits(keywordCount: number, devices: RankTrackingConfig["devices"], depth: number): {
    costCredits: number;
    costUsd: number;
};
export declare function fetchCloroLiveSerp(input: SerpQuery, timeoutMs?: number): Promise<DataforseoApiResponse<SerpLiveItem[]>>;
export declare function postCloroRankCheckTasks(input: RankCheckPostInput): Promise<DataforseoApiResponse<PostedRankCheckTask[]>>;
/** Collects one queued Cloro rank check task and reports its terminal billed cost. */
export declare function fetchCloroRankCheckTaskResult(input: {
    taskId: string;
    keywordId: string;
    keyword: string;
    targetDomain: string;
}): Promise<RankCheckTaskOutcome>;
