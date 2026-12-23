import { type DateInput, type PageInput, type ReportRow } from "@/server/features/analytics/keyProviderReports";
import { AnalyticsProvider } from "@/shared/analytics";
type PlausibleChannel = "organic_search" | "all";
type PlausibleAcquisitionBreakdown = "channel_group" | "source_medium" | "campaign";
type PlausibleConversionBreakdown = "event" | "event_and_landing_page";
declare function getOrganicLandingPages(input: PageInput & {
    projectId: string;
}): Promise<{
    status: "ok";
    source: {
        provider: AnalyticsProvider.Plausible;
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
}>;
declare function getTrafficAcquisition(input: PageInput & {
    projectId: string;
    breakdown?: PlausibleAcquisitionBreakdown;
}): Promise<{
    status: "ok";
    source: {
        provider: AnalyticsProvider.Plausible;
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
}>;
declare function getConversions(input: PageInput & {
    projectId: string;
    breakdown?: PlausibleConversionBreakdown;
    channel?: PlausibleChannel;
}): Promise<{
    status: "ok";
    source: {
        provider: AnalyticsProvider.Plausible;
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
}>;
declare function getOrganicOverview(input: DateInput & {
    projectId: string;
    trend?: "daily" | "weekly";
}): Promise<{
    status: "ok";
    source: {
        provider: AnalyticsProvider.Plausible;
        host: string;
        id: string;
        name: string;
    };
    request: {
        requestedDateRange: {
            startDate: string;
            endDate: string;
        } | null;
        resolvedDateRange: {
            startDate: string;
            endDate: string;
        };
        previousDateRange: {
            startDate: string;
            endDate: string;
        };
        timeZone: string;
        channel: "organic_search";
        trend: "daily" | "weekly";
    };
    definition: string;
    current: ReportRow;
    previous: ReportRow;
    comparison: {
        [k: string]: {
            current: number | null;
            previous: number | null;
            absoluteChange: number | null;
            percentChange: number | null;
        };
    };
    trend: ReportRow[];
    warnings: string[];
}>;
export declare const PlausibleReportingService: {
    getOrganicOverview: typeof getOrganicOverview;
    getOrganicLandingPages: typeof getOrganicLandingPages;
    getTrafficAcquisition: typeof getTrafficAcquisition;
    getConversions: typeof getConversions;
};
export type PlausibleOverviewResult = Awaited<ReturnType<typeof PlausibleReportingService.getOrganicOverview>>;
export {};
