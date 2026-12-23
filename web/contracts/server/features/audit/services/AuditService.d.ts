import { AuditTrigger } from "@/shared/audit-schedule";
import { AuditStatus } from "@/shared/audit-status";
import { type BillingCustomerContext } from "@/server/billing/subscription";
import { type AuditLimitTier } from "@/server/features/audit/services/audit-capacity";
import { type LighthouseStrategy } from "@/server/lib/audit/types";
import { type AuditCrawlScope } from "@/shared/audit-scope";
declare function resolveAuditLimitTier(customer: BillingCustomerContext): Promise<AuditLimitTier>;
type AuditOptions = {
    startUrl: string;
    scope?: AuditCrawlScope;
    maxPages?: number;
    lighthouseStrategy?: LighthouseStrategy;
    limitTier: AuditLimitTier;
    renderJavaScript?: boolean;
    excludePaths?: string[];
};
declare function validateOptions(input: AuditOptions): Promise<{
    startUrl: string;
    scope: "domain" | "subfolder";
    pathPrefix: string | null;
    excludePaths: string[];
    maxPages: number;
    renderJavaScript: boolean;
    lighthouseStrategy: LighthouseStrategy;
}>;
declare function startAudit(input: AuditOptions & {
    actorUserId: string;
    billingCustomer: BillingCustomerContext;
    projectId: string;
    scheduledFor?: string;
}): Promise<{
    auditId: string;
    pathPrefix: string | null;
}>;
declare function getStatus(auditId: string, projectId: string): Promise<{
    id: string;
    trigger: AuditTrigger;
    scheduledFor: string | null;
    startUrl: string;
    status: AuditStatus;
    pagesCrawled: number;
    pagesTotal: number;
    lighthouseTotal: number;
    lighthouseCompleted: number;
    lighthouseFailed: number;
    currentPhase: string | null;
    excludePaths: string[];
    pathPrefix: string | null;
    errorCode: string | null;
    startedAt: string;
    completedAt: string | null;
}>;
declare function getHistory(projectId: string): Promise<{
    id: string;
    trigger: AuditTrigger;
    scheduledFor: string | null;
    startUrl: string;
    status: AuditStatus;
    pagesCrawled: number;
    pagesTotal: number;
    ranLighthouse: boolean;
    renderedJavaScript: boolean;
    startedAt: string;
    completedAt: string | null;
}[]>;
declare function getCrawlProgress(auditId: string, projectId: string): Promise<{
    url: string;
    statusCode: number;
    title: string;
    crawledAt: number;
}[]>;
declare function remove(auditId: string, projectId: string): Promise<void>;
export declare const AuditService: {
    readonly resolveAuditLimitTier: typeof resolveAuditLimitTier;
    readonly validateOptions: typeof validateOptions;
    readonly startAudit: typeof startAudit;
    readonly getStatus: typeof getStatus;
    readonly getCrawlProgress: typeof getCrawlProgress;
    readonly getHistory: typeof getHistory;
    readonly remove: typeof remove;
};
export {};
