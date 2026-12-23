import type { BacklinksLookupInput, BacklinksSpamFilterOptions } from "@/types/schemas/backlinks";
import { type BacklinksCache, type BacklinksRowsPageServiceInput, type ReferringDomainsPageServiceInput, type TopPagesPageServiceInput } from "@/server/features/backlinks/services/backlinksServiceData";
import type { BillingCustomerContext } from "@/server/billing/subscription";
declare function createBacklinksService(cache?: BacklinksCache): {
    readonly profileOverview: (input: BacklinksLookupInput, billingCustomer: BillingCustomerContext) => Promise<{
        overview: import("./backlinksOverviewSchema").BacklinksOverviewResult;
    }>;
    readonly profileBacklinksPage: (input: BacklinksRowsPageServiceInput, billingCustomer: BillingCustomerContext, options?: BacklinksSpamFilterOptions) => Promise<{
        rows: {
            domainFrom: string | null;
            urlFrom: string | null;
            urlTo: string | null;
            anchor: string | null;
            itemType: string | null;
            isDofollow: boolean | null;
            relAttributes: string[];
            rank: number | null;
            domainFromRank: number | null;
            pageFromRank: number | null;
            spamScore: number | null;
            firstSeen: string | null;
            lastSeen: string | null;
            isLost: boolean;
            isBroken: boolean;
            linksCount: number | null;
        }[];
        totalCount: number | null;
        hasMore: boolean;
        page: number;
        pageSize: number;
        fetchedAt: string;
    }>;
    readonly profileReferringDomainsPage: (input: ReferringDomainsPageServiceInput, billingCustomer: BillingCustomerContext, options?: BacklinksSpamFilterOptions) => Promise<{
        rows: {
            domain: string | null;
            backlinks: number | null;
            referringPages: number | null;
            rank: number | null;
            spamScore: number | null;
            firstSeen: string | null;
            brokenBacklinks: number | null;
            brokenPages: number | null;
        }[];
        totalCount: number | null;
        hasMore: boolean;
        page: number;
        pageSize: number;
        fetchedAt: string;
    }>;
    readonly profileTopPagesPage: (input: TopPagesPageServiceInput, billingCustomer: BillingCustomerContext) => Promise<{
        rows: {
            page: string | null;
            backlinks: number | null;
            referringDomains: number | null;
            rank: number | null;
            brokenBacklinks: number | null;
        }[];
        totalCount: number | null;
        hasMore: boolean;
        page: number;
        pageSize: number;
        fetchedAt: string;
    }>;
};
export declare const BacklinksService: {
    readonly profileOverview: (input: BacklinksLookupInput, billingCustomer: BillingCustomerContext) => Promise<{
        overview: import("./backlinksOverviewSchema").BacklinksOverviewResult;
    }>;
    readonly profileBacklinksPage: (input: BacklinksRowsPageServiceInput, billingCustomer: BillingCustomerContext, options?: BacklinksSpamFilterOptions) => Promise<{
        rows: {
            domainFrom: string | null;
            urlFrom: string | null;
            urlTo: string | null;
            anchor: string | null;
            itemType: string | null;
            isDofollow: boolean | null;
            relAttributes: string[];
            rank: number | null;
            domainFromRank: number | null;
            pageFromRank: number | null;
            spamScore: number | null;
            firstSeen: string | null;
            lastSeen: string | null;
            isLost: boolean;
            isBroken: boolean;
            linksCount: number | null;
        }[];
        totalCount: number | null;
        hasMore: boolean;
        page: number;
        pageSize: number;
        fetchedAt: string;
    }>;
    readonly profileReferringDomainsPage: (input: ReferringDomainsPageServiceInput, billingCustomer: BillingCustomerContext, options?: BacklinksSpamFilterOptions) => Promise<{
        rows: {
            domain: string | null;
            backlinks: number | null;
            referringPages: number | null;
            rank: number | null;
            spamScore: number | null;
            firstSeen: string | null;
            brokenBacklinks: number | null;
            brokenPages: number | null;
        }[];
        totalCount: number | null;
        hasMore: boolean;
        page: number;
        pageSize: number;
        fetchedAt: string;
    }>;
    readonly profileTopPagesPage: (input: TopPagesPageServiceInput, billingCustomer: BillingCustomerContext) => Promise<{
        rows: {
            page: string | null;
            backlinks: number | null;
            referringDomains: number | null;
            rank: number | null;
            brokenBacklinks: number | null;
        }[];
        totalCount: number | null;
        hasMore: boolean;
        page: number;
        pageSize: number;
        fetchedAt: string;
    }>;
};
export { createBacklinksService };
