type Ga4OrganicOverviewInput = {
    projectId: string;
    startDate?: string;
    endDate?: string;
    trend?: "daily" | "weekly";
};
declare function getOrganicOverview(input: Ga4OrganicOverviewInput, opts?: {
    now?: Date;
}): Promise<{
    status: "ok";
    source: {
        provider: "google_analytics";
        propertyId: string;
        propertyDisplayName: string;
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
        propertyTimeZone: string;
        currencyCode: string;
        channel: "organic_search";
        trend: "daily" | "weekly";
    };
    current: Record<string, string | number | null>;
    previous: Record<string, string | number | null>;
    comparison: {
        [k: string]: {
            current: number | null;
            previous: number | null;
            absoluteChange: number | null;
            percentChange: number | null;
        };
    };
    trend: Record<string, string | number | null>[];
    diagnostics: {
        code: string;
        severity: string;
        message: string;
        evidence: {
            current: number;
            previous: number;
            percentChange: number;
        };
        threshold: {
            minimumPreviousKeyEvents: number;
            percentChange: number;
        };
    }[];
    reportMetadata: {
        hasLimitedData: boolean;
        reports: import("./Ga4ReportNormalization").Ga4ReportMetadata[];
    };
    quota: import("./Ga4ReportNormalization").Ga4Quota | null;
    warnings: string[];
}>;
export declare const Ga4OrganicOverviewService: {
    getOrganicOverview: typeof getOrganicOverview;
};
export {};
