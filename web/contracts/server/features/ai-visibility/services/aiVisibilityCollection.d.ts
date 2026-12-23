import type { BillingCustomerContext } from "@/server/billing/subscription";
import { type LiveBatchInput, type AiReservation, type AiTaskBatch, type AiPendingTask, type AiLiveTask, type AiRunMarket } from "../providers/search";
/**
 * Marks the run running and groups its answers into batches. Manual and
 * baseline runs collect live answers so the user sees results sooner.
 * Scheduled runs use the cheaper standard queue. Claude and Perplexity have no
 * LLM Scraper, so every run asks their model API (`modelBatches`). startRun
 * checked credits before the run was created.
 */
export declare function prepareAiRun(runId: string, provider?: AiRunMarket["provider"]): Promise<{
    market: AiRunMarket;
    modelBatches: AiTaskBatch[];
} & ({
    live: false;
    batches: AiTaskBatch[];
} | {
    live: true;
    batches: AiLiveTask[][];
})>;
export declare function postAiBatch(runId: string, customer: BillingCustomerContext, market: AiRunMarket, batch: AiTaskBatch, reservation?: AiReservation): Promise<{
    pending: AiPendingTask[];
    hold: {
        hold: import("@/server/billing/subscription").UsageCreditHold;
        path: string[];
        provider: import("../../../billing/searchCharges").SearchProvider;
        creditFeature: "ai_prompt_responses" | "rank_tracking";
        chargeAt: import("../../../billing/searchCharges").ChargeAt;
        tasks: import("@/server/lib/dataforseo").PostedAiTrackingTask[];
        postedCostUsd: number;
    } | null;
    retry: {
        engine: import("@/shared/ai-visibility").AiEngine;
        tasks: {
            tag: string;
            prompt: string;
            attempts?: number;
        }[];
        holdLockId: string | undefined;
    } | undefined;
}>;
/** Run only failed prompts again, in a fresh paid step. A replay of an older
 * live step returns undefined and cannot trigger another purchase. */
export declare function collectAiLiveBatch(checkpoint: (attempt: number, run: () => Promise<LiveBatchInput | undefined>) => Promise<LiveBatchInput | undefined>, runId: string, customer: BillingCustomerContext, market: AiRunMarket, batch: LiveBatchInput): Promise<void>;
/**
 * Reads each pending answer once (task_get is free) and saves finished ones
 * with their citations and brand results. Returns the tasks still pending, and
 * the upstream failures eligible for another submission.
 */
export declare function collectAiRound(runId: string, tasks: AiPendingTask[], canRetry: boolean): Promise<{
    pending: AiPendingTask[];
    retry: AiTaskBatch[];
    taskCosts?: Record<string, number>;
}>;
/**
 * Saves answers that missed the collection window and arrived after the run
 * finished. Returns tasks still missing and any final Cloro charges.
 */
export declare function collectLateAiAnswers(runId: string, tasks: AiPendingTask[]): Promise<{
    pending: AiPendingTask[];
    taskCosts?: Record<string, number>;
}>;
