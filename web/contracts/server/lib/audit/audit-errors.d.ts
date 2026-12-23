/**
 * Classification of audit failures into a closed error-code vocabulary.
 *
 * Codes are written to audits.error_code by the workflow's mark-failed step
 * and by the stale-audit reconciler (which reads the message off the dead
 * Workflows instance). Keeping the vocabulary closed makes failures
 * aggregable in SQL and lets the UI map codes to friendly copy without
 * leaking raw infrastructure errors to users.
 */
declare const AUDIT_ERROR_CODES: readonly ["step_timeout", "oom", "cpu_limit", "db_error", "step_output_too_large", "workflow_internal", "instance_lost", "unknown"];
export type AuditErrorCode = (typeof AUDIT_ERROR_CODES)[number];
export interface AuditErrorInfo {
    errorCode: AuditErrorCode;
    errorDetail: string;
}
/**
 * Classify an error (thrown in the workflow, or read back from a dead
 * Workflows instance) into an AuditErrorCode. Matches the exact failure
 * messages observed in production instances.
 */
export declare function classifyAuditError(error: unknown): AuditErrorInfo;
export {};
