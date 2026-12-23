import type { WeeklyReportWeek } from "./weeklyReportWindow";
type SlotIndex = 1 | 2 | 3 | 4 | 5 | 6;
type MoverSlots<Prefix extends "query" | "page"> = {
    [K in SlotIndex as `${Prefix}${K}${"Name" | "Gain" | "Drop"}`]: string;
};
/** Flat event properties for the Loops `weekly_report_ready` workflow. Loops
 *  event properties only allow primitives (no arrays), so the up-to-6 query
 *  and page movers sit in numbered slots with unused slots empty (`""`) and
 *  hidden by LMX `<Section if="{event.query2Name}">` blocks. Every metric
 *  delta is an Up/Down pair with one side empty so the template colours Up
 *  green and Down red (for average position a lower number is better, so
 *  8.0 → 7.2 is "+0.8" in Up). */
export type WeeklyReportEventProperties = {
    projectName: string;
    siteName: string;
    dateRange: string;
    clicks: string;
    clicksUp: string;
    clicksDown: string;
    impressions: string;
    impressionsUp: string;
    impressionsDown: string;
    ctr: string;
    ctrUp: string;
    ctrDown: string;
    position: string;
    positionUp: string;
    positionDown: string;
    rankTrackingUp: string;
    rankTrackingDown: string;
    rankTrackingTotal: string;
    siteAuditIssues: string;
    siteAuditDetail: string;
    reportUrl: string;
} & MoverSlots<"query"> & MoverSlots<"page">;
type ReportProject = {
    id: string;
    name: string;
};
/** The report's Loops event properties, or null when Search Console has no
 *  impressions for the week. Throws what GscService throws, a lost grant or
 *  missing connection among them. */
export declare function buildWeeklyReport(input: {
    project: ReportProject;
    week: WeeklyReportWeek;
    reportUrl: string;
    now: Date;
}): Promise<WeeklyReportEventProperties | null>;
export {};
