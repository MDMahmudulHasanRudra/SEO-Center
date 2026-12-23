import type { Ga4RunReportRequest } from "@/server/lib/ga4Client";
export type Ga4Channel = "organic_search" | "all";
export type Ga4ReportKind = "landing_pages" | "page_performance" | "key_events" | "traffic_acquisition" | "ecommerce_performance" | "site_search" | "audience_breakdown";
type Ga4ReportRequestInput = {
    kind: Ga4ReportKind;
    startDate: string;
    endDate: string;
    channel: Ga4Channel;
    limit: number;
    offset: number;
    includeDate?: boolean;
    breakdown?: "event" | "event_and_landing_page";
    acquisitionBreakdown?: "channel_group" | "source_medium" | "campaign";
    ecommerceBreakdown?: "item" | "landing_page";
    ecommerceOnlyWithTransactions?: boolean;
    audienceBreakdown?: "device" | "country" | "new_vs_returning";
};
export declare const OVERVIEW_METRICS: readonly ["sessions", "activeUsers", "engagedSessions", "engagementRate", "keyEvents", "transactions", "purchaseRevenue"];
export declare function getGa4ReportConfiguration(input: Ga4ReportRequestInput): {
    reportKind: Ga4ReportKind;
    breakdown: string;
    dimensions: string[];
    metrics: ("activeUsers" | "engagedSessions" | "engagementRate" | "eventCount" | "itemRevenue" | "itemsAddedToCart" | "itemsPurchased" | "itemsViewed" | "keyEvents" | "purchaseRevenue" | "screenPageViews" | "sessionKeyEventRate" | "sessions" | "totalUsers" | "transactions" | "userEngagementDuration")[];
    flags: {
        includeDate: boolean;
        onlyWithTransactions: boolean;
    };
};
export declare function buildGa4ReportRequest(input: Ga4ReportRequestInput): Ga4RunReportRequest;
export declare function buildGa4OverviewRequest(input: {
    startDate: string;
    endDate: string;
    trend?: "daily" | "weekly";
}): Ga4RunReportRequest;
export {};
