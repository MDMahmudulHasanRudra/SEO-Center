import { type AnalyticsKeyAuth } from "@/server/lib/analyticsKeyRequest";
/** One Stats API v2 query, as Plausible takes it. */
type PlausibleQuery = {
    metrics: readonly string[];
    /** Inclusive YYYY-MM-DD days, read in the site's own time zone. */
    dateRange: {
        startDate: string;
        endDate: string;
    };
    dimensions?: readonly string[];
    filters?: readonly unknown[];
    orderBy?: readonly [string, "asc" | "desc"][];
    pagination?: {
        limit: number;
        offset: number;
    };
};
/** A result row keyed by the query's dimension and metric names. */
export type PlausibleRow = Record<string, string | number | null>;
/**
 * The origin requests go to: Plausible Cloud as is, or a screened Community
 * Edition origin (see screenSelfHostedOrigin).
 */
export declare function normalizePlausibleHost(input: string): Promise<string>;
/**
 * Behind an Every App gateway, the gateway reaches Plausible Cloud or the one
 * Community Edition host it names.
 */
export declare function createPlausibleClient(input: {
    host: string;
    auth: AnalyticsKeyAuth;
}): {
    /** Runs one Stats API v2 query for `siteId`, the site's domain in Plausible. */
    query(siteId: string, query: Omit<PlausibleQuery, "pagination">): Promise<PlausibleRow[]>;
    /** One page of a query's rows, and how many rows it has in all. */
    queryPage(siteId: string, query: PlausibleQuery & {
        pagination: {
            limit: number;
            offset: number;
        };
    }): Promise<{
        rows: PlausibleRow[];
        totalRows: number;
    }>;
};
export {};
