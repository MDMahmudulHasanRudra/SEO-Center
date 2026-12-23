import { z } from "zod";
import { type BacklinksSpamFilterOptions } from "@/types/schemas/backlinks";
type BacklinksRequest = {
    target: string;
    /**
     * Whether the target's subdomains count. Defaults to DataForSEO's `true`.
     * The API ignores it for page targets; `backlinks/history/live` has no such
     * field, so a domain-scoped history is always subdomain-inclusive.
     */
    includeSubdomains?: boolean;
};
type BacklinksListRequest = BacklinksRequest & BacklinksSpamFilterOptions & {
    limit?: number;
    offset?: number;
    /** DataForSEO order_by entries, e.g. ["rank,desc"]. */
    orderBy?: string[];
    /** Pre-built DataForSEO filter expressions, already joined with and/or. */
    filters?: unknown[];
    /** Result grouping (backlinks list only): "one_per_domain" | "as_is". */
    mode?: string;
    status?: "live" | "lost" | "all";
};
type BacklinksTimeseriesRequest = {
    target: string;
    dateFrom: string;
    dateTo: string;
};
export declare const backlinksSummaryItemSchema: z.ZodObject<{
    target: z.ZodOptional<z.ZodString>;
    rank: z.ZodOptional<z.ZodNullable<z.ZodNumber>>;
    backlinks: z.ZodOptional<z.ZodNullable<z.ZodNumber>>;
    referring_pages: z.ZodOptional<z.ZodNullable<z.ZodNumber>>;
    referring_domains: z.ZodOptional<z.ZodNullable<z.ZodNumber>>;
    broken_backlinks: z.ZodOptional<z.ZodNullable<z.ZodNumber>>;
    broken_pages: z.ZodOptional<z.ZodNullable<z.ZodNumber>>;
    new_backlinks: z.ZodOptional<z.ZodNullable<z.ZodNumber>>;
    lost_backlinks: z.ZodOptional<z.ZodNullable<z.ZodNumber>>;
    new_reffering_domains: z.ZodOptional<z.ZodNullable<z.ZodNumber>>;
    lost_reffering_domains: z.ZodOptional<z.ZodNullable<z.ZodNumber>>;
    new_referring_domains: z.ZodOptional<z.ZodNullable<z.ZodNumber>>;
    lost_referring_domains: z.ZodOptional<z.ZodNullable<z.ZodNumber>>;
    backlinks_spam_score: z.ZodOptional<z.ZodNullable<z.ZodNumber>>;
    info: z.ZodOptional<z.ZodNullable<z.ZodObject<{
        target_spam_score: z.ZodOptional<z.ZodNullable<z.ZodNumber>>;
    }, z.core.$loose>>>;
}, z.core.$loose>;
export declare const backlinksItemSchema: z.ZodObject<{
    domain_from: z.ZodOptional<z.ZodNullable<z.ZodString>>;
    url_from: z.ZodOptional<z.ZodNullable<z.ZodString>>;
    url_to: z.ZodOptional<z.ZodNullable<z.ZodString>>;
    anchor: z.ZodOptional<z.ZodNullable<z.ZodString>>;
    item_type: z.ZodOptional<z.ZodNullable<z.ZodString>>;
    dofollow: z.ZodOptional<z.ZodNullable<z.ZodBoolean>>;
    rank: z.ZodOptional<z.ZodNullable<z.ZodNumber>>;
    domain_from_rank: z.ZodOptional<z.ZodNullable<z.ZodNumber>>;
    page_from_rank: z.ZodOptional<z.ZodNullable<z.ZodNumber>>;
    backlinks_spam_score: z.ZodOptional<z.ZodNullable<z.ZodNumber>>;
    backlink_spam_score: z.ZodOptional<z.ZodNullable<z.ZodNumber>>;
    first_seen: z.ZodOptional<z.ZodNullable<z.ZodString>>;
    last_seen: z.ZodOptional<z.ZodNullable<z.ZodString>>;
    last_visited: z.ZodOptional<z.ZodNullable<z.ZodString>>;
    lost_date: z.ZodOptional<z.ZodNullable<z.ZodString>>;
    is_new: z.ZodOptional<z.ZodNullable<z.ZodBoolean>>;
    is_lost: z.ZodOptional<z.ZodNullable<z.ZodBoolean>>;
    is_broken: z.ZodOptional<z.ZodNullable<z.ZodBoolean>>;
    links_count: z.ZodOptional<z.ZodNullable<z.ZodNumber>>;
    rel_attributes: z.ZodOptional<z.ZodNullable<z.ZodArray<z.ZodString>>>;
    attributes: z.ZodOptional<z.ZodNullable<z.ZodArray<z.ZodString>>>;
}, z.core.$loose>;
export declare const referringDomainItemSchema: z.ZodObject<{
    domain: z.ZodOptional<z.ZodNullable<z.ZodString>>;
    backlinks: z.ZodOptional<z.ZodNullable<z.ZodNumber>>;
    referring_pages: z.ZodOptional<z.ZodNullable<z.ZodNumber>>;
    rank: z.ZodOptional<z.ZodNullable<z.ZodNumber>>;
    first_seen: z.ZodOptional<z.ZodNullable<z.ZodString>>;
    broken_backlinks: z.ZodOptional<z.ZodNullable<z.ZodNumber>>;
    broken_pages: z.ZodOptional<z.ZodNullable<z.ZodNumber>>;
    backlinks_spam_score: z.ZodOptional<z.ZodNullable<z.ZodNumber>>;
    target_spam_score: z.ZodOptional<z.ZodNullable<z.ZodNumber>>;
}, z.core.$loose>;
export declare const domainPageSummaryItemSchema: z.ZodObject<{
    page: z.ZodOptional<z.ZodNullable<z.ZodString>>;
    url: z.ZodOptional<z.ZodNullable<z.ZodString>>;
    backlinks: z.ZodOptional<z.ZodNullable<z.ZodNumber>>;
    referring_domains: z.ZodOptional<z.ZodNullable<z.ZodNumber>>;
    rank: z.ZodOptional<z.ZodNullable<z.ZodNumber>>;
    broken_backlinks: z.ZodOptional<z.ZodNullable<z.ZodNumber>>;
}, z.core.$loose>;
export declare const backlinksHistoryItemSchema: z.ZodObject<{
    date: z.ZodOptional<z.ZodNullable<z.ZodString>>;
    rank: z.ZodOptional<z.ZodNullable<z.ZodNumber>>;
    backlinks: z.ZodOptional<z.ZodNullable<z.ZodNumber>>;
    referring_domains: z.ZodOptional<z.ZodNullable<z.ZodNumber>>;
    new_backlinks: z.ZodOptional<z.ZodNullable<z.ZodNumber>>;
    lost_backlinks: z.ZodOptional<z.ZodNullable<z.ZodNumber>>;
    new_reffering_domains: z.ZodOptional<z.ZodNullable<z.ZodNumber>>;
    lost_reffering_domains: z.ZodOptional<z.ZodNullable<z.ZodNumber>>;
    new_referring_domains: z.ZodOptional<z.ZodNullable<z.ZodNumber>>;
    lost_referring_domains: z.ZodOptional<z.ZodNullable<z.ZodNumber>>;
}, z.core.$loose>;
export declare function fetchBacklinksSummary(input: BacklinksRequest): Promise<{
    data: {
        [x: string]: unknown;
        target?: string | undefined;
        rank?: number | null | undefined;
        backlinks?: number | null | undefined;
        referring_pages?: number | null | undefined;
        referring_domains?: number | null | undefined;
        broken_backlinks?: number | null | undefined;
        broken_pages?: number | null | undefined;
        new_backlinks?: number | null | undefined;
        lost_backlinks?: number | null | undefined;
        new_reffering_domains?: number | null | undefined;
        lost_reffering_domains?: number | null | undefined;
        new_referring_domains?: number | null | undefined;
        lost_referring_domains?: number | null | undefined;
        backlinks_spam_score?: number | null | undefined;
        info?: {
            [x: string]: unknown;
            target_spam_score?: number | null | undefined;
        } | null | undefined;
    };
    billing: import("@/server/lib/dataforseo/envelope").DataforseoApiCallCost;
}>;
export declare const BACKLINKS_DEFAULT_LIMIT = 100;
export declare function fetchBacklinksRows(input: BacklinksListRequest): Promise<{
    data: {
        items: {
            [x: string]: unknown;
            domain_from?: string | null | undefined;
            url_from?: string | null | undefined;
            url_to?: string | null | undefined;
            anchor?: string | null | undefined;
            item_type?: string | null | undefined;
            dofollow?: boolean | null | undefined;
            rank?: number | null | undefined;
            domain_from_rank?: number | null | undefined;
            page_from_rank?: number | null | undefined;
            backlinks_spam_score?: number | null | undefined;
            backlink_spam_score?: number | null | undefined;
            first_seen?: string | null | undefined;
            last_seen?: string | null | undefined;
            last_visited?: string | null | undefined;
            lost_date?: string | null | undefined;
            is_new?: boolean | null | undefined;
            is_lost?: boolean | null | undefined;
            is_broken?: boolean | null | undefined;
            links_count?: number | null | undefined;
            rel_attributes?: string[] | null | undefined;
            attributes?: string[] | null | undefined;
        }[];
        totalCount: number | null;
    };
    billing: import("@/server/lib/dataforseo/envelope").DataforseoApiCallCost;
}>;
export declare function fetchReferringDomains(input: BacklinksListRequest): Promise<{
    data: {
        items: {
            [x: string]: unknown;
            domain?: string | null | undefined;
            backlinks?: number | null | undefined;
            referring_pages?: number | null | undefined;
            rank?: number | null | undefined;
            first_seen?: string | null | undefined;
            broken_backlinks?: number | null | undefined;
            broken_pages?: number | null | undefined;
            backlinks_spam_score?: number | null | undefined;
            target_spam_score?: number | null | undefined;
        }[];
        totalCount: number | null;
    };
    billing: import("@/server/lib/dataforseo/envelope").DataforseoApiCallCost;
}>;
export declare function fetchDomainPagesSummary(input: BacklinksListRequest): Promise<{
    data: {
        items: {
            [x: string]: unknown;
            page?: string | null | undefined;
            url?: string | null | undefined;
            backlinks?: number | null | undefined;
            referring_domains?: number | null | undefined;
            rank?: number | null | undefined;
            broken_backlinks?: number | null | undefined;
        }[];
        totalCount: number | null;
    };
    billing: import("@/server/lib/dataforseo/envelope").DataforseoApiCallCost;
}>;
export declare function fetchBacklinksHistory(input: BacklinksTimeseriesRequest): Promise<{
    data: {
        [x: string]: unknown;
        date?: string | null | undefined;
        rank?: number | null | undefined;
        backlinks?: number | null | undefined;
        referring_domains?: number | null | undefined;
        new_backlinks?: number | null | undefined;
        lost_backlinks?: number | null | undefined;
        new_reffering_domains?: number | null | undefined;
        lost_reffering_domains?: number | null | undefined;
        new_referring_domains?: number | null | undefined;
        lost_referring_domains?: number | null | undefined;
    }[];
    billing: import("@/server/lib/dataforseo/envelope").DataforseoApiCallCost;
}>;
export type BacklinksSummaryItem = z.infer<typeof backlinksSummaryItemSchema>;
export type BacklinksItem = z.infer<typeof backlinksItemSchema>;
export type ReferringDomainItem = z.infer<typeof referringDomainItemSchema>;
export type DomainPageSummaryItem = z.infer<typeof domainPageSummaryItemSchema>;
export type BacklinksHistoryItem = z.infer<typeof backlinksHistoryItemSchema>;
export {};
