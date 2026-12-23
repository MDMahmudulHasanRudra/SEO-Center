import type { z } from "zod";
import type { SearchPerformanceDateRange } from "@/types/schemas/search-performance";
import { type GscDimension, type GscPerformanceFilter } from "@/server/features/gsc/searchAnalytics";
import type { GscBrandedClassification } from "@/shared/gsc";
import { type SearchPerformanceScope, type SearchPerformanceTableDimension, type SearchPerformanceType, type searchPerformanceInputSchema, type searchPerformanceTableInputSchema } from "@/types/schemas/search-performance";
export declare function reportRange({ dateRange, through, }: {
    dateRange: SearchPerformanceDateRange;
    through?: string;
}): {
    startDate: string;
    endDate: string;
};
export declare const DAILY_ROW_LIMIT = 200;
export declare const COMPARISON_ROW_LIMIT = 1000;
export declare function assertSupportedDimension(dimension: SearchPerformanceTableDimension, hasQueries: boolean): void;
/** Build the GSC filters shared by every call. `omit` drops one dimension's
 *  filter, for the breakdown of that same dimension (so the country dropdown
 *  keeps every option visible while one country is selected). Filters Google
 *  rejects on the active type/scope (device on Discover; query/brand outside
 *  overall Web) are dropped so leftover URL params stay harmless. */
export declare function buildGscFilters(data: {
    searchType: SearchPerformanceType;
    searchScope: SearchPerformanceScope;
    device?: string;
    country?: string;
    brand?: GscBrandedClassification;
    pageFilter?: {
        operator: "contains" | "equals";
        expression: string;
    };
    queryFilter?: {
        operator: "contains" | "equals";
        expression: string;
    };
}, omit?: GscDimension): GscPerformanceFilter[];
/** Not connected, or a dead/denied grant (token failure or 401/403): the page
 *  renders the connect card. Other statuses (429, 5xx) are real faults. */
export declare function withGscConnection<T extends Record<string, unknown>>(load: () => Promise<T>): Promise<({
    connected: true;
} & T) | {
    connected: false;
}>;
/**
 * The Search Performance overview: current + previous-period totals, daily
 * trend, country list for the filter dropdown, and whether Google classifies
 * this property by brand. Opportunities and the queries/pages tables load
 * separately so range/page changes never re-run the overview calls. All
 * first-party GSC data, free.
 */
export declare function loadSearchPerformanceReport(data: z.infer<typeof searchPerformanceInputSchema>): Promise<{
    connected: false;
} | ({
    connected: true;
} & {
    range: {
        startDate: string;
        endDate: string;
        prevStartDate: string;
        prevEndDate: string;
    };
    totals: {
        clicks: number;
        impressions: number;
        ctr: number;
        position: number;
    };
    prevTotals: {
        clicks: number;
        impressions: number;
        ctr: number;
        position: number;
    };
    trend: {
        date: string;
        clicks: number;
        impressions: number;
        ctr: number;
        position: number | null;
    }[];
    prevTrend: {
        date: string;
        clicks: number;
        impressions: number;
        ctr: number;
        position: number | null;
    }[];
    countries: {
        key: string;
        clicks: number;
        impressions: number;
        ctr: number;
        position: number;
    }[];
    brandClassified: boolean | null;
})>;
/**
 * One page of the queries or pages table, paginated server-side against GSC via
 * `startRow` so it scales to large properties. GSC returns no total count, so we
 * fetch one extra row to detect a next page. Each row also carries its clicks
 * in the previous period. All first-party GSC data, free.
 */
export declare function loadSearchPerformanceTable(data: z.infer<typeof searchPerformanceTableInputSchema>): Promise<{
    connected: false;
} | ({
    connected: true;
} & {
    dimension: "page" | "query";
    page: number;
    pageSize: number;
    hasNextPage: boolean;
    totalCount: number | null;
    rows: {
        key: string;
        clicks: number;
        impressions: number;
        ctr: number;
        position: number;
        prevClicks: number | null;
    }[];
})>;
