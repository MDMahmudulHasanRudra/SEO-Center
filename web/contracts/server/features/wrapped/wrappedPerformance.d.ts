import type { GscSearchAnalyticsRow } from "@/server/lib/gscClient";
import { WrappedPeriodMode, WrappedWin } from "@/shared/seo-wrapped";
export type WrappedPeriod = {
    mode: WrappedPeriodMode;
    installedOn: string;
    startDate: string;
    endDate: string;
    baselineStartDate: string;
    baselineEndDate: string;
    days: number;
};
/** The period the deck covers, ending at the last day Search Console has
 *  data for, and the same-length period before it. `installedAt` is the
 *  project's creation timestamp in either dialect's format. */
export declare function resolveWrappedPeriod(installedAt: string, today?: Date): WrappedPeriod;
export type WrappedSearchTotals = {
    clicks: number;
    impressions: number;
    /** Impression-weighted; null without impressions. */
    position: number | null;
    prevClicks: number;
    prevImpressions: number;
    prevPosition: number | null;
    /** Per 7-day block of the period (and of the baseline), oldest first. The
     *  last block may be shorter. */
    weeklyClicks: number[];
    prevWeeklyClicks: number[];
    weeklyImpressions: number[];
};
/** Sum `pick` over 7-day blocks of the `days` starting at `startDate`, from
 *  `["date"]` rows; rows outside the window are ignored. */
export declare function weeklyTotals(rows: GscSearchAnalyticsRow[], window: {
    startDate: string;
    days: number;
}, pick: (row: GscSearchAnalyticsRow) => number): number[];
/** Split one `["date"]` query spanning baseline + period into both totals.
 *  Null when neither period has an impression: a property with no data yet
 *  has nothing to show. */
export declare function summarizeSearch(rows: GscSearchAnalyticsRow[], period: WrappedPeriod): WrappedSearchTotals | null;
type RankSnapshot = {
    trackingKeywordId: string;
    keyword: string;
    device: "desktop" | "mobile";
    position: number | null;
    checkedAt: string;
};
export type WrappedClimber = {
    keyword: string;
    /** Null = not in the tracked results at the first check. */
    from: number | null;
    to: number;
};
export type WrappedRankings = {
    /** Keywords checked at least twice in the period. */
    compared: number;
    top10Before: number;
    top10Now: number;
    improved: number;
    declined: number;
    climbers: WrappedClimber[];
};
/** Movement between each tracked keyword's first check in the period and its
 *  latest. Null when no keyword has been checked twice. */
export declare function summarizeRankings(earliest: RankSnapshot[], latest: RankSnapshot[]): WrappedRankings | null;
/** The wins that make a deck worth a popup. Any one is enough. */
export declare function findWins(search: WrappedSearchTotals | null, rankings: WrappedRankings | null): WrappedWin[];
type TrackerRun = {
    checkedAt: string;
    top10: number;
};
/** Tracked keywords in the top 10 at the end of each week of the period,
 *  summed over the project's trackers. A tracker counts its latest check up
 *  to that week; null for weeks before any tracker's first check. `trackers`
 *  holds each tracker's runs, oldest first. */
export declare function weeklyTop10(trackers: TrackerRun[][], period: WrappedPeriod): Array<number | null>;
export {};
