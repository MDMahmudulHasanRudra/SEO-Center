export type WeeklyReportWeek = {
    /** Monday (UTC) of the send, YYYY-MM-DD: the idempotency key's week. */
    weekStart: string;
    /** The last seven days of Search Console data, and the seven before. Both
     *  inclusive, YYYY-MM-DD, the same as the app's "Last 7 days". */
    range: {
        startDate: string;
        endDate: string;
    };
    previousRange: {
        startDate: string;
        endDate: string;
    };
};
/** The week to send, or null outside the Monday send window. The data range
 *  hangs off the Monday, not the moment of sending, so every report of one
 *  week covers the same dates. It ends three days before the Monday, as the
 *  app's ranges do, because Search Console trails by two to three days and a
 *  fresher end would read as a drop. */
export declare function getWeeklyReportWeek(now: Date): WeeklyReportWeek | null;
