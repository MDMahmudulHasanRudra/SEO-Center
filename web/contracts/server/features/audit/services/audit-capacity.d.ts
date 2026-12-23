import type { LighthouseStrategy } from "@/server/lib/audit/types";
export declare const SCHEDULED_AUDIT_LIMITS: {
    readonly globalActive: 8;
    readonly perOrganization: 1;
};
export type AuditLimitTier = "free" | "paid" | "self_hosted";
export declare const AUDIT_LIMITS: Record<AuditLimitTier, {
    maxPagesPerAudit: number;
    maxCapacityUnits: number;
    maxRunningAudits: number;
}>;
export declare function clampAuditMaxPages(maxPages?: number): number;
export declare function getEstimatedAuditCapacity(input: {
    maxPages?: number;
    lighthouseStrategy?: LighthouseStrategy;
}): {
    pagesTotal: number;
    lighthouseTotal: number;
    total: number;
};
