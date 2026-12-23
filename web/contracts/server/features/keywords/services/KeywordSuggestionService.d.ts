import type { EnsuredProject } from "@/middleware/ensure-user/types";
import type { BillingCustomerContext } from "@/server/billing/subscription";
import { KeywordSuggestionReason } from "@/shared/keyword-suggestions";
declare function getSuggestions(project: Pick<EnsuredProject, "id" | "domain">): Promise<{
    goalKeyword: {
        keyword: string;
        reason: KeywordSuggestionReason;
    } | null;
    suggestions: {
        reason: KeywordSuggestionReason;
        keyword: string;
    }[];
    canGenerate: boolean;
    searchConsoleConnected: boolean;
}>;
/**
 * Saves topics for a project that has none, from the same website research
 * AI visibility setup runs, without competitors. They go in the same Prompt
 * Research keywords, so setup later reuses them. Nothing here touches AI
 * visibility setup or creates a tracker, so nothing recurring is billed.
 */
declare function generate(project: EnsuredProject, customer: BillingCustomerContext): Promise<void>;
export declare const KeywordSuggestionService: {
    getSuggestions: typeof getSuggestions;
    generate: typeof generate;
};
export {};
