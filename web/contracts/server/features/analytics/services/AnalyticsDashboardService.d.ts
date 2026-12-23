import type { DashboardMetricFormat } from "@/shared/analytics";
type DashboardMetric = {
    label: string;
    format: DashboardMetricFormat;
    current: number | null;
    previous: number | null;
};
/** The dashboard card: organic totals against the previous period and a
 *  daily trend over the last 28 complete days, in the active
 *  provider's own metrics. */
declare function getDashboardReport(projectId: string): Promise<{
    provider: import("@/shared/analytics").AnalyticsProvider;
    siteName: string;
    headline: number | null;
    metrics: DashboardMetric[];
    trendLabel: string;
    trend: {
        date: string;
        value: number;
    }[];
} | null>;
export declare const AnalyticsDashboardService: {
    getDashboardReport: typeof getDashboardReport;
};
export {};
