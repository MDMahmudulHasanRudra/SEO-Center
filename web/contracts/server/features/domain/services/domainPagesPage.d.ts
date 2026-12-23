import { z } from "zod";
import type { BillingCustomerContext } from "@/server/billing/subscription";
import type { ResearchScope } from "@/shared/researchScope";
import type { DomainKeywordsFilters } from "@/types/schemas/domain";
type DomainPagesSortMode = "traffic" | "keywords";
type DomainPagesSortOrder = "asc" | "desc";
declare const domainPagesPageResultSchema: z.ZodObject<{
    domain: z.ZodString;
    page: z.ZodNumber;
    pageSize: z.ZodNumber;
    totalCount: z.ZodNullable<z.ZodNumber>;
    hasMore: z.ZodBoolean;
    pages: z.ZodArray<z.ZodObject<{
        page: z.ZodString;
        relativePath: z.ZodNullable<z.ZodString>;
        organicTraffic: z.ZodNullable<z.ZodNumber>;
        keywords: z.ZodNullable<z.ZodNumber>;
    }, z.core.$strip>>;
    fetchedAt: z.ZodString;
}, z.core.$strip>;
type DomainPagesPageResult = z.infer<typeof domainPagesPageResultSchema>;
export declare function getPagesPage(input: {
    projectId: string;
    domain: string;
    scope?: ResearchScope;
    locationCode: number;
    languageCode: string;
    page: number;
    pageSize: number;
    sortMode: DomainPagesSortMode;
    sortOrder: DomainPagesSortOrder;
    filters: DomainKeywordsFilters;
    search?: string;
}, billingCustomer: BillingCustomerContext): Promise<DomainPagesPageResult>;
export {};
