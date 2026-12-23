import { z } from "zod";
import type { BillingCustomerContext } from "@/server/billing/subscription";
import type { ResearchScope } from "@/shared/researchScope";
import { getKeywordsPage } from "@/server/features/domain/services/domainKeywordsPage";
import { getPagesPage } from "@/server/features/domain/services/domainPagesPage";
declare const domainOverviewResultSchema: z.ZodObject<{
    domain: z.ZodString;
    organicTraffic: z.ZodNullable<z.ZodNumber>;
    organicKeywords: z.ZodNullable<z.ZodNumber>;
    hasData: z.ZodBoolean;
    fetchedAt: z.ZodString;
}, z.core.$strip>;
type DomainOverviewResult = z.infer<typeof domainOverviewResultSchema> & {
    /** Requested research scope, echoed for display. */
    scope: ResearchScope;
    displayTarget: string;
};
declare function getOverview(input: {
    projectId: string;
    domain: string;
    scope?: ResearchScope;
    locationCode: number;
    languageCode: string;
}, billingCustomer: BillingCustomerContext): Promise<DomainOverviewResult>;
declare function getSuggestedKeywords(input: {
    domain: string;
    scope?: ResearchScope;
    locationCode: number;
    languageCode: string;
    organizationId: string;
    projectId: string;
}, billingCustomer: BillingCustomerContext): Promise<Array<{
    keyword: string;
    position: number | null;
    searchVolume: number | null;
    traffic: number | null;
    cpc: number | null;
    keywordDifficulty: number | null;
}>>;
export declare const DomainService: {
    readonly getOverview: typeof getOverview;
    readonly getSuggestedKeywords: typeof getSuggestedKeywords;
    readonly getKeywordsPage: typeof getKeywordsPage;
    readonly getPagesPage: typeof getPagesPage;
};
export {};
