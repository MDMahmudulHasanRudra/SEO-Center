import type { Ga4Connection } from "@/server/features/ga4/repositories/Ga4ConnectionRepository";
import type { Ga4ReportResult } from "./Ga4ReportingService";
export declare function makeGa4Connection(overrides?: Partial<Ga4Connection>): Ga4Connection;
type Ga4ReportResultOverrides = Omit<Partial<Ga4ReportResult>, "source" | "request" | "pageInfo" | "reportMetadata"> & {
    source?: Partial<Ga4ReportResult["source"]>;
    request?: Partial<Ga4ReportResult["request"]>;
    pageInfo?: Partial<Ga4ReportResult["pageInfo"]>;
    reportMetadata?: Partial<Ga4ReportResult["reportMetadata"]>;
};
export declare function makeGa4ReportResult(overrides?: Ga4ReportResultOverrides): Ga4ReportResult;
export {};
