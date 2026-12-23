import { type DateInput, type PageInput } from "@/server/features/analytics/keyProviderReports";
import { AnalyticsProvider } from "@/shared/analytics";
type PosthogChannel = "organic_search" | "all";
type PosthogAcquisitionBreakdown = "channel_group" | "source_medium" | "campaign";
type PosthogConversionBreakdown = "event" | "event_and_landing_page";
declare function getOrganicLandingPages(input: PageInput & {
    projectId: string;
}): Promise<{
    status: "ok";
    source: {
        provider: AnalyticsProvider.PostHog;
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
    rows: import("@/server/features/analytics/keyProviderReports").ReportRow[];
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
    breakdown?: PosthogAcquisitionBreakdown;
}): Promise<{
    status: "ok";
    source: {
        provider: AnalyticsProvider.PostHog;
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
    rows: import("@/server/features/analytics/keyProviderReports").ReportRow[];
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
    breakdown?: PosthogConversionBreakdown;
    channel?: PosthogChannel;
}): Promise<{
    status: "ok";
    source: {
        provider: AnalyticsProvider.PostHog;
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
    rows: import("@/server/features/analytics/keyProviderReports").ReportRow[];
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
        provider: AnalyticsProvider.PostHog;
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
    current: import("@/server/features/analytics/keyProviderReports").ReportRow;
    previous: import("@/server/features/analytics/keyProviderReports").ReportRow;
    comparison: {
        [k: string]: {
            current: number | null;
            previous: number | null;
            absoluteChange: number | null;
            percentChange: number | null;
        };
    };
    trend: import("@/server/features/analytics/keyProviderReports").ReportRow[];
    warnings: string[];
}>;
export declare const PosthogReportingService: {
    getOrganicOverview: typeof getOrganicOverview;
    getOrganicLandingPages: typeof getOrganicLandingPages;
    getTrafficAcquisition: typeof getTrafficAcquisition;
    getConversions: typeof getConversions;
};
export type PosthogOverviewResult = Awaited<ReturnType<typeof PosthogReportingService.getOrganicOverview>>;
export {};
