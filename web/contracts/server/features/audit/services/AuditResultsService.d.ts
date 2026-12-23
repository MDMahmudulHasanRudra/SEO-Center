import type { z } from "zod";
import type { getAuditIssuesSchema, getAuditPagesSchema } from "@/types/schemas/audit";
/** Everything the results page shows outside the paged tables. */
declare function getSummary(auditId: string, projectId: string): Promise<{
    audit: {
        id: string;
        trigger: import("@/shared/audit-schedule").AuditTrigger;
        scheduledFor: string | null;
        startUrl: string;
        status: import("@/shared/audit-status").AuditStatus;
        pagesCrawled: number;
        pagesTotal: number;
        startedAt: string;
        completedAt: string | null;
        config: import("@/server/lib/audit/types").AuditConfig;
    };
    pageCount: number;
    issueCount: number;
    issueGroups: {
        issueType: string;
        severity: string;
        count: number;
    }[];
    fetchClassCounts: Record<"blocked" | "error" | "ok" | "rate_limited", number>;
    averageResponseMs: number;
    canonicalHost: string;
    lighthouse: {
        id: string;
        auditId: string;
        pageId: string;
        strategy: "desktop" | "mobile";
        performanceScore: number | null;
        accessibilityScore: number | null;
        bestPracticesScore: number | null;
        seoScore: number | null;
        lcpMs: number | null;
        cls: number | null;
        inpMs: number | null;
        ttfbMs: number | null;
        errorMessage: string | null;
        r2Key: string | null;
        payloadSizeBytes: number | null;
        pageUrl: string | null;
    }[];
}>;
declare function getPages(input: Omit<z.output<typeof getAuditPagesSchema>, "projectId">, projectId: string): Promise<{
    rows: {
        id: string;
        url: string;
        statusCode: number | null;
        redirectUrl: string | null;
        title: string | null;
        metaDescription: string | null;
        h1Count: number;
        wordCount: number;
        imagesTotal: number;
        imagesMissingAlt: number;
        fetchClass: "blocked" | "error" | "ok" | "rate_limited";
        responseTimeMs: number | null;
        isIndexable: boolean;
        crawlDepth: number | null;
        inSitemap: boolean;
        internalLinkCount: number;
        missingTitle: boolean;
    }[];
    totalCount: number;
}>;
declare function getIssues(input: Omit<z.output<typeof getAuditIssuesSchema>, "projectId">, projectId: string): Promise<{
    id: string;
    pageUrl: string;
    issueType: string;
    severity: "critical" | "info" | "warning";
    detailsJson: string | null;
}[]>;
export declare const AuditResultsService: {
    readonly getSummary: typeof getSummary;
    readonly getPages: typeof getPages;
    readonly getIssues: typeof getIssues;
};
export {};
