import type { z } from "zod";
import type { BillingCustomerContext } from "@/server/billing/subscription";
import type { saveAuditScheduleSchema } from "@/types/schemas/audit";
export declare function readExcludePaths(value: string): string[];
export declare function getSchedule(customer: BillingCustomerContext & {
    projectId: string;
}, domain: string | null): Promise<{
    schedule: {
        projectId: string;
        scheduleInterval: "manual" | "monthly" | "weekly";
        nextRunAt: string | null;
        startUrl: string;
        scope: "domain" | "subfolder";
        maxPages: number;
        renderJavaScript: boolean;
        lighthouseStrategy: "auto" | "none";
        lastScheduledRunAt: string | null;
        lastSkipReason: import("@/shared/audit-schedule").AuditSkipReason | null;
        retryAfter: string | null;
        revision: number;
        createdAt: string;
        updatedAt: string;
        excludePaths: string[];
    } | null;
    domain: string | null;
    paused: boolean;
    canRunLighthouse: boolean;
    tier: import("./audit-capacity").AuditLimitTier;
    capacity: {
        used: number;
        limit: number;
    } | null;
}>;
export declare function saveSchedule(customer: BillingCustomerContext & {
    projectId: string;
}, input: z.output<typeof saveAuditScheduleSchema>): Promise<void>;
