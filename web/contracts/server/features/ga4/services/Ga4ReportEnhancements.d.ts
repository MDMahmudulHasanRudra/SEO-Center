import type { Ga4ReportInput } from "./Ga4ReportingService";
import type { NormalizedGa4Report } from "./Ga4ReportNormalization";
export declare const COMPLETE_REPORT_LIMIT = 1000;
type DateRange = {
    startDate: string;
    endDate: string;
};
export declare function supportsComparison(input: Ga4ReportInput): boolean;
export declare function needsCompleteReport(input: Ga4ReportInput): boolean;
export declare function buildReportComparison(input: {
    current: NormalizedGa4Report;
    previous: NormalizedGa4Report;
    previousDateRange: DateRange;
    dimensions: string[];
    metrics: string[];
}): {
    previousDateRange: DateRange;
    dimensions: string[];
    metrics: string[];
    rows: {
        dimensions: {
            [k: string]: string | number | null;
        };
        metrics: {
            [k: string]: {
                current: number | null;
                previous: number | null;
                absoluteChange: number | null;
                percentChange: number | null;
            };
        };
    }[];
    coverage: {
        complete: boolean;
        current: {
            fetchedRowCount: number;
            totalRowCount: number;
        };
        previous: {
            fetchedRowCount: number;
            totalRowCount: number;
        };
    };
    reportMetadata: {
        hasLimitedData: boolean;
        current: import("./Ga4ReportNormalization").Ga4ReportMetadata;
        previous: import("./Ga4ReportNormalization").Ga4ReportMetadata;
    };
    quota: import("./Ga4ReportNormalization").Ga4Quota | null;
};
export declare function buildReportSpecificEnhancements(report: NormalizedGa4Report, input: Ga4ReportInput, dateRange: DateRange): {
    diagnostics: Record<string, unknown>[];
    diagnosticCoverage: {
        complete: boolean;
        limitedData: boolean;
        fetchedRowCount: number;
        totalRowCount: number;
    };
} | {
    diagnostics: {
        code: string;
        severity: string;
        message: string | null;
        evidence: {
            [k: string]: number;
        };
        threshold: {
            matchingActivity: number;
        };
    }[];
    ecommerceActivity: {
        status: "detected" | "none" | "unknown";
        dateRange: DateRange;
        channel: import("./Ga4ReportDefinitions").Ga4Channel;
        breakdown: "item" | "landing_page";
        evidence: {
            [k: string]: number;
        };
        reason: string | null;
    };
    siteSearchActivity?: undefined;
} | {
    ecommerceActivity?: undefined;
    diagnostics: {
        code: string;
        severity: string;
        message: string | null;
        evidence: {
            searchTermCount: number;
            searchEventCount: number;
        };
        threshold: {
            searchEvents: number;
        };
    }[];
    siteSearchActivity: {
        status: "detected" | "none" | "unknown";
        dateRange: DateRange;
        searchTermCount: number;
        searchEventCount: number;
        reason: string | null;
    };
} | {
    ecommerceActivity?: undefined;
    siteSearchActivity?: undefined;
    diagnostics: never[];
};
export {};
