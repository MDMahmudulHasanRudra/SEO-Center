import { type DataforseoApiResponse } from "@/server/lib/dataforseo/envelope";
import type { ErrorCode } from "@/shared/error-codes";
import { type AiEngine } from "@/shared/ai-visibility";
interface AiTrackingTaskInput {
    /** Echoed back by DataForSEO; maps a task to its answer row. */
    tag: string;
    prompt: string;
}
interface AiTrackingMarket {
    locationCode: number;
    languageCode: string;
}
export interface PostedAiTrackingTask {
    tag: string;
    taskId: string;
    /** Actual submission charge. Zero when the task is billed at completion. */
    costUsd: number;
    /** A batch charge could not be attributed to individual entries. */
    charged?: boolean;
}
/**
 * Posts up to 100 prompts for one engine. DataForSEO bills at task_post; the
 * response includes charges even for entries without a usable receipt.
 */
export declare function postAiTrackingTasks(input: AiTrackingMarket & {
    engine: AiEngine;
    tasks: AiTrackingTaskInput[];
    onUpstreamFailure?: (tag: string, status: number | undefined, charged: boolean) => void;
}): Promise<DataforseoApiResponse<PostedAiTrackingTask[]>>;
export type AiTrackingAnswer = {
    status: "failed";
    providerCode?: number;
    charged: boolean;
    code: ErrorCode;
    /** DataForSEO's own backend failed the task, so a new one can succeed. */
    retryable: boolean;
}
/** `result` is null when Google returned no results page. */
 | {
    status: "completed";
    result: unknown;
};
type AiTrackingTaskOutcome = {
    status: "pending";
} | AiTrackingAnswer;
/**
 * Collects one queued answer. Not metered, like fetchRankCheckTaskResult: the
 * task was charged at task_post.
 */
export declare function fetchAiTrackingTaskResult(input: {
    engine: AiEngine;
    taskId: string;
}): Promise<AiTrackingTaskOutcome>;
/**
 * Fetches one answer from the live endpoint. DataForSEO bills each live call,
 * so this is the metered call. A failed task returns a failed outcome with
 * its charge, so the caller fails only that answer.
 */
export declare function fetchAiTrackingLiveAnswer(input: AiTrackingMarket & {
    engine: AiEngine;
    task: AiTrackingTaskInput;
    forceWebSearch?: boolean;
    deadline?: number;
    retryConcurrency?: () => boolean;
}): Promise<DataforseoApiResponse<AiTrackingAnswer>>;
export {};
