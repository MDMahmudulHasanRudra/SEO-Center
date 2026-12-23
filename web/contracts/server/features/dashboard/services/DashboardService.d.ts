import type { AuditStatus } from "@/shared/audit-status";
import { AnalyticsProvider } from "@/shared/analytics";
export type DashboardActivation = {
    domain: string | null;
    /** Older open tabs still read this shape when they refetch on focus. */
    ga4: {
        connected: boolean;
        propertyDisplayName: string | null;
        cardDismissedAt: string | null;
    };
    analytics: {
        provider: AnalyticsProvider | null;
        cardDismissedAt: string | null;
    };
    gsc: {
        connected: boolean;
        siteUrl: string | null;
    };
    mcp: {
        authorizedAt: string | null;
        firstToolCallAt: string | null;
        cardDismissed: boolean;
    };
    competitorResearchedAt: string | null;
    keywordsResearchedAt: string | null;
    hasAudit: boolean;
    hasSkillReport: boolean;
    hasMultipleProjects: boolean;
    hasTeammate: boolean;
    dismissedSteps: string[];
};
export type DashboardAuditSummary = {
    id: string;
    status: AuditStatus;
    pagesCrawled: number;
    pagesTotal: number;
    currentPhase: string | null;
    lighthouseCompleted: number;
    lighthouseFailed: number;
    lighthouseTotal: number;
    startedAt: string;
    topIssues: {
        issueType: string;
        severity: "critical" | "warning" | "info";
        count: number;
    }[];
};
type DashboardOverview = {
    audit: DashboardAuditSummary | null;
};
declare function getActivation(input: {
    userId: string;
    projectId: string;
    organizationId: string;
    domain: string | null;
}): Promise<DashboardActivation>;
declare function getOverview(input: {
    projectId: string;
    domain: string | null;
}): Promise<DashboardOverview>;
export declare const DashboardService: {
    setStepDismissed: (input: {
        userId: string;
        organizationId: string;
        projectId: string;
        step: import("@/types/schemas/dashboard").DashboardSetupStep;
        dismissed: boolean;
    }) => Promise<void>;
    getActivation: typeof getActivation;
    getOverview: typeof getOverview;
};
export {};
