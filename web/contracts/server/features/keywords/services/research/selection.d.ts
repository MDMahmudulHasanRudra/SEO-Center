import type { EnrichedKeyword } from "./helpers";
export type KeywordSource = "related" | "suggestions" | "ideas";
export type KeywordMode = "auto" | KeywordSource;
/**
 * Where research rows actually came from. "google_ads" is not requestable as
 * a mode (it's the automatic source for countries Labs doesn't support), and
 * "blended" is auto mode's suggestions + ideas mix.
 */
export type ResearchSource = KeywordSource | "google_ads" | "blended";
export declare const MIN_NON_SEED_FOR_AUTO = 5;
export declare function countNonSeedKeywords(rows: EnrichedKeyword[], seedKeyword: string): number;
export declare function partialResult(error: unknown, source: "suggestions" | "ideas", rows: EnrichedKeyword[]): {
    rows: import("@/types/keywords").KeywordResearchRow[];
    source: "ideas" | "suggestions";
    usedFallback: boolean;
    partial: boolean;
};
