import { getTracker } from "./aiVisibilityState";
import { saveTracker } from "./aiVisibilitySetup";
import { estimateCost } from "./aiVisibilityCost";
import { setSchedule } from "./aiVisibilitySchedule";
import { runCheck, getRun } from "./aiVisibilityRuns";
import { loadAiResults, loadAiSources, loadAiAnswer, loadAiPageResults } from "./aiVisibilityResults";
import { exportAiData } from "./aiVisibilityExport";
import { loadAiTrend, loadAiTrendBreakdown } from "./aiVisibilityTrend";
import { listAiResearchKeywords, researchAiPrompts, updateAiResearchKeywords } from "./aiPromptResearch";
import type { GenerateAiPromptsInput } from "@/types/schemas/aiPromptSuggestions";
import type { BillingCustomerContext } from "@/server/billing/subscription";
export declare const AiVisibilityService: {
    generatePrompts: (input: GenerateAiPromptsInput, billing: BillingCustomerContext) => Promise<{
        topic: string;
        prompts: string[];
    }>;
    getResearchSetup: (input: {
        projectId: string;
    }) => Promise<{
        missingOverview: boolean;
        missingCompetitors: boolean;
        keywords: string[];
        status: "failed" | "none" | "ready" | "review" | "running";
        review: {
            name: string;
            domain: string;
            overview: string;
            competitors: {
                name: string;
                domain: string;
                notes: string;
                sourceUrl: string;
            }[];
            preserveCompetitors: boolean;
            suggestedTopics: {
                name: string;
                prompts: string[];
            }[];
            suggestedKeywords: string[];
        } | null | undefined;
        failure: "subrequest_limit" | "website_unreadable" | null | undefined;
    }>;
    startResearchSetup: (input: {
        projectId: string;
        website?: string;
    }, billing: BillingCustomerContext, options?: {
        runSeededTracking?: boolean;
    }) => Promise<{
        missingOverview: boolean;
        missingCompetitors: boolean;
        keywords: string[];
        status: "failed" | "none" | "ready" | "review" | "running";
        review: {
            name: string;
            domain: string;
            overview: string;
            competitors: {
                name: string;
                domain: string;
                notes: string;
                sourceUrl: string;
            }[];
            preserveCompetitors: boolean;
            suggestedTopics: {
                name: string;
                prompts: string[];
            }[];
            suggestedKeywords: string[];
        } | null | undefined;
        failure: "subrequest_limit" | "website_unreadable" | null | undefined;
        started: boolean;
    }>;
    researchPrompts: typeof researchAiPrompts;
    listResearchKeywords: typeof listAiResearchKeywords;
    updateResearchKeywords: typeof updateAiResearchKeywords;
    getTracker: typeof getTracker;
    saveTracker: typeof saveTracker;
    estimateCost: typeof estimateCost;
    setSchedule: typeof setSchedule;
    runCheck: typeof runCheck;
    getRun: typeof getRun;
    getResults: typeof loadAiResults;
    getPageResults: typeof loadAiPageResults;
    getSources: typeof loadAiSources;
    getTrend: typeof loadAiTrend;
    getTrendBreakdown: typeof loadAiTrendBreakdown;
    getAnswer: typeof loadAiAnswer;
    exportData: typeof exportAiData;
};
