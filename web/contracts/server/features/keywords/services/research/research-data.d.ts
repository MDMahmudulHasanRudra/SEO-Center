import { type AdsKeywordIdeaItem } from "@/server/lib/dataforseo";
import type { BillingCustomerContext } from "@/server/billing/subscription";
import type { CreditFeature } from "@/shared/billing-credit-features";
import { type EnrichedKeyword } from "./helpers";
import type { KeywordSource } from "./selection";
type FetchResearchRowsParams = {
    seedKeyword: string;
    locationCode: number;
    languageCode: string;
    resultLimit: number;
    source: KeywordSource;
    includeClickstreamData?: boolean;
    ignoreSynonyms?: boolean;
    /** DataForSEO filters; only the suggestions source sends them. */
    filters?: unknown[];
    creditFeature?: CreditFeature;
};
/**
 * Google Ads items carry volume / CPC / paid competition but no keyword
 * difficulty or search intent (those are Labs-only).
 */
export declare function mapAdsKeywordItems(items: AdsKeywordIdeaItem[]): EnrichedKeyword[];
/** Research rows for countries DataForSEO Labs doesn't support. */
export declare function fetchGoogleAdsResearchRows(params: Omit<FetchResearchRowsParams, "source">, billingCustomer: BillingCustomerContext): Promise<EnrichedKeyword[]>;
export declare function fetchResearchRowsBySource(params: FetchResearchRowsParams, billingCustomer: BillingCustomerContext): Promise<EnrichedKeyword[]>;
export {};
