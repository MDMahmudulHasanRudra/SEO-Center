import { BusinessValueMetric } from "@/server/features/analytics/analyticsProviderAdapters";
type SearchOpportunityInput = {
    projectId: string;
    startDate?: string;
    endDate?: string;
    limit?: number;
};
type Candidate = {
    page: string;
    normalizedPage: string | null;
    clicks: number;
    impressions: number;
    ctr: number;
    position: number;
    joinStatus: "joined" | "gsc_only";
    analytics: Record<string, number | null> | null;
    score: number | null;
    scoreComponents: {
        demand: number;
        businessValue: number;
        reachability: number;
    } | null;
};
declare function getOpportunities(input: SearchOpportunityInput, opts?: {
    now?: Date;
}): Promise<{
    status: "ok";
    source: {
        searchConsoleSiteUrl: string;
        analytics: {
            provider: import("@/shared/analytics").AnalyticsProvider;
            id: string;
            name: string;
        };
    };
    request: {
        dateRange: {
            startDate: string;
            endDate: string;
        };
        limit: number;
        searchConsoleTimeZone: string;
        analyticsTimeZone: string;
    };
    rowCount: number;
    totalCandidateRows: number;
    rows: Candidate[];
    scoring: {
        formula: string;
        businessValueMetric: BusinessValueMetric;
        engagementFallback: boolean;
        scoreDataLimited: boolean;
    };
    coverage: {
        gscRowsConsidered: number;
        analyticsRowsConsidered: number;
        matchedRows: number;
        unmatchedGscRows: number;
        unmatchedAnalyticsRows: number;
    };
    truncated: {
        gsc: boolean;
        analytics: boolean;
        candidates: boolean;
    };
    warnings: string[];
    reportMetadata?: {} | undefined;
    quota?: unknown;
}>;
export declare const SearchOpportunityService: {
    getOpportunities: typeof getOpportunities;
};
export {};
