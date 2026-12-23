import type { resolveReportDateRange } from "@/server/features/analytics/analyticsDates";
import { type AnalyticsKeyConnection } from "@/server/features/analytics/repositories/AnalyticsKeyConnectionRepository";
import { type ApiKeyAnalyticsProvider } from "@/shared/analytics";
/** The deepest row a report pages to. */
export declare const MAX_ROWS = 10000;
export declare const MAX_TREND_ROWS = 1000;
export type DateInput = {
    startDate?: string;
    endDate?: string;
};
export type PageInput = DateInput & {
    limit?: number;
    offset?: number;
};
export type ReportRow = Record<string, string | number | null>;
export declare function requireKeyConnection(projectId: string, provider: ApiKeyAnalyticsProvider): Promise<AnalyticsKeyConnection>;
export declare function numberOrNull(value: unknown): number | null;
export declare function normalizePage(input: PageInput): {
    limit: number;
    offset: number;
};
export declare function keyConnectionSource<P extends ApiKeyAnalyticsProvider>(connection: AnalyticsKeyConnection, provider: P): {
    provider: P;
    host: string;
    id: string;
    name: string;
};
/** One page of a grouped report, in the shape every API-key provider returns. */
export declare function pagedReport<P extends ApiKeyAnalyticsProvider>(input: {
    connection: AnalyticsKeyConnection;
    provider: P;
    dateRange: ReturnType<typeof resolveReportDateRange>;
    page: {
        limit: number;
        offset: number;
    };
    reportKind: string;
    channel: "organic_search" | "all";
    breakdown: string | null;
    dimensions: readonly string[];
    metrics: readonly string[];
    definition: string | null;
    /** The rows of this page. */
    rows: ReportRow[];
    /** The groups the report found, counted to at least one past MAX_ROWS
     *  when there are more. */
    totalRowCount: number;
}): {
    status: "ok";
    source: {
        provider: P;
        host: string;
        id: string;
        name: string;
    };
    request: {
        reportKind: string;
        requestedDateRange: {
            startDate: string;
            endDate: string;
        } | null;
        resolvedDateRange: {
            startDate: string;
            endDate: string;
        };
        timeZone: string;
        channel: "all" | "organic_search";
        breakdown: string | null;
        dimensions: string[];
        metrics: string[];
        limit: number;
        offset: number;
    };
    definition: string | null;
    rowCount: number;
    totalRowCount: number;
    rows: ReportRow[];
    pageInfo: {
        offset: number;
        limit: number;
        hasMore: boolean;
        nextOffset: number | null;
    };
    warnings: string[];
};
