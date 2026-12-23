import type { BillingCustomerContext } from "@/server/billing/subscription";
import type { BacklinksLookupInput, BacklinksRowsPageInput, BacklinksSpamFilterOptions, ReferringDomainsPageInput, TopPagesPageInput } from "@/types/schemas/backlinks";
import { type BacklinksOverviewResult, type BacklinksRowsPageResult, type ReferringDomainsPageResult, type TopPagesPageResult } from "@/server/features/backlinks/services/backlinksOverviewSchema";
export type BacklinksRowsPageServiceInput = Omit<BacklinksRowsPageInput, "projectId">;
export type ReferringDomainsPageServiceInput = Omit<ReferringDomainsPageInput, "projectId">;
export type TopPagesPageServiceInput = Omit<TopPagesPageInput, "projectId">;
export type BacklinksCache = {
    get(key: string): Promise<unknown>;
    set(key: string, data: unknown, ttlSeconds: number): Promise<void>;
};
export declare function profileBacklinksOverview(cache: BacklinksCache, cacheKey: string, input: BacklinksLookupInput, billingCustomer: BillingCustomerContext): Promise<{
    overview: BacklinksOverviewResult;
}>;
export declare function profileBacklinksRowsPage(cache: BacklinksCache, cacheKey: string, input: BacklinksRowsPageServiceInput, billingCustomer: BillingCustomerContext, spamOptions?: BacklinksSpamFilterOptions): Promise<BacklinksRowsPageResult>;
export declare function profileReferringDomainsPage(cache: BacklinksCache, cacheKey: string, input: ReferringDomainsPageServiceInput, billingCustomer: BillingCustomerContext, spamOptions?: BacklinksSpamFilterOptions): Promise<ReferringDomainsPageResult>;
export declare function profileTopPagesPage(cache: BacklinksCache, cacheKey: string, input: TopPagesPageServiceInput, billingCustomer: BillingCustomerContext): Promise<TopPagesPageResult>;
