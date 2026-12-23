import type { BillingCustomerContext } from "@/server/billing/subscription";
declare function getBacklinks(input: {
    domain: string;
    kind: "new" | "lost" | "all";
}, billingCustomer: BillingCustomerContext): Promise<{
    fetchedAt: string;
    stale: boolean;
    refreshError: null;
    value: {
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
} | {
    fetchedAt: string;
    stale: boolean;
    refreshError: string;
    value: {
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
}>;
declare function getKeywords(projectId: string, organizationId: string): Promise<{
    value: {
        connected: boolean;
        rows: {
            query: string;
            clicks: number;
            impressions: number;
            position: number;
        }[];
        startDate: string;
        endDate: string;
    };
    fetchedAt: string;
    stale: boolean;
    refreshError: null;
} | {
    value: {
        connected: boolean;
        rows: {
            query: string;
            clicks: number;
            impressions: number;
            position: number;
        }[];
        startDate: string;
        endDate: string;
    };
    fetchedAt: string;
    stale: boolean;
    refreshError: string;
}>;
declare function getEmergingQueries(projectId: string, organizationId: string): Promise<{
    value: {
        connected: boolean;
        hasSearchData: boolean;
        rows: {
            query: string;
            clicks: number;
            impressions: number;
            position: number;
        }[];
        startDate: string;
        endDate: string;
        baselineStartDate: string;
    };
    fetchedAt: string;
    stale: boolean;
    refreshError: null;
} | {
    value: {
        connected: boolean;
        hasSearchData: boolean;
        rows: {
            query: string;
            clicks: number;
            impressions: number;
            position: number;
        }[];
        startDate: string;
        endDate: string;
        baselineStartDate: string;
    };
    fetchedAt: string;
    stale: boolean;
    refreshError: string;
}>;
declare function getLinkActivity(domain: string, billingCustomer: BillingCustomerContext): Promise<{
    fetchedAt: string;
    stale: boolean;
    refreshError: null;
    value: {
        domain: string | null;
        backlinks: number | null;
        firstSeen: string | null;
    }[];
    kind: "domains";
    links: never[];
} | {
    fetchedAt: string;
    stale: boolean;
    refreshError: string;
    value: {
        domain: string | null;
        backlinks: number | null;
        firstSeen: string | null;
    }[];
    kind: "domains";
    links: never[];
} | {
    fetchedAt: string;
    stale: boolean;
    refreshError: null;
    value: never[];
    kind: "links";
    links: {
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
} | {
    fetchedAt: string;
    stale: boolean;
    refreshError: string;
    value: never[];
    kind: "links";
    links: {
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
}>;
export declare const DashboardSiteService: {
    getKeywords: typeof getKeywords;
    getBacklinks: typeof getBacklinks;
    getEmergingQueries: typeof getEmergingQueries;
    getLinkActivity: typeof getLinkActivity;
};
export {};
