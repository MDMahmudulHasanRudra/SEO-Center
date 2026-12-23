type DateRange = {
    startDate: string;
    endDate: string;
};
export declare function shiftDate(value: string, days: number): string;
export declare function dateInTimeZone(now: Date, timeZone: string): string;
export declare function resolveReportDateRange(input: {
    startDate?: string;
    endDate?: string;
}, timeZone: string, now?: Date): {
    requestedDateRange: {
        startDate: string;
        endDate: string;
    } | null;
    resolvedDateRange: {
        startDate: string;
        endDate: string;
    };
    warnings: string[];
};
export declare function previousPeriod(range: DateRange): DateRange;
export declare function comparisonValue(current: number | null, previous: number | null): {
    current: number | null;
    previous: number | null;
    absoluteChange: number | null;
    percentChange: number | null;
};
/** The first instant of `date` in `timeZone`: 00:00, or the end of a DST gap. */
export declare function startOfDayMs(date: string, timeZone: string): number;
/** An inclusive day range in `timeZone` as epoch milliseconds, end inclusive. */
export declare function dayRangeMs(range: DateRange, timeZone: string): {
    startAt: number;
    endAt: number;
};
export {};
