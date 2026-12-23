import { AnalyticsProvider, DashboardMetricFormat } from "@/shared/analytics";
/**
 * What the shared analytics code needs from each provider: the dashboard
 * card, search opportunities and the settings list read providers only
 * through this record, so adding a provider means adding an entry here (the
 * type requires one) and its own client, reports and setup. The four
 * provider-neutral MCP tools dispatch through their own per-provider maps in
 * analytics-tools.ts. See docs/maintainers/adding-an-analytics-provider.md.
 */
type AnalyticsProviderAdapter = {
    /** The project's connection: what it reads and in which time zone. */
    getConnection(projectId: string): Promise<{
        siteName: string;
        timeZone: string;
    } | null>;
    /** The dashboard card's four headline numbers, in the provider's own terms. */
    dashboardMetrics: DashboardMetric[];
    /** What the dashboard card's daily chart counts. */
    trendLabel: string;
    readDashboardOverview(projectId: string): Promise<DashboardOverview>;
    /** Organic landing pages for search opportunities. */
    readOrganicLandingPages(projectId: string, dates: {
        startDate: string;
        endDate: string;
    }): Promise<OrganicLandingPages>;
    /** The landing-page metric search opportunities rank business value on. */
    businessValueMetric(joinedPages: Array<Record<string, number | null>>): BusinessValueMetric;
    /** How landing-page hostnames match Search Console's. */
    hostnameMatch: HostnameMatch;
};
type Row = Record<string, string | number | null>;
type DashboardMetric = {
    key: string;
    label: string;
    format: DashboardMetricFormat;
};
type DashboardOverview = {
    siteName: string;
    current: Row | null;
    previous: Row | null;
    /** Days with organic traffic, as YYYY-MM-DD; the card zero-fills the rest. */
    dailyTrend: Array<{
        date: string;
        value: number;
    }>;
    range: {
        startDate: string;
        endDate: string;
    };
};
type OrganicLandingPages = {
    source: {
        provider: AnalyticsProvider;
        id: string;
        name: string;
    };
    timeZone: string;
    /** hostName and landingPage, then the provider's own metrics. */
    rows: Row[];
    totalRowCount: number;
    hasLimitedData: boolean;
    warnings: string[];
    reportMetadata: unknown;
    quota: unknown;
};
/** The metric a search opportunity's business value is ranked on. */
export declare enum BusinessValueMetric {
    SessionKeyEventRate = "sessionKeyEventRate",
    EngagementRate = "engagementRate",
    /** Lower is better. */
    BounceRate = "bounceRate",
    Visits = "visits"
}
/** How search opportunities match a landing page's hostname to Search Console's. */
export declare enum HostnameMatch {
    Exact = "exact",
    /** The provider records hostnames without `www.`. */
    IgnoreWww = "ignore_www"
}
export declare const ANALYTICS_PROVIDER_ADAPTERS: Record<AnalyticsProvider, AnalyticsProviderAdapter>;
export {};
