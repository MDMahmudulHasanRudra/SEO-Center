import { auditSchedules as schedules } from "@/db/schema";
import type { saveAuditScheduleSchema } from "@/types/schemas/audit";
import type { z } from "zod";
type Schedule = typeof schedules.$inferSelect;
type Identity = Pick<z.output<typeof saveAuditScheduleSchema>, "projectId" | "revision">;
type Settings = Pick<Schedule, "startUrl" | "scope" | "excludePaths" | "maxPages" | "renderJavaScript" | "lighthouseStrategy"> & {
    scheduleInterval: Exclude<Schedule["scheduleInterval"], "manual">;
    nextRunAt: string;
};
declare function get(projectId: string): Promise<{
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
declare function save({ projectId, revision }: Identity, settings: Settings | null): Promise<{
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
declare function listDue(now: string): Promise<{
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
declare function updateSlot(observed: Schedule, organizationId: string, changes: Partial<Pick<Schedule, "retryAfter" | "lastSkipReason" | "lastScheduledRunAt">> & {
    nextRunAt: string;
}): Promise<{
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
export declare const AuditScheduleQueries: {
    get: typeof get;
    save: typeof save;
    listDue: typeof listDue;
    updateSlot: typeof updateSlot;
};
export {};
