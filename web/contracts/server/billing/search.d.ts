import type { CreditFeature } from "@/shared/billing-credit-features";
import { type DataforseoApiResponse } from "@/server/lib/dataforseo/envelope";
import { type BillingCustomerContext, type UsageCreditHold } from "./subscription";
import { type ChargeAt, type SearchProvider } from "./searchCharges";
interface Billing {
    customer: BillingCustomerContext;
    provider: SearchProvider;
    creditFeature: CreditFeature;
}
interface Call<T> {
    estimatedUsd: number;
    execute: () => Promise<DataforseoApiResponse<T>>;
}
export declare function reportedErrorChargeUsd(error: unknown): number;
export interface ResearchMeter {
    recordResearchCost: (costUsd: number) => void;
}
/** One reservation per balance, with independent refusals and prices per call. */
export declare function meterProviderCalls<T>(billing: Billing | ResearchMeter, calls: Call<T>[], onBilled?: (costUsd: number) => void): Promise<PromiseSettledResult<T>[]>;
export declare const SEARCH_HOLD_TTL_MS: number;
export interface SearchHold {
    hold: UsageCreditHold;
    path: string[];
    provider: SearchProvider;
    creditFeature: "ai_prompt_responses" | "rank_tracking";
    chargeAt: ChargeAt;
}
/** A queued batch keeps one hold across accepted tasks and uncharged retries. */
export declare function postSearchBatch<T>({ customer, provider, creditFeature, estimatedUsd, execute, reservation, }: Billing & Call<T[]> & {
    creditFeature: SearchHold["creditFeature"];
    reservation?: SearchHold;
}): Promise<{
    tasks: T[];
    hold: SearchHold | null;
    postedCostUsd?: number;
}>;
export declare function settleSearchHold(customer: BillingCustomerContext, { hold, provider, creditFeature, path }: Omit<SearchHold, "chargeAt">, costs: number[]): Promise<void>;
export {};
