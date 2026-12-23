import { type AuditErrorInfo } from "@/server/lib/audit/audit-errors";
type RunningAudit = {
    id: string;
    workflowInstanceId: string | null;
    startedAt: string;
    currentPhase: string | null;
};
/**
 * If the audit's workflow instance is dead (errored/terminated) or gone,
 * flip the row to failed with a classified error. Returns the error info
 * when the row was flipped, null when the audit is genuinely still running.
 */
export declare function reconcileRunningAudit(audit: RunningAudit): Promise<AuditErrorInfo | null>;
/** Cron watchdog: sweep stale running audits and reconcile each. */
export declare function reconcileStaleAudits(): Promise<void>;
export {};
