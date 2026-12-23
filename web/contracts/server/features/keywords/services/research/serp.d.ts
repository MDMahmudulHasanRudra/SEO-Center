import type { SerpResultItem } from "@/types/keywords";
import type { BillingCustomerContext } from "@/server/billing/subscription";
type SerpAnalysisReason = "no_organic_results";
type SerpAnalysisResult = {
    requestedKeyword: string;
    items: SerpResultItem[];
    /** SERP depth this snapshot was crawled at — how deep the results go. */
    depth: number;
    reason?: SerpAnalysisReason;
};
declare function getSerpLiveAnalysis(input: {
    projectId: string;
    keyword: string;
    locationCode: number;
    languageCode: string;
    depth: number;
    locationName?: string;
}, billingCustomer: BillingCustomerContext): Promise<SerpAnalysisResult>;
export declare function getSerpAnalysis(...args: Parameters<typeof getSerpLiveAnalysis>): Promise<SerpAnalysisResult>;
export {};
