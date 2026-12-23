import { organizationActivationState, projectActivationState } from "@/db/schema";
import type { DashboardResearchStep, DashboardSetupStep } from "@/types/schemas/dashboard";
type OrganizationActivationState = typeof organizationActivationState.$inferSelect;
type ProjectActivationState = typeof projectActivationState.$inferSelect;
declare function isNewAgentSignup(userId: string): Promise<boolean>;
declare function getOrganizationActivation(organizationId: string): Promise<OrganizationActivationState | null>;
declare function getProjectActivation(projectId: string): Promise<ProjectActivationState | null>;
declare function recordFirstMcpAuthorized(organizationId: string): Promise<void>;
declare function recordFirstMcpToolCall(organizationId: string): Promise<boolean>;
declare function markOnboardingCompleted(userId: string, organizationId: string): Promise<boolean>;
declare function recordResearch(projectId: string, step: DashboardResearchStep): Promise<void>;
declare function markAnalyticsCardDismissed(projectId: string): Promise<void>;
declare function getWorkspaceResearch(organizationId: string): Promise<{
    competitorResearchedAt: string | null;
    keywordResearchedAt: string | null;
}>;
declare function getDismissals(input: {
    userId: string;
    organizationId: string;
    projectId: string;
}): Promise<{
    skippedSteps: string[];
    agentCardDismissed: boolean;
}>;
declare function setStepDismissed(input: {
    userId: string;
    organizationId: string;
    projectId: string;
    step: DashboardSetupStep;
    dismissed: boolean;
}): Promise<void>;
declare function dismissAgentCard(userId: string, projectId: string): Promise<void>;
declare function hasTeammate(organizationId: string): Promise<boolean>;
export declare const ActivationRepository: {
    isNewAgentSignup: typeof isNewAgentSignup;
    getDismissals: typeof getDismissals;
    setStepDismissed: typeof setStepDismissed;
    dismissAgentCard: typeof dismissAgentCard;
    hasTeammate: typeof hasTeammate;
    getOrganizationActivation: typeof getOrganizationActivation;
    getProjectActivation: typeof getProjectActivation;
    getWorkspaceResearch: typeof getWorkspaceResearch;
    recordFirstMcpAuthorized: typeof recordFirstMcpAuthorized;
    recordFirstMcpToolCall: typeof recordFirstMcpToolCall;
    markOnboardingCompleted: typeof markOnboardingCompleted;
    recordResearch: typeof recordResearch;
    markAnalyticsCardDismissed: typeof markAnalyticsCardDismissed;
};
export {};
