import type { BillingCustomerContext } from "@/server/billing/subscription";
export declare const NEWS_MAX_LIMIT = 30;
export type SearchNewsInput = {
    query?: string;
    companyName?: string;
    domain?: string;
    sortBy?: "newest" | "relevance";
    from?: string;
    to?: string;
    limit: number;
    cursor?: string;
};
export declare function searchNews(customer: BillingCustomerContext, input: SearchNewsInput): Promise<{
    articles: {
        publishedAt: string | null;
        publisher: string;
        publisherDomain: string;
        type: string;
        title: string;
        url: string;
        summary: string | null;
    }[];
    nextCursor: string | null;
}>;
export type BrandProfileInput = {
    domain?: string;
    name?: string;
    country?: string;
};
export declare function getBrandProfile(customer: BillingCustomerContext, input: BrandProfileInput): Promise<{
    domain: string | null;
    name: string | null;
    description: string | null;
    slogan: string | null;
    industries: string[];
    employees: string | null;
    location: string | null;
    email: string | null;
    phone: string | null;
    socials: {
        type: string;
        url: string;
    }[];
    links: {
        [k: string]: string;
    };
    colors: string[];
    logos: {
        url: string;
        mode: string | null;
        type: string | null;
    }[];
}>;
