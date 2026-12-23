import type { WorkflowStep } from "cloudflare:workers";
import type { BillingCustomerContext } from "@/server/billing/subscription";
import type { AuditConfig } from "@/server/lib/audit/types";
import type { CrawlerAccess } from "@/shared/crawler-access";
import type { RenderUsage } from "@/shared/audit-rendering";
type AuditPhasesParams = {
    auditId: string;
    workflowInstanceId: string;
    billingCustomer: BillingCustomerContext;
    projectId: string;
    startUrl: string;
    config: AuditConfig;
    access?: CrawlerAccess | null;
    renderUsage: RenderUsage;
    /** A metered rendered audit's credit hold, which the crawl must stay in. */
    renderHold?: {
        deadlineAt: number;
        credits: number;
    };
};
export declare function runAuditPhases(step: WorkflowStep, params: AuditPhasesParams): Promise<void>;
type LighthousePhaseParams = {
    auditId: string;
    workflowInstanceId: string;
    billingCustomer: BillingCustomerContext;
    projectId: string;
    startUrl: string;
    config: AuditConfig;
};
export declare function runLighthousePhase(step: WorkflowStep, params: LighthousePhaseParams): Promise<void>;
export {};
