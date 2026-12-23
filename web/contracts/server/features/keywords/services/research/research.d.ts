import type { BillingCustomerContext } from "@/server/billing/subscription";
import type { CreditFeature } from "@/shared/billing-credit-features";
import type { KeywordResearchRow } from "@/types/keywords";
import type { ResolvedResearchKeywordsInput } from "@/types/schemas/keywords";
import { type ResearchSource } from "./selection";
type ResearchResult = {
    rows: KeywordResearchRow[];
    source: ResearchSource;
    usedFallback: boolean;
    partial?: boolean;
};
export declare function research(input: ResolvedResearchKeywordsInput, billingCustomer: BillingCustomerContext, creditFeature?: CreditFeature, onPreview?: (rows: KeywordResearchRow[]) => void): Promise<ResearchResult>;
export {};
