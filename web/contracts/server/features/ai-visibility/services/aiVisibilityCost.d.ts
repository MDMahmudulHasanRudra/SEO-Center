import type { SearchProvider } from "../providers/search";
import { type AiCostEstimate, type AiEngine } from "@/shared/ai-visibility";
import type { EstimateAiCostInput } from "@/types/schemas/ai-visibility";
type Mode = "live" | "queued";
type Market = {
    projectId: string;
    locationCode: number;
    languageCode: string;
};
export declare function aiProvider(engines: AiEngine[], market: Market, mode: Mode): Promise<SearchProvider>;
/** Live and model calls each have one hold. Queued calls round per engine batch. */
export declare function aiCostForAnswers(engines: readonly AiEngine[], promptCount: number, hosted: boolean, mode: Mode, provider?: SearchProvider): {
    providerCostUsd: number;
    costCredits: number;
    costUsd: number;
};
export declare function estimateCost(input: EstimateAiCostInput): Promise<AiCostEstimate>;
export {};
