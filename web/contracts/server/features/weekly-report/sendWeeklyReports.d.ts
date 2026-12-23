import { type WeeklyReportWeek } from "./weeklyReportWindow";
export declare const WEEKLY_REPORT_BATCH_SIZE = 40;
export type WeeklyReportBatchResult = {
    nextCursor: string | null;
    candidates: number;
    sent: number;
    skipped: number;
    failed: number;
};
/** Cron entrypoint: starts this week's `WeeklyReportWorkflow` once on Monday
 *  morning (and resumes it if a run crashes partway through). Every other
 *  5-minute tick sees the workflow running or complete and returns quickly. */
export declare function enqueueWeeklyReportWorkflow(env: Pick<Env, "WEEKLY_REPORT_WORKFLOW">): Promise<void>;
/** Runs one Workflow step: claims up to `batchSize` eligible users after
 *  `afterUserId`, builds each project's Search Console summary once per batch,
 *  and emits paced `weekly_report_ready` Loops events. Loops itself enforces
 *  Product Updates list membership and global unsubscribe status. */
export declare function processWeeklyReportBatch(input: {
    week: WeeklyReportWeek;
    activeSinceIso: string;
    afterUserId?: string;
    batchSize?: number;
}): Promise<WeeklyReportBatchResult>;
