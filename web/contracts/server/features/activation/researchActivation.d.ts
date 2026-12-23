import type { DashboardResearchStep } from "@/types/schemas/dashboard";
/**
 * Completes the dashboard checklist's research step, whether the research ran
 * in the app or from an agent. Awaited inline like the MCP milestones, and
 * swallows errors: tracking must never fail research the user already ran.
 */
export declare function recordResearchStep(projectId: string, step: DashboardResearchStep): Promise<void>;
