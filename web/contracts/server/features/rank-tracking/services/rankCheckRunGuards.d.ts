import type { SerpProvider } from "@/server/lib/serp-provider";
import type { BillingCustomerContext } from "@/server/billing/subscription";
import { RankTrackingRepository } from "@/server/features/rank-tracking/repositories/RankTrackingRepository";
import type { RankCheckTriggerResult, RankTrackingConfig } from "@/types/schemas/rank-tracking";
type RunRow = Awaited<ReturnType<typeof RankTrackingRepository.getRunById>>;
type RankCheckConfigForStart = Pick<RankTrackingConfig, "id" | "domain" | "locationCode" | "languageCode" | "locationName" | "devices" | "serpDepth">;
/**
 * Mark a run as failed if it's still in an active state. Idempotent — safe to
 * call on runs that are already completed/failed (updateRun skips them).
 */
export declare function failRunIfActive(runId: string, reason: string): Promise<void>;
export declare function beginRankCheckRun(input: {
    workflow: Env["RANK_CHECK_WORKFLOW"];
    config: RankCheckConfigForStart;
    projectId: string;
    billingCustomer: BillingCustomerContext;
    keywordsTotal: number;
    keywordIds?: string[];
    serpProvider?: SerpProvider;
    maxCostCredits?: number;
    trigger: "manual" | "scheduled";
    workflowStartErrorMessage: string;
}): Promise<RankCheckTriggerResult>;
export declare function reconcileActiveRankCheckRun(run: NonNullable<RunRow>): Promise<{
    errorMessage: string;
    completedAt: string;
} | null>;
export {};
