import { type DomainRankedKeywordItem } from "@/server/lib/dataforseo";
export declare function mapKeywordItem(item: DomainRankedKeywordItem): {
    keyword: string;
    position: number | null;
    searchVolume: number | null;
    traffic: number | null;
    cpc: number | null;
    url: string | null;
    relativeUrl: string | null;
    keywordDifficulty: number | null;
} | null;
