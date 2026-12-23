import type { GscSearchAnalyticsRequest } from "@/server/lib/gscClient";
import { GSC_SEARCH_SCOPES, type GscSearchScope } from "@/shared/gsc";
export { GSC_SEARCH_SCOPES };
export declare const GSC_DIMENSIONS: readonly ["query", "page", "country", "device", "date", "searchAppearance", "brandedClassification"];
export declare const GSC_FILTER_OPERATORS: readonly ["equals", "notEquals", "contains", "notContains"];
export declare const GSC_SEARCH_TYPES: readonly ["web", "webMultimodal", "image", "video", "news", "googleNews", "discover"];
/** Search types that support `scope: "generativeAi"` in Search Analytics. */
export declare const GSC_GENERATIVE_AI_TYPES: readonly ["web", "webMultimodal", "discover"];
export declare const GSC_DATE_RANGES: readonly ["last_7_days", "last_28_days", "last_3_months", "last_6_months", "last_12_months", "last_16_months"];
export declare const GSC_DEFAULT_ROW_LIMIT = 250;
export declare const GSC_MAX_ROW_LIMIT = 1000;
export declare const GSC_API_MAX_ROW_LIMIT = 25000;
export declare const GSC_DATA_LAG_DAYS = 3;
export type GscDimension = (typeof GSC_DIMENSIONS)[number];
type GscFilterOperator = (typeof GSC_FILTER_OPERATORS)[number];
export type GscSearchType = (typeof GSC_SEARCH_TYPES)[number];
export type GscDateRange = (typeof GSC_DATE_RANGES)[number];
export type GscPerformanceFilter = {
    dimension: GscDimension;
    operator: GscFilterOperator;
    expression: string;
};
export type GscPerformanceInput = {
    projectId: string;
    dimensions?: GscDimension[];
    dateRange?: GscDateRange;
    startDate?: string;
    endDate?: string;
    filters?: GscPerformanceFilter[];
    rowLimit?: number;
    startRow?: number;
    type?: GscSearchType;
    scope?: GscSearchScope;
    dataState?: "all" | "final";
};
/** Resolve a convenience `dateRange` or explicit start/end into GSC dates.
 *  `today` is injectable for deterministic tests. */
export declare function resolveDateRange(input: Pick<GscPerformanceInput, "dateRange" | "startDate" | "endDate">, today?: Date): {
    startDate: string;
    endDate: string;
};
/** Build the GSC `searchAnalytics.query` body from validated tool input.
 *  Critically, flat `filters` are wrapped into `dimensionFilterGroups` — GSC
 *  silently ignores a top-level `filters` field. */
export declare function buildSearchAnalyticsRequest(input: GscPerformanceInput, today?: Date): GscSearchAnalyticsRequest;
