import { type BillingCustomerContext } from "@/server/billing/subscription";
import { type WebsiteResearch } from "@/types/schemas/projectWebsite";
export declare function getAiResearchSetup(projectId: string): Promise<{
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
/**
 * Starts the paid setup once; a running or reviewable run is left as is. A
 * project without a website takes it here, so its research runs in the same
 * workflow and a reload finds it again.
 */
export declare function startAiResearchSetup(input: {
    projectId: string;
    website?: string;
}, customer: BillingCustomerContext, { runSeededTracking }?: {
    runSeededTracking?: boolean | undefined;
}): Promise<{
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
/** The paid setup itself. Runs in the AI visibility workflow, once per start. */
export declare function runAiResearchSetup(input: {
    projectId: string;
}, customer: BillingCustomerContext, { runSeededTracking }?: {
    runSeededTracking?: boolean | undefined;
}): Promise<{
    review: WebsiteResearch | null;
}>;
