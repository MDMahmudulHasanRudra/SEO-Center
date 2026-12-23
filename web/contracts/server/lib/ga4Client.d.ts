import { z } from "zod";
declare const propertySchema: z.ZodObject<{
    name: z.ZodString;
    displayName: z.ZodString;
    timeZone: z.ZodString;
    currencyCode: z.ZodString;
}, z.core.$strip>;
type Ga4PropertySummary = {
    propertyId: string;
    displayName: string;
    accountDisplayName: string;
};
type Ga4Property = z.infer<typeof propertySchema>;
/** Read-only Admin API client used only for account/property discovery. */
export declare function createGa4AdminClient(opts: {
    userId: string;
    ga4AccountId: string;
}): {
    getUserInfoEmail(): Promise<string | null>;
    listProperties(): Promise<Ga4PropertySummary[]>;
    getProperty(propertyId: string): Promise<Ga4Property>;
    listDataStreams(propertyId: string): Promise<{
        name: string;
        type: string;
        displayName: string;
        createTime?: string | undefined;
        updateTime?: string | undefined;
        webStreamData?: {
            measurementId?: string | undefined;
            defaultUri?: string | undefined;
        } | undefined;
        androidAppStreamData?: {
            packageName?: string | undefined;
        } | undefined;
        iosAppStreamData?: {
            bundleId?: string | undefined;
        } | undefined;
    }[]>;
    getEnhancedMeasurementSettings(streamName: string): Promise<{
        streamEnabled: boolean;
        scrollsEnabled: boolean;
        outboundClicksEnabled: boolean;
        siteSearchEnabled: boolean;
        videoEngagementEnabled: boolean;
        fileDownloadsEnabled: boolean;
        pageChangesEnabled: boolean;
        formInteractionsEnabled: boolean;
        searchQueryParameter: string;
        uriQueryParameter: string;
    }>;
    listKeyEvents(propertyId: string): Promise<{
        eventName: string;
        createTime?: string | undefined;
        deletable?: boolean | undefined;
        custom?: boolean | undefined;
        countingMethod: string;
        defaultValue?: {
            numericValue: number;
            currencyCode: string;
        } | undefined;
    }[]>;
    listCustomDimensions(propertyId: string): Promise<{
        parameterName: string;
        displayName: string;
        description: string;
        scope: string;
        disallowAdsPersonalization: boolean;
    }[]>;
    listCustomMetrics(propertyId: string): Promise<{
        parameterName: string;
        displayName: string;
        description: string;
        measurementUnit: string;
        scope: string;
        restrictedMetricType: string[];
    }[]>;
};
declare const runReportResponseSchema: z.ZodObject<{
    dimensionHeaders: z.ZodOptional<z.ZodArray<z.ZodObject<{
        name: z.ZodString;
    }, z.core.$strip>>>;
    metricHeaders: z.ZodOptional<z.ZodArray<z.ZodObject<{
        name: z.ZodString;
        type: z.ZodOptional<z.ZodString>;
    }, z.core.$strip>>>;
    rows: z.ZodOptional<z.ZodArray<z.ZodObject<{
        dimensionValues: z.ZodOptional<z.ZodArray<z.ZodObject<{
            value: z.ZodString;
        }, z.core.$strip>>>;
        metricValues: z.ZodOptional<z.ZodArray<z.ZodObject<{
            value: z.ZodString;
        }, z.core.$strip>>>;
    }, z.core.$strip>>>;
    rowCount: z.ZodOptional<z.ZodNumber>;
    metadata: z.ZodOptional<z.ZodObject<{
        dataLossFromOtherRow: z.ZodOptional<z.ZodBoolean>;
        samplingMetadatas: z.ZodOptional<z.ZodArray<z.ZodObject<{
            samplesReadCount: z.ZodString;
            samplingSpaceSize: z.ZodString;
        }, z.core.$strip>>>;
        schemaRestrictionResponse: z.ZodOptional<z.ZodObject<{
            activeMetricRestrictions: z.ZodOptional<z.ZodArray<z.ZodObject<{
                metricName: z.ZodString;
                restrictedMetricTypes: z.ZodOptional<z.ZodArray<z.ZodString>>;
            }, z.core.$strip>>>;
        }, z.core.$strip>>;
        currencyCode: z.ZodOptional<z.ZodString>;
        timeZone: z.ZodOptional<z.ZodString>;
        emptyReason: z.ZodOptional<z.ZodString>;
        subjectToThresholding: z.ZodOptional<z.ZodBoolean>;
    }, z.core.$strip>>;
    propertyQuota: z.ZodOptional<z.ZodObject<{
        tokensPerDay: z.ZodOptional<z.ZodObject<{
            consumed: z.ZodNumber;
            remaining: z.ZodNumber;
        }, z.core.$strip>>;
        tokensPerHour: z.ZodOptional<z.ZodObject<{
            consumed: z.ZodNumber;
            remaining: z.ZodNumber;
        }, z.core.$strip>>;
        concurrentRequests: z.ZodOptional<z.ZodObject<{
            consumed: z.ZodNumber;
            remaining: z.ZodNumber;
        }, z.core.$strip>>;
        serverErrorsPerProjectPerHour: z.ZodOptional<z.ZodObject<{
            consumed: z.ZodNumber;
            remaining: z.ZodNumber;
        }, z.core.$strip>>;
        potentiallyThresholdedRequestsPerHour: z.ZodOptional<z.ZodObject<{
            consumed: z.ZodNumber;
            remaining: z.ZodNumber;
        }, z.core.$strip>>;
        tokensPerProjectPerHour: z.ZodOptional<z.ZodObject<{
            consumed: z.ZodNumber;
            remaining: z.ZodNumber;
        }, z.core.$strip>>;
    }, z.core.$strip>>;
    kind: z.ZodOptional<z.ZodString>;
}, z.core.$strip>;
export type Ga4RunReportResponse = z.infer<typeof runReportResponseSchema>;
export type Ga4RunReportRequest = {
    dateRanges: Array<{
        startDate: string;
        endDate: string;
    }>;
    dimensions: Array<{
        name: string;
    }>;
    metrics: Array<{
        name: string;
    }>;
    dimensionFilter?: unknown;
    metricFilter?: unknown;
    offset: string;
    limit: string;
    orderBys: Array<{
        metric?: {
            metricName: string;
        };
        dimension?: {
            dimensionName: string;
        };
        desc?: boolean;
    }>;
    keepEmptyRows: false;
    returnPropertyQuota: true;
};
export declare function createGa4DataClient(opts: {
    userId: string;
    ga4AccountId: string;
    propertyId: string;
}): {
    runReport(request: Ga4RunReportRequest): Promise<Ga4RunReportResponse>;
};
export {};
