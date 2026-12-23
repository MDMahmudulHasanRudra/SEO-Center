import { WorkflowEntrypoint, type WorkflowEvent, type WorkflowStep } from "cloudflare:workers";
import type { BillingCustomerContext } from "@/server/billing/subscription";
import { type SealedCrawlerAccess } from "@/server/features/audit/services/CrawlerCredentialService";
import { type RenderingLock } from "@/server/lib/audit/rendering-billing";
import type { AuditConfig } from "@/server/lib/audit/types";
interface AuditParams {
    auditId: string;
    billingCustomer: BillingCustomerContext;
    projectId: string;
    startUrl: string;
    config: AuditConfig;
    /**
     * Crawler-access credential (Shopify signature) for the audited host.
     * Carried in workflow params, never in `config`: config is persisted on the
     * audit row and returned to the client. Params are persisted by the workflow
     * engine too, so the values stay encrypted here and are decrypted in memory
     * below, outside any step whose result would be checkpointed.
     */
    access?: SealedCrawlerAccess | null;
    /** Credits held for a hosted rendered audit, settled when the audit ends. */
    renderLocks?: RenderingLock[];
}
export declare class SiteAuditWorkflow extends WorkflowEntrypoint<Env, AuditParams> {
    run(event: WorkflowEvent<AuditParams>, step: WorkflowStep): Promise<void>;
    private runScoped;
}
export {};
