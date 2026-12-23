declare function getMeasurementHealth(projectId: string): Promise<{
    status: "ok";
    source: {
        provider: "google_analytics_admin";
        propertyId: string;
        propertyDisplayName: string;
    };
    summary: {
        dataStreamCount: number;
        webStreamCount: number;
        keyEventCount: number;
        customDimensionCount: number;
        customMetricCount: number;
        issueCount: number;
    };
    issues: string[];
    webStreams: {
        streamId: string;
        displayName: string;
        measurementId: string | null;
        defaultUri: string | null;
        createTime: string | null;
        updateTime: string | null;
        enhancedMeasurement: {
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
        };
    }[];
    otherStreams: {
        streamId: string;
        type: string;
        displayName: string;
    }[];
    keyEvents: {
        eventName: string;
        createTime?: string | undefined;
        deletable?: boolean | undefined;
        custom?: boolean | undefined;
        countingMethod: string;
        defaultValue?: {
            numericValue: number;
            currencyCode: string;
        } | undefined;
    }[];
    customDefinitions: {
        dimensions: {
            parameterName: string;
            displayName: string;
            description: string;
            scope: string;
            disallowAdsPersonalization: boolean;
        }[];
        metrics: {
            parameterName: string;
            displayName: string;
            description: string;
            measurementUnit: string;
            scope: string;
            restrictedMetricType: string[];
        }[];
    };
}>;
export declare const Ga4MeasurementHealthService: {
    getMeasurementHealth: typeof getMeasurementHealth;
};
export {};
