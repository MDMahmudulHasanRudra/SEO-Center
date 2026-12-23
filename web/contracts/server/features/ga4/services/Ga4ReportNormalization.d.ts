import { type Ga4RunReportRequest, type Ga4RunReportResponse } from "@/server/lib/ga4Client";
type Ga4QuotaStatus = {
    consumed: number;
    remaining: number;
};
export type Ga4Quota = {
    tokensPerDay?: Ga4QuotaStatus;
    tokensPerHour?: Ga4QuotaStatus;
    concurrentRequests?: Ga4QuotaStatus;
    serverErrorsPerProjectPerHour?: Ga4QuotaStatus;
    potentiallyThresholdedRequestsPerHour?: Ga4QuotaStatus;
    tokensPerProjectPerHour?: Ga4QuotaStatus;
};
export type Ga4ReportMetadata = {
    dataLossFromOtherRow: boolean;
    subjectToThresholding: boolean;
    sampling: Array<{
        samplesReadCount: string;
        samplingSpaceSize: string;
    }>;
    restrictedMetrics: Array<{
        metricName: string;
        restrictedMetricTypes: string[];
    }>;
    emptyReason: string | null;
    hasLimitedData: boolean;
};
export type NormalizedGa4Report = {
    rows: Array<Record<string, string | number | null>>;
    totalRowCount: number;
    reportMetadata: Ga4ReportMetadata;
    quota: Ga4Quota | null;
};
export declare function normalizeGa4Response(response: Ga4RunReportResponse, request: Ga4RunReportRequest): NormalizedGa4Report;
export {};
