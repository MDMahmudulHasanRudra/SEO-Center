import { z } from "zod";
import type { BillingCustomerContext } from "@/server/billing/subscription";
import type { ResearchScope } from "@/shared/researchScope";
import { type DomainKeywordsSortMode, type DomainKeywordsSortOrder } from "@/server/features/domain/services/domainKeywordFilters";
import type { DomainKeywordsFilters } from "@/types/schemas/domain";
declare const domainKeywordsPageResultSchema: z.ZodObject<{
    domain: z.ZodString;
    page: z.ZodNumber;
    pageSize: z.ZodNumber;
    totalCount: z.ZodNullable<z.ZodNumber>;
    hasMore: z.ZodBoolean;
    keywords: z.ZodArray<z.ZodObject<{
        keyword: z.ZodString;
        position: z.ZodNullable<z.ZodNumber>;
        searchVolume: z.ZodNullable<z.ZodNumber>;
        traffic: z.ZodNullable<z.ZodNumber>;
        cpc: z.ZodNullable<z.ZodNumber>;
        url: z.ZodNullable<z.ZodString>;
        relativeUrl: z.ZodNullable<z.ZodString>;
        keywordDifficulty: z.ZodNullable<z.ZodNumber>;
    }, z.core.$strip>>;
    fetchedAt: z.ZodString;
}, z.core.$strip>;
type DomainKeywordsPageResult = z.infer<typeof domainKeywordsPageResultSchema>;
export declare function getKeywordsPage(input: {
    projectId: string;
    domain: string;
    scope?: ResearchScope;
    locationCode: number;
    languageCode: string;
    page: number;
    pageSize: number;
    sortMode: DomainKeywordsSortMode;
    sortOrder: DomainKeywordsSortOrder;
    filters: DomainKeywordsFilters;
    search?: string;
}, billingCustomer: BillingCustomerContext): Promise<DomainKeywordsPageResult>;
export {};
