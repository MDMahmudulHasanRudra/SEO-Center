import { type LlmResponseResult } from "@/server/lib/dataforseoLlmSchemas";
import { type LlmResponseModelSlug } from "@/server/lib/dataforseo/llm-models";
import { type DataforseoApiResponse } from "@/server/lib/dataforseo/envelope";
export declare const LLM_RESPONSE_WEB_SEARCH_DEFAULT = true;
type LlmResponsesInput = {
    retryConcurrency?: () => boolean;
    userPrompt: string;
    modelSlug: LlmResponseModelSlug;
    modelName: string;
    webSearch?: boolean;
    maxOutputTokens?: number;
    /** Two-letter ISO country code used to geolocate the web-search component. */
    webSearchCountryCode?: string;
};
export declare function fetchLlmResponse(input: LlmResponsesInput): Promise<DataforseoApiResponse<LlmResponseResult>>;
export {};
