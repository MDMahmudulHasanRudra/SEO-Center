import type { BillingCustomerContext } from "@/server/billing/subscription";
import { type GoogleJobsItem, type GoogleJobsQuery, type SerpLiveItem, type SerpTaskQuery } from "@/server/lib/dataforseo";
type SerpReadOutcome<T> = {
    status: "completed";
    items: T[];
}
/** The search isn't back yet; the same query again collects it at no charge. */
 | {
    status: "processing";
} | {
    status: "failed";
    error: unknown;
};
type SerpReadRequest<Q> = {
    query: Q;
    receiptKey: string;
};
/** Final URLs and legacy sub-country codes require DataForSEO's queue. */
export declare function readSerps(billing: BillingCustomerContext, requests: Array<SerpReadRequest<SerpTaskQuery>>, onBilled?: (costUsd: number) => void): Promise<SerpReadOutcome<SerpLiveItem>[]>;
/** One Google Jobs search. */
export declare function readGoogleJobs(billing: BillingCustomerContext, request: SerpReadRequest<GoogleJobsQuery>): Promise<SerpReadOutcome<GoogleJobsItem>>;
export {};
