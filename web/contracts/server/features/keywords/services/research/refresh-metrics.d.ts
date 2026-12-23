import type { BillingCustomerContext } from "@/server/billing/subscription";
import type { RefreshSavedKeywordMetricsInput } from "@/types/schemas/keywords";
export declare function refreshSavedKeywordMetrics(input: RefreshSavedKeywordMetricsInput, billingCustomer: BillingCustomerContext): Promise<{
    updated: number;
}>;
