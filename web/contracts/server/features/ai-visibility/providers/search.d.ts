import type { BillingCustomerContext } from "@/server/billing/subscription";
import type { PostedAiTrackingTask } from "@/server/lib/dataforseo";
import { type ResearchMeter, type SearchHold } from "@/server/billing/search";
import { type AiEngine } from "@/shared/ai-visibility";
import type { ErrorCode } from "@/shared/error-codes";
import type { ParsedAiAnswer } from "./aiEvidence";
export type AiReservation = SearchHold & {
    /** Absent on reservations checkpointed under delivery-based billing. */
    postedCostUsd?: number;
};
export type SearchProvider = SearchHold["provider"];
export declare function requiresSerialChecks(provider?: SearchProvider): Promise<boolean>;
export interface AiRunMarket {
    provider?: SearchProvider;
    locationCode: number;
    languageCode: string;
}
type AiTask = {
    tag: string;
    prompt: string;
    attempts?: number;
};
export interface AiTaskBatch {
    engine: AiEngine;
    tasks: AiTask[];
    /** A retry can spend only from its original batch in this workflow. */
    holdLockId?: string;
}
export type AiLiveTask = AiTask & {
    engine: AiEngine;
};
export type AiPendingTask = PostedAiTrackingTask & AiLiveTask & {
    attempts: number;
    provider?: SearchProvider;
    holdLockId?: string;
    /** Absent on tasks checkpointed under delivery-based billing. */
    confirmedChargesOnly?: true;
};
interface Failure {
    status: "failed";
    code: ErrorCode;
    kind: "task_failed" | "invalid_response" | "http" | "timeout" | "request" | "rejected" | "missing_receipt";
    retryable: boolean;
    charged?: boolean;
    costUsd?: number;
    providerCode?: string | number;
    httpStatus?: number;
}
export type Answer = Failure | {
    status: "completed";
    answer: ParsedAiAnswer;
    costUsd?: number;
};
type Poll = Answer | {
    status: "pending";
};
export interface AiSearchProvider {
    live: (customer: BillingCustomerContext, market: AiRunMarket, tasks: AiLiveTask[], retryConcurrency: (index: number) => boolean, research?: PromptResearchCheck) => Promise<PromiseSettledResult<Answer>[]>;
    submit: (customer: BillingCustomerContext, market: AiRunMarket, batch: AiTaskBatch & {
        reservation?: AiReservation;
    }, onRejected: (tag: string, upstream: boolean, code?: string | number, charged?: boolean) => void) => Promise<{
        tasks: PostedAiTrackingTask[];
        hold: AiReservation | null;
        postedCostUsd?: number;
    }>;
    poll: (task: AiPendingTask) => Promise<Poll>;
}
export type LiveBatchInput = AiLiveTask[] | AiTaskBatch;
export type PromptResearchCheck = ResearchMeter & {
    deadline: number;
};
/** One paid attempt. The workflow checkpoints the remaining prompts before retrying. */
export declare function searchLive({ runId, customer, market, attempt, research, }: {
    runId: string;
    customer: BillingCustomerContext;
    market: AiRunMarket;
    attempt: number;
    research?: PromptResearchCheck;
}, batch: LiveBatchInput, save: (task: AiLiveTask, result: Answer) => Promise<void>): Promise<LiveBatchInput | undefined>;
export declare function submitSearch(runId: string, customer: BillingCustomerContext, market: AiRunMarket, batch: AiTaskBatch, reservation?: AiReservation): Promise<{
    pending: AiPendingTask[];
    hold: {
        hold: import("@/server/billing/subscription").UsageCreditHold;
        path: string[];
        provider: import("../../../billing/searchCharges").SearchProvider;
        creditFeature: "ai_prompt_responses" | "rank_tracking";
        chargeAt: import("../../../billing/searchCharges").ChargeAt;
        tasks: PostedAiTrackingTask[];
        postedCostUsd: number;
    } | null;
    rejected: Map<"AI_SEARCH_BILLING_ISSUE" | "AI_VISIBILITY_ERROR" | "AUDIT_ALREADY_RUNNING" | "AUDIT_CAPACITY_REACHED" | "AUDIT_PAGE_LIMIT_EXCEEDED" | "AUDIT_RENDERING_UNAVAILABLE" | "AUTH_CONFIG_MISSING" | "BACKLINKS_BILLING_ISSUE" | "CONFLICT" | "CRAWL_TARGET_BLOCKED" | "DATAFORSEO_AUTH_FAILED" | "FORBIDDEN" | "INSUFFICIENT_CREDITS" | "INTERNAL_ERROR" | "NOT_FOUND" | "PAYMENT_ACTION_REQUIRED" | "PAYMENT_METHOD_REQUIRED" | "PAYMENT_REQUIRED" | "RATE_LIMITED" | "SUBREQUEST_LIMIT" | "UNAUTHENTICATED" | "UNKNOWN_LOCATION" | "UPSTREAM_UNAVAILABLE" | "VALIDATION_ERROR", string[]>;
    retry: {
        engine: AiEngine;
        tasks: AiTask[];
        holdLockId: string | undefined;
    } | undefined;
}>;
/** A failed read keeps its paid receipt. Only a terminal failure can start a new task. */
export declare function pollSearch(runId: string, task: AiPendingTask, stage: "read" | "final" | "late" | "cost"): Promise<Poll | {
    status: "retry";
}>;
export {};
