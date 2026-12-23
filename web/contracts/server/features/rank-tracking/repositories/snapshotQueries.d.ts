/** Best position each keyword has had on any device across completed runs. */
export declare function getBestPositionsForKeywords(configId: string): Promise<{
    trackingKeywordId: string;
    position: number | null;
}[]>;
/**
 * Flat per-keyword position series across completed runs, ordered oldest first.
 * `null` position = checked but not found within serpDepth (a real event, not a
 * missing check). The client pivots these rows per device.
 */
export declare function getKeywordHistory(configId: string, trackingKeywordId: string, sinceDays: number): Promise<{
    device: "desktop" | "mobile";
    checkedAt: string;
    position: number | null;
}[]>;
/**
 * Per-run keyword-position distribution for one device, oldest first. Grouped
 * by runId (not checkedAt — snapshots in a run don't share an exact insert
 * time); the run's startedAt is the x-axis timestamp. The buckets are disjoint
 * and cover every tracked keyword: a position past 20, or null (not found in
 * the tracked depth), falls into "not ranking" (derived from `total`), and a
 * keyword whose check failed has no row, so it is `keywordsTotal - total`.
 */
export declare function getConfigTrend(configId: string, device: "desktop" | "mobile", sinceDays: number): Promise<{
    runId: string;
    checkedAt: string;
    keywordsTotal: number;
    total: number;
    top3: number;
    top4to10: number;
    top11to20: number;
}[]>;
/**
 * Recent per-keyword positions for one device as a flat list, for the "by date"
 * history matrix. Bounded to the last `runLimit` completed runs; the client
 * pivots these into keyword rows × run (date) columns. A keyword tracked when
 * a run started but with no snapshot in it gets a `checked: false` cell, so the
 * table marks the same failed checks the distribution chart counts.
 */
export declare function getPositionMatrix(configId: string, device: "desktop" | "mobile", runLimit: number): Promise<{
    runId: string;
    checkedAt: string;
    trackingKeywordId: string;
    position: number | null;
    checked: boolean;
}[]>;
/**
 * Pick one snapshot per keyword+device from completed runs, using SQL GROUP BY
 * + self-join instead of loading all snapshots into JS memory.
 *
 * No keywordIds needed — scoped to the config via a completed-runs subquery,
 * so subset runs are included automatically.
 */
export declare function getSnapshotsForConfig(configId: string, opts: {
    beforeDate?: string;
    sinceDate?: string;
    order: "latest" | "earliest";
}): Promise<{
    id: number;
    runId: string;
    trackingKeywordId: string;
    keyword: string;
    device: "desktop" | "mobile";
    position: number | null;
    url: string | null;
    serpFeatures: string | null;
    checkedAt: string;
}[]>;
export declare function getLatestSnapshotsForKeywords(configId: string): Promise<{
    id: number;
    runId: string;
    trackingKeywordId: string;
    keyword: string;
    device: "desktop" | "mobile";
    position: number | null;
    url: string | null;
    serpFeatures: string | null;
    checkedAt: string;
}[]>;
export declare function getSnapshotsBeforeDate(configId: string, beforeDate: string): Promise<{
    id: number;
    runId: string;
    trackingKeywordId: string;
    keyword: string;
    device: "desktop" | "mobile";
    position: number | null;
    url: string | null;
    serpFeatures: string | null;
    checkedAt: string;
}[]>;
/** Each keyword's first snapshot per device on or after `sinceDate`
 *  (YYYY-MM-DD, which sorts before any timestamp on that day). */
export declare function getEarliestSnapshotsSince(configId: string, sinceDate: string): Promise<{
    id: number;
    runId: string;
    trackingKeywordId: string;
    keyword: string;
    device: "desktop" | "mobile";
    position: number | null;
    url: string | null;
    serpFeatures: string | null;
    checkedAt: string;
}[]>;
export declare function getEarliestSnapshotsForKeywords(configId: string, keywordIds: string[]): Promise<{
    id: number;
    runId: string;
    trackingKeywordId: string;
    keyword: string;
    device: "desktop" | "mobile";
    position: number | null;
    url: string | null;
    serpFeatures: string | null;
    checkedAt: string;
}[]>;
