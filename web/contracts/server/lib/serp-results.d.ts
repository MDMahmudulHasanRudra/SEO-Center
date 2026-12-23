import type { TerminalSearchCost } from "@/server/billing/searchCharges";
import type { RankCheckResult, SerpLiveItem } from "@/server/lib/dataforseo/serp";
/** A terminal receipt includes a cost only when the provider bills at completion. */
type RankCheckCost = TerminalSearchCost | {
    costUsd?: never;
};
export type RankCheckTaskOutcome = {
    status: "pending";
} | (RankCheckCost & {
    status: "failed";
    message: string;
    upstreamFailure: boolean;
}) | (RankCheckCost & {
    status: "completed";
    result: RankCheckResult;
});
export declare const CLORO_MAX_DEPTH = 30;
export declare function supportsCloroSerp(locationCode?: number, depth?: number): boolean;
export declare function clampSerpDepth(depth: number, maxDepth?: number): number;
export declare function buildRankCheckResult(input: {
    keywordId: string;
    keyword: string;
    targetDomain: string;
}, items: SerpLiveItem[]): RankCheckResult;
export {};
