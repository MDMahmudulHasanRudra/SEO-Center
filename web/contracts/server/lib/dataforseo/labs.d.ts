import { z } from "zod";
import { type DataforseoApiResponse } from "@/server/lib/dataforseo/envelope";
export interface LabsMonthlySearch {
    year?: number | null;
    month?: number | null;
    search_volume?: number | null;
    [key: string]: unknown;
}
export interface LabsKeywordInfo {
    search_volume?: number | null;
    cpc?: number | null;
    /** 0-1 paid-competition ratio (Google Ads reports a 0-100 index instead). */
    competition?: number | null;
    competition_level?: string | null;
    monthly_searches?: LabsMonthlySearch[] | null;
    [key: string]: unknown;
}
export interface LabsKeywordDataItem {
    keyword?: string | null;
    keyword_info?: LabsKeywordInfo | null;
    keyword_info_normalized_with_clickstream?: LabsKeywordInfo | null;
    keyword_properties?: {
        keyword_difficulty?: number | null;
        [key: string]: unknown;
    } | null;
    search_intent_info?: {
        main_intent?: string | null;
        [key: string]: unknown;
    } | null;
    [key: string]: unknown;
}
/** keyword_overview items share the keyword-data field surface. */
export type KeywordOverviewItem = LabsKeywordDataItem;
/** related_keywords wraps the keyword payload one level deeper. */
type RelatedKeywordItem = {
    keyword_data?: LabsKeywordDataItem | null;
    [key: string]: unknown;
};
type LabsMetricsBlock = {
    organic?: {
        etv?: number | null;
        count?: number | null;
    } | null;
    [key: string]: unknown;
};
type DomainMetricsItem = {
    metrics?: LabsMetricsBlock | null;
    [key: string]: unknown;
};
export interface RelevantPagesItem {
    page_address?: string | null;
    metrics?: LabsMetricsBlock | null;
    [key: string]: unknown;
}
type SerpCompetitorItem = {
    domain?: string | null;
    avg_position?: number | null;
    median_position?: number | null;
    visibility?: number | null;
    etv?: number | null;
    keywords_count?: number | null;
    [key: string]: unknown;
};
declare const domainRankedKeywordItemSchema: z.ZodObject<{
    keyword_data: z.ZodOptional<z.ZodNullable<z.ZodObject<{
        keyword: z.ZodOptional<z.ZodNullable<z.ZodString>>;
        keyword_info: z.ZodOptional<z.ZodNullable<z.ZodObject<{
            search_volume: z.ZodOptional<z.ZodNullable<z.ZodNumber>>;
            cpc: z.ZodOptional<z.ZodNullable<z.ZodNumber>>;
            keyword_difficulty: z.ZodOptional<z.ZodNullable<z.ZodNumber>>;
        }, z.core.$loose>>>;
        keyword_properties: z.ZodOptional<z.ZodNullable<z.ZodObject<{
            keyword_difficulty: z.ZodOptional<z.ZodNullable<z.ZodNumber>>;
        }, z.core.$loose>>>;
    }, z.core.$loose>>>;
    ranked_serp_element: z.ZodOptional<z.ZodNullable<z.ZodObject<{
        serp_item: z.ZodOptional<z.ZodNullable<z.ZodObject<{
            url: z.ZodOptional<z.ZodNullable<z.ZodString>>;
            relative_url: z.ZodOptional<z.ZodNullable<z.ZodString>>;
            rank_absolute: z.ZodOptional<z.ZodNullable<z.ZodNumber>>;
            etv: z.ZodOptional<z.ZodNullable<z.ZodNumber>>;
        }, z.core.$loose>>>;
        url: z.ZodOptional<z.ZodNullable<z.ZodString>>;
        relative_url: z.ZodOptional<z.ZodNullable<z.ZodString>>;
        rank_absolute: z.ZodOptional<z.ZodNullable<z.ZodNumber>>;
        etv: z.ZodOptional<z.ZodNullable<z.ZodNumber>>;
    }, z.core.$loose>>>;
    keyword: z.ZodOptional<z.ZodNullable<z.ZodString>>;
}, z.core.$loose>;
export type DomainRankedKeywordItem = z.infer<typeof domainRankedKeywordItemSchema>;
type DataforseoLabsItemType = "organic" | "paid" | "featured_snippet" | "local_pack" | "ai_overview_reference";
export declare function fetchRelatedKeywords(input: {
    keyword: string;
    locationCode: number;
    languageCode: string;
    limit: number;
    depth?: number;
    includeClickstreamData?: boolean;
    ignoreSynonyms?: boolean;
}): Promise<DataforseoApiResponse<RelatedKeywordItem[]>>;
export declare function fetchKeywordSuggestions(input: {
    keyword: string;
    locationCode: number;
    languageCode: string;
    limit: number;
    includeClickstreamData?: boolean;
    ignoreSynonyms?: boolean;
    filters?: unknown[];
}): Promise<DataforseoApiResponse<LabsKeywordDataItem[]>>;
export declare function fetchKeywordIdeas(input: {
    keyword: string;
    locationCode: number;
    languageCode: string;
    limit: number;
    includeClickstreamData?: boolean;
    ignoreSynonyms?: boolean;
}): Promise<DataforseoApiResponse<LabsKeywordDataItem[]>>;
export declare function fetchDomainRankOverview(input: {
    target: string;
    locationCode: number;
    languageCode: string;
}): Promise<DataforseoApiResponse<DomainMetricsItem[]>>;
type RankedKeywordsPage = {
    items: DomainRankedKeywordItem[];
    totalCount: number | null;
};
export declare function fetchRankedKeywords(input: {
    target: string;
    locationCode: number;
    languageCode: string;
    limit: number;
    offset?: number;
    orderBy?: string[];
    filters?: unknown[];
    itemTypes?: DataforseoLabsItemType[];
}): Promise<DataforseoApiResponse<RankedKeywordsPage>>;
type RelevantPagesPage = {
    items: RelevantPagesItem[];
    totalCount: number | null;
};
export declare function fetchRelevantPages(input: {
    target: string;
    locationCode: number;
    languageCode: string;
    limit: number;
    offset?: number;
    orderBy?: string[];
    filters?: unknown[];
}): Promise<DataforseoApiResponse<RelevantPagesPage>>;
export declare function fetchKeywordOverview(input: {
    keywords: string[];
    locationCode: number;
    languageCode: string;
    includeClickstreamData?: boolean;
}): Promise<DataforseoApiResponse<KeywordOverviewItem[]>>;
export declare function fetchSerpCompetitors(input: {
    keywords: string[];
    locationCode: number;
    languageCode: string;
    itemTypes?: DataforseoLabsItemType[];
    includeSubdomains?: boolean;
    limit: number;
    offset?: number;
}): Promise<DataforseoApiResponse<SerpCompetitorItem[]>>;
export {};
