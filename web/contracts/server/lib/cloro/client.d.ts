import { z } from "zod";
export declare const cloroErrorCode: z.ZodEnum<{
    CONCURRENCY_LIMIT_EXCEEDED: "CONCURRENCY_LIMIT_EXCEEDED";
    INTERNAL_SERVER_ERROR: "INTERNAL_SERVER_ERROR";
    UPSTREAM_ERROR: "UPSTREAM_ERROR";
    VALIDATION_ERROR: "VALIDATION_ERROR";
}>;
export type CloroResponse = {
    json: unknown;
    /** Credits reported via `X-Credits-Charged` header, or null if absent. */
    creditsCharged: number | null;
};
type CloroRequestOptions = {
    signal?: AbortSignal;
    timeoutMs?: number;
    retryConcurrency?: () => boolean;
};
export type CloroMonitor = "google" | "chatgpt" | "gemini" | "aimode";
export declare function cloroPost(path: `/v1/monitor/${CloroMonitor}` | "/v1/async/task/batch", body: unknown, options?: CloroRequestOptions): Promise<CloroResponse>;
export declare function getCloroTask(taskId: string, options?: CloroRequestOptions): Promise<CloroResponse>;
export {};
