import type { BillingCustomerContext } from "@/server/billing/subscription";
import type { LighthouseResult, LighthouseStrategy } from "./types";
import type { PageFetchClass } from "@/shared/audit-fetch-class";
interface LighthouseSamplePage {
    url: string;
    statusCode: number;
    fetchClass: PageFetchClass;
}
type LighthouseFetchResult = {
    result: LighthouseResult;
    payloadJson: string | null;
};
/** A check that produced no payload — provider error, or a failed fetch step. */
export declare function failedLighthouseFetch(url: string, pageId: string, strategy: "mobile" | "desktop", errorMessage: string): LighthouseFetchResult;
export declare function fetchLighthouseResult(url: string, pageId: string, strategy: "mobile" | "desktop", billingCustomer: BillingCustomerContext): Promise<LighthouseFetchResult>;
export declare function storeLighthouseResult(input: {
    projectId: string;
    auditId: string;
    fetched: LighthouseFetchResult;
}): Promise<LighthouseResult>;
/**
 * Select which pages to run Lighthouse on, based on the chosen strategy.
 */
export declare function selectLighthouseSample(pages: LighthouseSamplePage[], startUrl: string, strategy: LighthouseStrategy): string[];
export {};
