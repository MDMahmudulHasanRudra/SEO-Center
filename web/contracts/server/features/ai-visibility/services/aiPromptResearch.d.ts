import { type BillingCustomerContext } from "@/server/billing/subscription";
import { type AiPromptResearchResult } from "@/shared/ai-visibility";
import { type ResearchAiPromptsInput, type UpdateAiResearchKeywordsInput } from "@/types/schemas/aiPromptResearch";
/**
 * Saved keywords first, then tracker topics the user added. Tracked topics
 * are always listed, so they are named for callers that edit the saved ones.
 */
export declare function listAiResearchKeywords(input: {
    projectId: string;
}): Promise<{
    keywords: string[];
    trackedTopics: string[];
}>;
/** Edits the saved keywords. The app and the MCP both edit through here. */
export declare function updateAiResearchKeywords(input: UpdateAiResearchKeywordsInput): Promise<{
    keywords: string[];
    trackedTopics: string[];
}>;
export declare function researchAiPrompts(input: ResearchAiPromptsInput, customer: BillingCustomerContext): Promise<AiPromptResearchResult>;
export declare function runPromptResearch(input: {
    deadline: number;
    generationInput: string;
    projectId: string;
}, customer: BillingCustomerContext, runId: string): Promise<{
    count: number;
}>;
