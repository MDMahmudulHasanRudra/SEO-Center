import type { RankTrackingConfig } from "@/types/schemas/rank-tracking";
export type SerpProvider = "dataforseo" | "cloro";
export declare enum SerpPricing {
    DataForSEO = "dataforseo",
    Cloro = "cloro",
    Both = "both"
}
export declare function chooseSerpProvider(options?: {
    locationCode?: number;
    depth?: number;
}): Promise<SerpProvider>;
/** Only a future check with multiple eligible providers needs both prices. */
export declare function getSerpPricing({ locationCode, serpDepth, }: RankSettings): Promise<SerpPricing>;
type RankSettings = Pick<RankTrackingConfig, "locationCode" | "devices" | "serpDepth">;
export declare function quoteRankCheck(pricing: SerpPricing | SerpProvider, keywords: readonly string[], { devices, serpDepth: requestedDepth }: RankSettings): {
    costCredits: number;
    costUsd: number;
};
/** The next manual check and its preview share one draw. Finishing the
 * check changes lastCheckedAt, so the next check gets a fresh draw. */
export declare function resolveRankCheckSerpPlan(config: RankSettings & Pick<RankTrackingConfig, "id" | "lastCheckedAt">, keywords: readonly string[], maxCostCredits?: number): Promise<{
    costCredits: number;
    costUsd: number;
    serpProvider: SerpPricing.DataForSEO | SerpPricing.Cloro;
    pricing: SerpPricing;
}>;
export {};
