import type { GscSearchAnalyticsRow } from "@/server/lib/gscClient";
import { type OpportunityPositionRange } from "@/types/schemas/search-performance";
/**
 * Pure shaping helpers for the Search Performance page. Kept separate from the
 * server function so the aggregation and striking-distance rules are unit
 * testable without a GSC client.
 */
type SearchPerformanceTotals = {
    clicks: number;
    impressions: number;
    /** 0..1 (clicks / impressions). */
    ctr: number;
    /** Impression-weighted average position; 0 when there were no impressions. */
    position: number;
};
type SearchPerformanceDimensionRow = {
    key: string;
    clicks: number;
    impressions: number;
    ctr: number;
    position: number;
};
type StrikingDistanceRow = {
    query: string;
    page: string;
    clicks: number;
    impressions: number;
    position: number;
};
export declare function sumSearchTotals(rows: GscSearchAnalyticsRow[]): SearchPerformanceTotals;
/** Flatten single-dimension rows (query or page) into a keyed table row. */
export declare function toDimensionRows(rows: GscSearchAnalyticsRow[]): SearchPerformanceDimensionRow[];
/** Collapse `["query","page"]` rows to each query's best-ranking page.
 *
 *  GSC returns a row per page that ranks for a query, so a query fans out across
 *  every page it appears on. The site ranks for a query where its best page
 *  does (lowest average position; ties broken by impressions). */
export declare function bestPagePerQuery(rows: GscSearchAnalyticsRow[]): StrikingDistanceRow[];
/** Reduce `["query","page"]` rows to one opportunity row per query.
 *
 *  A query belongs in the band only when the site's BEST-ranking page for it
 *  sits within `[minPosition, maxPosition]` (default 5..20) — if any page
 *  already ranks above the band, improving a secondary page won't move traffic.
 *  Result is sorted by impressions desc and capped at 100 rows. */
export declare function buildStrikingDistanceRows(rows: GscSearchAnalyticsRow[], options?: OpportunityPositionRange): {
    rows: StrikingDistanceRow[];
    hasMore: boolean;
};
type SearchPerformanceTrendDay = {
    date: string;
    clicks: number;
    impressions: number;
    ctr: number;
    /** Null on a day with no impressions, so a chart skips it, not rank 0. */
    position: number | null;
};
/** One point per day across the range, oldest first, from `["date"]` rows.
 *  GSC omits days with no impressions, which would silently shrink a chart's
 *  x-axis. Dates are YYYY-MM-DD in UTC. */
export declare function buildDailyTrend(rows: GscSearchAnalyticsRow[], startDate: string, endDate: string): SearchPerformanceTrendDay[];
type ClickChangeRow = {
    key: string;
    clicks: number;
    prevClicks: number;
    /** Null in a period where the key did not appear. */
    position: number | null;
    prevPosition: number | null;
};
/** Previous-period clicks for the keys of a table page. Null when unknown. */
export declare function previousClicksLookup(previousRows: GscSearchAnalyticsRow[], limit: number): (key: string) => number | null;
/** The keys that gained and lost the most clicks between two periods, from
 *  each period's top `limit` rows. A key whose clicks are unknown in either
 *  period is left out rather than guessed. */
export declare function buildClickChanges(currentRows: GscSearchAnalyticsRow[], previousRows: GscSearchAnalyticsRow[], limit: number): {
    gained: ClickChangeRow[];
    lost: ClickChangeRow[];
};
/** The same-length period immediately before [startDate, endDate], for the
 *  totals comparison. Dates are YYYY-MM-DD in UTC. */
export declare function previousPeriod(startDate: string, endDate: string): {
    startDate: string;
    endDate: string;
};
export {};
