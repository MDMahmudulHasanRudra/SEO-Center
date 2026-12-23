import type { BillingCustomerContext } from "@/server/billing/subscription";
type ResearchedProject = {
    id: string;
    name: string;
    brandName: string | null;
    domain: string | null;
    locationCode: number;
    languageCode: string;
};
/** Internal research for callers that have already checked admission credits. */
export declare function researchWebsite(website: string, project: ResearchedProject, customer: BillingCustomerContext, { skipCompetitors, promptSavedTopics, }?: {
    promptSavedTopics?: boolean | undefined;
    skipCompetitors?: boolean | undefined;
}): Promise<{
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
}>;
export {};
