import { type Ga4Channel, type Ga4ReportKind } from "./Ga4ReportDefinitions";
export type Ga4ReportInput = {
    projectId: string;
    kind: Ga4ReportKind;
    startDate?: string;
    endDate?: string;
    limit?: number;
    offset?: number;
    channel?: Ga4Channel;
    includeDate?: boolean;
    breakdown?: "event" | "event_and_landing_page";
    acquisitionBreakdown?: "channel_group" | "source_medium" | "campaign";
    ecommerceBreakdown?: "item" | "landing_page";
    ecommerceOnlyWithTransactions?: boolean;
    audienceBreakdown?: "device" | "country" | "new_vs_returning";
    comparePreviousPeriod?: boolean;
};
export declare function mapGa4ReportError(error: unknown): never;
declare function runReport(input: Ga4ReportInput, opts?: {
    now?: Date;
}): Promise<{
    diagnostics: Record<string, unknown>[];
    diagnosticCoverage: {
        complete: boolean;
        limitedData: boolean;
        fetchedRowCount: number;
        totalRowCount: number;
    };
    status: "ok";
    source: {
        provider: string;
        propertyId: string;
        propertyDisplayName: string;
    };
    request: {
        reportKind: Ga4ReportKind;
        breakdown: string;
        dimensions: string[];
        metrics: ("activeUsers" | "engagedSessions" | "engagementRate" | "eventCount" | "itemRevenue" | "itemsAddedToCart" | "itemsPurchased" | "itemsViewed" | "keyEvents" | "purchaseRevenue" | "screenPageViews" | "sessionKeyEventRate" | "sessions" | "totalUsers" | "transactions" | "userEngagementDuration")[];
        flags: {
            includeDate: boolean;
            onlyWithTransactions: boolean;
        };
        requestedDateRange: {
            startDate: string;
            endDate: string;
        } | null;
        resolvedDateRange: {
            startDate: string;
            endDate: string;
        };
        propertyTimeZone: string;
        currencyCode: string;
        channel: Ga4Channel;
        limit: number;
        offset: number;
    };
    rowCount: number;
    totalRowCount: number;
    rows: Record<string, string | number | null>[];
    pageInfo: {
        offset: number;
        limit: number;
        hasMore: boolean;
        nextOffset: number | null;
    };
    reportMetadata: import("./Ga4ReportNormalization").Ga4ReportMetadata;
    quota: import("./Ga4ReportNormalization").Ga4Quota | null;
    warnings: string[];
    comparison: {
        previousDateRange: {
            startDate: string;
            endDate: string;
        };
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
    } | undefined;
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
        dateRange: {
            startDate: string;
            endDate: string;
        };
        channel: Ga4Channel;
        breakdown: "item" | "landing_page";
        evidence: {
            [k: string]: number;
        };
        reason: string | null;
    };
    siteSearchActivity?: undefined;
    status: "ok";
    source: {
        provider: string;
        propertyId: string;
        propertyDisplayName: string;
    };
    request: {
        reportKind: Ga4ReportKind;
        breakdown: string;
        dimensions: string[];
        metrics: ("activeUsers" | "engagedSessions" | "engagementRate" | "eventCount" | "itemRevenue" | "itemsAddedToCart" | "itemsPurchased" | "itemsViewed" | "keyEvents" | "purchaseRevenue" | "screenPageViews" | "sessionKeyEventRate" | "sessions" | "totalUsers" | "transactions" | "userEngagementDuration")[];
        flags: {
            includeDate: boolean;
            onlyWithTransactions: boolean;
        };
        requestedDateRange: {
            startDate: string;
            endDate: string;
        } | null;
        resolvedDateRange: {
            startDate: string;
            endDate: string;
        };
        propertyTimeZone: string;
        currencyCode: string;
        channel: Ga4Channel;
        limit: number;
        offset: number;
    };
    rowCount: number;
    totalRowCount: number;
    rows: Record<string, string | number | null>[];
    pageInfo: {
        offset: number;
        limit: number;
        hasMore: boolean;
        nextOffset: number | null;
    };
    reportMetadata: import("./Ga4ReportNormalization").Ga4ReportMetadata;
    quota: import("./Ga4ReportNormalization").Ga4Quota | null;
    warnings: string[];
    comparison: {
        previousDateRange: {
            startDate: string;
            endDate: string;
        };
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
    } | undefined;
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
        dateRange: {
            startDate: string;
            endDate: string;
        };
        searchTermCount: number;
        searchEventCount: number;
        reason: string | null;
    };
    status: "ok";
    source: {
        provider: string;
        propertyId: string;
        propertyDisplayName: string;
    };
    request: {
        reportKind: Ga4ReportKind;
        breakdown: string;
        dimensions: string[];
        metrics: ("activeUsers" | "engagedSessions" | "engagementRate" | "eventCount" | "itemRevenue" | "itemsAddedToCart" | "itemsPurchased" | "itemsViewed" | "keyEvents" | "purchaseRevenue" | "screenPageViews" | "sessionKeyEventRate" | "sessions" | "totalUsers" | "transactions" | "userEngagementDuration")[];
        flags: {
            includeDate: boolean;
            onlyWithTransactions: boolean;
        };
        requestedDateRange: {
            startDate: string;
            endDate: string;
        } | null;
        resolvedDateRange: {
            startDate: string;
            endDate: string;
        };
        propertyTimeZone: string;
        currencyCode: string;
        channel: Ga4Channel;
        limit: number;
        offset: number;
    };
    rowCount: number;
    totalRowCount: number;
    rows: Record<string, string | number | null>[];
    pageInfo: {
        offset: number;
        limit: number;
        hasMore: boolean;
        nextOffset: number | null;
    };
    reportMetadata: import("./Ga4ReportNormalization").Ga4ReportMetadata;
    quota: import("./Ga4ReportNormalization").Ga4Quota | null;
    warnings: string[];
    comparison: {
        previousDateRange: {
            startDate: string;
            endDate: string;
        };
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
    } | undefined;
} | {
    ecommerceActivity?: undefined;
    siteSearchActivity?: undefined;
    diagnostics: never[];
    status: "ok";
    source: {
        provider: string;
        propertyId: string;
        propertyDisplayName: string;
    };
    request: {
        reportKind: Ga4ReportKind;
        breakdown: string;
        dimensions: string[];
        metrics: ("activeUsers" | "engagedSessions" | "engagementRate" | "eventCount" | "itemRevenue" | "itemsAddedToCart" | "itemsPurchased" | "itemsViewed" | "keyEvents" | "purchaseRevenue" | "screenPageViews" | "sessionKeyEventRate" | "sessions" | "totalUsers" | "transactions" | "userEngagementDuration")[];
        flags: {
            includeDate: boolean;
            onlyWithTransactions: boolean;
        };
        requestedDateRange: {
            startDate: string;
            endDate: string;
        } | null;
        resolvedDateRange: {
            startDate: string;
            endDate: string;
        };
        propertyTimeZone: string;
        currencyCode: string;
        channel: Ga4Channel;
        limit: number;
        offset: number;
    };
    rowCount: number;
    totalRowCount: number;
    rows: Record<string, string | number | null>[];
    pageInfo: {
        offset: number;
        limit: number;
        hasMore: boolean;
        nextOffset: number | null;
    };
    reportMetadata: import("./Ga4ReportNormalization").Ga4ReportMetadata;
    quota: import("./Ga4ReportNormalization").Ga4Quota | null;
    warnings: string[];
    comparison: {
        previousDateRange: {
            startDate: string;
            endDate: string;
        };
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
    } | undefined;
}>;
export declare const Ga4ReportingService: {
    runReport: typeof runReport;
};
export type Ga4ReportResult = Awaited<ReturnType<typeof runReport>>;
export {};
