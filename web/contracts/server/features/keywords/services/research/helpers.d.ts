import type { KeywordIntent, KeywordResearchRow } from "@/types/keywords";
export type EnrichedKeyword = KeywordResearchRow;
/**
 * Alternates rows from two sources into one list, deduping by keyword, so a
 * volume-sorted source can't crowd out the other before the limit is reached.
 */
export declare function interleaveRows(first: EnrichedKeyword[], second: EnrichedKeyword[], limit: number): EnrichedKeyword[];
export declare function normalizeIntent(raw: string | null | undefined): KeywordIntent;
