import type { createDataforseoClient } from "@/server/lib/dataforseo/client";
import { type AdsKeywordItem } from "@/server/lib/dataforseo/google-ads";
import type { CreditFeature } from "@/shared/billing-credit-features";
import type { MonthlySearch } from "@/types/keywords";
type DataforseoClient = ReturnType<typeof createDataforseoClient>;
type KeywordMetricsClient = {
    labs: Pick<DataforseoClient["labs"], "keywordOverview">;
    keywords: Pick<DataforseoClient["keywords"], "adsSearchVolume">;
};
/**
 * Google Ads search volume for the keywords Ads accepts. One rejected keyword
 * fails the whole task, so rejected ones are skipped and get no Ads metrics.
 */
export declare function fetchAdsSearchVolumeForKeywords(client: KeywordMetricsClient, params: Parameters<KeywordMetricsClient["keywords"]["adsSearchVolume"]>[0]): Promise<AdsKeywordItem[]>;
export type KeywordMetricRow = {
    keyword: string;
    searchVolume: number | null;
    cpc: number | null;
    competition: number | null;
    competitionLevel: string | null;
    keywordDifficulty: number | null;
    intent: string | null;
    monthlySearches: MonthlySearch[];
};
export declare function fetchKeywordMetricsForList(client: KeywordMetricsClient, params: {
    keywords: string[];
    locationCode: number;
    languageCode: string;
    creditFeature: CreditFeature;
    includeClickstreamData?: boolean;
    locationName?: string;
}): Promise<KeywordMetricRow[]>;
export {};
