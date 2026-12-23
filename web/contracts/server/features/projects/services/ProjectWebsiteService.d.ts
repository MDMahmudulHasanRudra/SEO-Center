import { type BillingCustomerContext } from "@/server/billing/subscription";
import type { ContextAuthor } from "@/types/schemas/projectContext";
import { type SaveProjectWebsiteSetup } from "@/types/schemas/projectWebsite";
declare function research(projectId: string, website: string, customer: BillingCustomerContext): Promise<{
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
declare function save(input: SaveProjectWebsiteSetup, customer: BillingCustomerContext, author: ContextAuthor, { runSeededTracking }?: {
    runSeededTracking?: boolean | undefined;
}): Promise<{
    project: {
        id: string;
        organizationId: string;
        name: string;
        brandName: string | null;
        domain: string | null;
        locationCode: number;
        languageCode: string;
        createdAt: string;
        archivedAt: string | null;
        aiResearchKeywords: string | null;
        indexnowKey: string | null;
        analyticsProvider: import("@/shared/analytics").AnalyticsProvider | null;
    };
    seededTracking: boolean;
    keywordsIgnored: boolean;
}>;
export declare const ProjectWebsiteService: {
    research: typeof research;
    save: typeof save;
};
export {};
