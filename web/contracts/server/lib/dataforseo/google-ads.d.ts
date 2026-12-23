import type { LabsMonthlySearch } from "@/server/lib/dataforseo/labs";
import { type DataforseoApiResponse } from "@/server/lib/dataforseo/envelope";
export interface AdsKeywordItem {
    keyword?: string | null;
    search_volume?: number | null;
    cpc?: number | null;
    /** "LOW" | "MEDIUM" | "HIGH" bucket (Labs reports a 0-1 ratio instead). */
    competition?: string | null;
    /** 0-100 competition scale; the app stores a 0-1 ratio. */
    competition_index?: number | null;
    monthly_searches?: LabsMonthlySearch[] | null;
    [key: string]: unknown;
}
export type AdsKeywordIdeaItem = AdsKeywordItem;
/** Whether Google Ads search_volume accepts this keyword text. */
export declare function isAdsKeyword(keyword: string): boolean;
export declare function fetchAdsSearchVolume(input: {
    keywords: string[];
    locationCode: number;
    languageCode: string;
    /**
     * Canonical DataForSEO location_name (e.g. "Pittsburgh,Pennsylvania,United
     * States"). Google Ads accepts any geotarget, so this scopes volume / CPC /
     * competition to a city or region instead of the whole country.
     */
    locationName?: string;
}): Promise<DataforseoApiResponse<AdsKeywordItem[]>>;
export declare function fetchAdsKeywordIdeas(input: {
    keyword: string;
    locationCode: number;
    languageCode: string;
    limit: number;
}): Promise<DataforseoApiResponse<AdsKeywordIdeaItem[]>>;
