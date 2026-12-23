import { AuditStatus } from "@/shared/audit-status";
import { AuditTrigger } from "@/shared/audit-schedule";
import { insertIssues } from "./auditIssueWrites";
import type { DetectedIssue } from "@/server/lib/audit/issues/page-reporters";
import type { AuditConfig, CrawledPageResult, LighthouseResult } from "@/server/lib/audit/types";
import type { PageFetchClass } from "@/shared/audit-fetch-class";
declare function createAudit(data: {
    id: string;
    projectId: string;
    trigger: AuditTrigger;
    scheduledFor: string | null;
    startedByUserId: string;
    startUrl: string;
    workflowInstanceId: string;
    config: AuditConfig;
    pagesTotal: number;
    lighthouseTotal: number;
}): Promise<{
    id: string;
} | undefined>;
/** Records where the crawl really starts, once the workflow has probed the site. */
declare function updateAuditStart(auditId: string, startUrl: string, config: AuditConfig): Promise<void>;
declare function updateAuditProgress(auditId: string, workflowInstanceId: string, data: {
    pagesCrawled?: number;
    pagesTotal?: number;
    lighthouseTotal?: number;
    lighthouseCompleted?: number;
    lighthouseFailed?: number;
    currentPhase?: string;
}): Promise<void>;
declare function completeAudit(auditId: string, workflowInstanceId: string, data: {
    status: AuditStatus.Completed | AuditStatus.Refused;
    pagesCrawled: number;
    pagesTotal: number;
}): Promise<void>;
declare function failAudit(auditId: string, workflowInstanceId: string, errorInfo?: {
    errorCode: string;
    errorDetail: string;
    failedPhase: string | null;
}): Promise<void>;
declare function getAuditForWorkflow(auditId: string, workflowInstanceId: string): Promise<{
    completedAt: string | null;
    config: string;
    currentPhase: string | null;
    errorCode: string | null;
    errorDetail: string | null;
    failedPhase: string | null;
    id: string;
    lighthouseCompleted: number;
    lighthouseFailed: number;
    lighthouseTotal: number;
    pagesCrawled: number;
    pagesTotal: number;
    projectId: string;
    scheduledFor: string | null;
    startUrl: string;
    startedAt: string;
    startedByUserId: string;
    status: AuditStatus;
    trigger: AuditTrigger;
    workflowInstanceId: string | null;
} | undefined>;
/**
 * Persist one crawled sub-batch (pages + per-page issues). Called inside the
 * crawl-chunk Workflow step so results land in the app DB incrementally
 * instead of accumulating in memory until finalize. Link edges go to the
 * audit's scratchpad DO, not here.
 *
 * Idempotent on step retry: callers assign deterministic page ids
 * (deterministicAuditRowId) and issue ids are derived from stable content.
 * Page rows upsert (a retried fetch may legitimately differ — last attempt
 * wins); issues are insert-or-ignore.
 */
declare function insertCrawledBatch(auditId: string, pages: CrawledPageResult[], issues: DetectedIssue[]): Promise<void>;
declare function insertLighthouseResults(auditId: string, lighthouseResults: LighthouseResult[]): Promise<void>;
declare function getAuditForProject(auditId: string, projectId: string): Promise<{
    completedAt: string | null;
    config: string;
    currentPhase: string | null;
    errorCode: string | null;
    errorDetail: string | null;
    failedPhase: string | null;
    id: string;
    lighthouseCompleted: number;
    lighthouseFailed: number;
    lighthouseTotal: number;
    pagesCrawled: number;
    pagesTotal: number;
    projectId: string;
    scheduledFor: string | null;
    startUrl: string;
    startedAt: string;
    startedByUserId: string;
    status: AuditStatus;
    trigger: AuditTrigger;
    workflowInstanceId: string | null;
} | undefined>;
declare function getLatestAuditForProject(projectId: string): Promise<{
    completedAt: string | null;
    config: string;
    currentPhase: string | null;
    errorCode: string | null;
    errorDetail: string | null;
    failedPhase: string | null;
    id: string;
    lighthouseCompleted: number;
    lighthouseFailed: number;
    lighthouseTotal: number;
    pagesCrawled: number;
    pagesTotal: number;
    projectId: string;
    scheduledFor: string | null;
    startUrl: string;
    startedAt: string;
    startedByUserId: string;
    status: AuditStatus;
    trigger: AuditTrigger;
    workflowInstanceId: string | null;
} | undefined>;
declare function getPagesForAudit(auditId: string): Promise<{
    id: string;
    url: string;
    statusCode: number | null;
    fetchClass: "blocked" | "error" | "ok" | "rate_limited";
    redirectUrl: string | null;
    title: string | null;
    metaDescription: string | null;
    wordCount: number;
    isIndexable: boolean;
    crawlDepth: number | null;
    inSitemap: boolean;
    internalLinkCount: number;
    responseTimeMs: number | null;
}[]>;
/** How many of an audit's pages ended in each fetch outcome. */
declare function countPagesByFetchClass(auditId: string): Promise<Record<PageFetchClass, number>>;
declare function hasPagesForAudit(auditId: string): Promise<boolean>;
declare function getAuditsByProject(projectId: string): Promise<{
    id: string;
    projectId: string;
    trigger: AuditTrigger;
    scheduledFor: string | null;
    startedByUserId: string;
    startUrl: string;
    status: AuditStatus;
    workflowInstanceId: string | null;
    config: string;
    pagesCrawled: number;
    pagesTotal: number;
    lighthouseTotal: number;
    lighthouseCompleted: number;
    lighthouseFailed: number;
    currentPhase: string | null;
    errorCode: string | null;
    errorDetail: string | null;
    failedPhase: string | null;
    startedAt: string;
    completedAt: string | null;
}[]>;
declare function getAuditUsageForOrganization(organizationId: string, projectId: string): Promise<{
    capacityUnits: number;
    retainedUnits: number;
    runningCount: number;
    scheduledCount: number;
    projectRunningCount: number;
    scheduledAuditId: string | null;
}>;
declare function countRunningAudits(): Promise<number>;
declare function hasAuditInOrganization(organizationId: string): Promise<boolean>;
declare function getLighthouseResultById(input: {
    lighthouseResultId: string;
    projectId: string;
}): Promise<{
    lighthouse: {
        accessibilityScore: number | null;
        auditId: string;
        bestPracticesScore: number | null;
        cls: number | null;
        errorMessage: string | null;
        id: string;
        inpMs: number | null;
        lcpMs: number | null;
        pageId: string;
        payloadSizeBytes: number | null;
        performanceScore: number | null;
        r2Key: string | null;
        seoScore: number | null;
        strategy: "desktop" | "mobile";
        ttfbMs: number | null;
    };
    page: {
        auditId: string;
        canonicalUrl: string | null;
        contentHash: string | null;
        crawlDepth: number | null;
        externalLinkCount: number;
        fetchClass: "blocked" | "error" | "ok" | "rate_limited";
        h1Count: number;
        h2Count: number;
        h3Count: number;
        h4Count: number;
        h5Count: number;
        h6Count: number;
        hasStructuredData: boolean;
        headerCanonicalUrl: string | null;
        id: string;
        imagesMissingAlt: number;
        imagesTotal: number;
        inSitemap: boolean;
        internalLinkCount: number;
        isIndexable: boolean;
        metaDescription: string | null;
        ogDescription: string | null;
        ogImage: string | null;
        ogTitle: string | null;
        redirectUrl: string | null;
        responseTimeMs: number | null;
        robotsMeta: string | null;
        statusCode: number | null;
        title: string | null;
        url: string;
        wordCount: number;
        xRobotsTag: string | null;
    } | undefined;
    audit: {
        completedAt: string | null;
        config: string;
        currentPhase: string | null;
        errorCode: string | null;
        errorDetail: string | null;
        failedPhase: string | null;
        id: string;
        lighthouseCompleted: number;
        lighthouseFailed: number;
        lighthouseTotal: number;
        pagesCrawled: number;
        pagesTotal: number;
        projectId: string;
        scheduledFor: string | null;
        startUrl: string;
        startedAt: string;
        startedByUserId: string;
        status: AuditStatus;
        trigger: AuditTrigger;
        workflowInstanceId: string | null;
    };
} | null>;
declare function deleteAuditForProject(auditId: string, projectId: string): Promise<void>;
export declare const AuditRepository: {
    readonly schedules: {
        get: (projectId: string) => Promise<{
            projectId: string;
            scheduleInterval: "manual" | "monthly" | "weekly";
            nextRunAt: string | null;
            startUrl: string;
            scope: "domain" | "subfolder";
            maxPages: number;
            excludePaths: string;
            renderJavaScript: boolean;
            lighthouseStrategy: "auto" | "none";
            lastScheduledRunAt: string | null;
            lastSkipReason: import("@/shared/audit-schedule").AuditSkipReason | null;
            retryAfter: string | null;
            revision: number;
            createdAt: string;
            updatedAt: string;
        }>;
        save: ({ projectId, revision }: {
            projectId: string;
            revision: number;
        }, settings: (Pick<{
            createdAt: string;
            excludePaths: string;
            lastScheduledRunAt: string | null;
            lastSkipReason: import("@/shared/audit-schedule").AuditSkipReason | null;
            lighthouseStrategy: "auto" | "none";
            maxPages: number;
            nextRunAt: string | null;
            projectId: string;
            renderJavaScript: boolean;
            retryAfter: string | null;
            revision: number;
            scheduleInterval: "manual" | "monthly" | "weekly";
            scope: "domain" | "subfolder";
            startUrl: string;
            updatedAt: string;
        }, "excludePaths" | "lighthouseStrategy" | "maxPages" | "renderJavaScript" | "scope" | "startUrl"> & {
            scheduleInterval: Exclude<"manual" | "monthly" | "weekly", "manual">;
            nextRunAt: string;
        }) | null) => Promise<{
            createdAt: string;
            excludePaths: string;
            lastScheduledRunAt: string | null;
            lastSkipReason: import("@/shared/audit-schedule").AuditSkipReason | null;
            lighthouseStrategy: "auto" | "none";
            maxPages: number;
            nextRunAt: string | null;
            projectId: string;
            renderJavaScript: boolean;
            retryAfter: string | null;
            revision: number;
            scheduleInterval: "manual" | "monthly" | "weekly";
            scope: "domain" | "subfolder";
            startUrl: string;
            updatedAt: string;
        }>;
        listDue: (now: string) => Promise<{
            schedule: {
                projectId: string;
                scheduleInterval: "manual" | "monthly" | "weekly";
                nextRunAt: string | null;
                startUrl: string;
                scope: "domain" | "subfolder";
                maxPages: number;
                excludePaths: string;
                renderJavaScript: boolean;
                lighthouseStrategy: "auto" | "none";
                lastScheduledRunAt: string | null;
                lastSkipReason: import("@/shared/audit-schedule").AuditSkipReason | null;
                retryAfter: string | null;
                revision: number;
                createdAt: string;
                updatedAt: string;
            };
            organizationId: string;
        }[]>;
        updateSlot: (observed: {
            createdAt: string;
            excludePaths: string;
            lastScheduledRunAt: string | null;
            lastSkipReason: import("@/shared/audit-schedule").AuditSkipReason | null;
            lighthouseStrategy: "auto" | "none";
            maxPages: number;
            nextRunAt: string | null;
            projectId: string;
            renderJavaScript: boolean;
            retryAfter: string | null;
            revision: number;
            scheduleInterval: "manual" | "monthly" | "weekly";
            scope: "domain" | "subfolder";
            startUrl: string;
            updatedAt: string;
        }, organizationId: string, changes: Partial<Pick<{
            createdAt: string;
            excludePaths: string;
            lastScheduledRunAt: string | null;
            lastSkipReason: import("@/shared/audit-schedule").AuditSkipReason | null;
            lighthouseStrategy: "auto" | "none";
            maxPages: number;
            nextRunAt: string | null;
            projectId: string;
            renderJavaScript: boolean;
            retryAfter: string | null;
            revision: number;
            scheduleInterval: "manual" | "monthly" | "weekly";
            scope: "domain" | "subfolder";
            startUrl: string;
            updatedAt: string;
        }, "retryAfter" | "lastSkipReason" | "lastScheduledRunAt">> & {
            nextRunAt: string;
        }) => Promise<{
            createdAt: string;
            excludePaths: string;
            lastScheduledRunAt: string | null;
            lastSkipReason: import("@/shared/audit-schedule").AuditSkipReason | null;
            lighthouseStrategy: "auto" | "none";
            maxPages: number;
            nextRunAt: string | null;
            projectId: string;
            renderJavaScript: boolean;
            retryAfter: string | null;
            revision: number;
            scheduleInterval: "manual" | "monthly" | "weekly";
            scope: "domain" | "subfolder";
            startUrl: string;
            updatedAt: string;
        } | undefined>;
    };
    readonly createAudit: typeof createAudit;
    readonly updateAuditStart: typeof updateAuditStart;
    readonly updateAuditProgress: typeof updateAuditProgress;
    readonly completeAudit: typeof completeAudit;
    readonly failAudit: typeof failAudit;
    readonly getAuditForWorkflow: typeof getAuditForWorkflow;
    readonly insertCrawledBatch: typeof insertCrawledBatch;
    readonly insertIssues: typeof insertIssues;
    readonly insertLighthouseResults: typeof insertLighthouseResults;
    readonly getAuditForProject: typeof getAuditForProject;
    readonly getLatestAuditForProject: typeof getLatestAuditForProject;
    readonly getPagesForAudit: typeof getPagesForAudit;
    readonly countPagesByFetchClass: typeof countPagesByFetchClass;
    readonly hasPagesForAudit: typeof hasPagesForAudit;
    readonly getAuditsByProject: typeof getAuditsByProject;
    readonly getAuditUsageForOrganization: typeof getAuditUsageForOrganization;
    readonly countRunningAudits: typeof countRunningAudits;
    readonly hasAuditInOrganization: typeof hasAuditInOrganization;
    readonly getLighthouseResultById: typeof getLighthouseResultById;
    readonly deleteAuditForProject: typeof deleteAuditForProject;
};
export {};
