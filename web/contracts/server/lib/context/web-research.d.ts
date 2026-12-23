import type { BillingCustomerContext } from "@/server/billing/subscription";
import { getBrandProfile, searchNews } from "@/server/lib/context/company-research";
import { searchCompanies } from "@/server/lib/context/company-search";
import { enrichPerson, searchPeople } from "@/server/lib/context/people-research";
import { scrapePage } from "@/server/lib/context/scrape-page";
import { getWebsiteStyleguide, researchWeb } from "@/server/lib/context/web-insights";
export { PREBUILT_PARSERS, SCRAPE_DEFAULT_MAX_CHARS, SCRAPE_MAX_CHARS, SCRAPE_PARSER_MAX_LIMIT, } from "@/server/lib/context/scrape-page";
export { PEOPLE_SENIORITIES } from "@/server/lib/context/people-research";
export type SearchWebInput = {
    query: string;
    numResults: number;
    includeDomains?: string[];
    excludeDomains?: string[];
    freshness?: "last_24_hours" | "last_week" | "last_month" | "last_year";
    country?: string;
    includeContent: boolean;
};
declare function searchWeb(customer: BillingCustomerContext, input: SearchWebInput): Promise<{
    results: {
        rank: number;
        title: string;
        url: string;
        domain: string | null;
        description: string;
        highlights: string;
        content?: string | undefined;
    }[];
}>;
export declare const MAP_MAX_ROWS = 500;
export type MapWebsiteInput = {
    domain: string;
    search?: string;
    urlRegex?: string;
    includeSubdomains: boolean;
    maxLinks: number;
};
declare function mapWebsite(customer: BillingCustomerContext, input: MapWebsiteInput): Promise<{
    domain: string;
    urls: {
        url: string;
        title: string | null;
        description: string | null;
        language: string | null;
    }[];
}>;
export declare const CRAWL_MAX_PAGES = 25;
export type CrawlWebsiteInput = {
    url: string;
    maxPages: number;
    maxDepth?: number;
    urlRegex?: string;
    excludeUrlRegex?: string;
};
declare function crawlWebsite(customer: BillingCustomerContext, input: CrawlWebsiteInput): Promise<{
    pages: {
        url: string;
        title: string | null;
        depth: number;
        statusCode: number;
        success: boolean;
        description: string | null;
        content: string;
        contentTruncated: boolean;
    }[];
}>;
export declare const WebResearchService: {
    readonly searchWeb: typeof searchWeb;
    readonly scrapePage: typeof scrapePage;
    readonly mapWebsite: typeof mapWebsite;
    readonly crawlWebsite: typeof crawlWebsite;
    readonly searchNews: typeof searchNews;
    readonly getBrandProfile: typeof getBrandProfile;
    readonly searchCompanies: typeof searchCompanies;
    readonly searchPeople: typeof searchPeople;
    readonly enrichPerson: typeof enrichPerson;
    readonly getWebsiteStyleguide: typeof getWebsiteStyleguide;
    readonly researchWeb: typeof researchWeb;
};
