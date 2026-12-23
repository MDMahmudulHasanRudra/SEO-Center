import { z } from "zod";
import { AppError } from "@/server/lib/errors";
import type { DataforseoErrorClassifier } from "@/server/lib/dataforseo/core";
import type { ErrorCode } from "@/shared/error-codes";
export type DataforseoApiCallCost = {
    path: string[];
    costUsd: number;
};
export type DataforseoApiResponse<T> = {
    data: T;
    billing: DataforseoApiCallCost;
};
/**
 * Thrown when a DataForSEO task fails *after* it was billed (cost + path are
 * present). meterDataforseoCall catches this to charge the customer for the
 * failed-but-charged call before rethrowing. Do not throw this for access /
 * balance failures; classify those first even when DataForSEO includes billing
 * metadata on the failed task.
 */
export declare class DataforseoChargedTaskError extends AppError {
    readonly billing: DataforseoApiCallCost;
    /**
     * True when the task failed because OUR request was malformed (DataForSEO
     * "Invalid Field: ..."). The customer got no value, so — when the task
     * wasn't billed — meterDataforseoCall skips the charge and rethrows this as
     * a non-reportable VALIDATION_ERROR.
     */
    readonly isInvalidField: boolean;
    constructor(message: string, billing: DataforseoApiCallCost, 
    /**
     * True when the task failed because OUR request was malformed (DataForSEO
     * "Invalid Field: ..."). The customer got no value, so — when the task
     * wasn't billed — meterDataforseoCall skips the charge and rethrows this as
     * a non-reportable VALIDATION_ERROR.
     */
    isInvalidField?: boolean, 
    /**
     * Classification for the failure. Defaults to INTERNAL_ERROR (our bug);
     * DataForSEO's own backend failures pass UPSTREAM_UNAVAILABLE so the user
     * sees "provider temporarily unavailable" and the flake isn't captured as
     * an app exception.
     */
    code?: ErrorCode, details?: Record<string, string>);
}
export interface DataforseoTaskLike {
    status_code?: number;
    status_message?: string;
    path?: string[];
    cost?: number;
    result_count?: number;
    result?: unknown[];
    [key: string]: unknown;
}
export interface DataforseoResponseLike<T extends DataforseoTaskLike> {
    status_code?: number;
    status_message?: string;
    tasks?: T[];
    [key: string]: unknown;
}
/** `task.result[0]` entry carrying an `items` list — the common live-endpoint
 *  shape. The index signature covers per-endpoint extras (`check_url`, …). */
export interface DataforseoItemsResult<TItem> {
    items?: TItem[] | null;
    total_count?: number | null;
    [key: string]: unknown;
}
/** Task whose `result` entries follow the `items` shape. Item types are the
 *  caller's claim about the payload (as the SDK's were); fields we act on are
 *  Zod-validated by the section fetchers. */
export interface DataforseoItemsTask<TItem> extends DataforseoTaskLike {
    result?: DataforseoItemsResult<TItem>[];
}
export declare function buildTaskBilling(task: DataforseoTaskLike): DataforseoApiCallCost;
/** The request field a DataForSEO validation rejection names, if any. */
export declare function invalidFieldName(message: string): string | null;
/**
 * DataForSEO's "No Search Results" (40501) — a successful empty result, not a
 * failure. Match on the status message, not the code alone: 40501 also covers
 * validation rejections like "Invalid Field: 'target'.", which are real charged
 * failures we must surface rather than mask as empty results.
 */
export declare function isNoResultsTask(task: DataforseoTaskLike): boolean;
export declare function isUpstreamFailureStatus(statusCode: number | undefined): boolean;
export declare function dataforseoChargeUsd(response: unknown): number;
/**
 * Error for a response whose top-level status isn't a success. DataForSEO
 * reports whole-request outages there too (a top-level 50000 "Internal Server
 * Error."), so those classify as UPSTREAM_UNAVAILABLE exactly like a failed
 * task does.
 */
export declare function failedResponseError<T extends DataforseoTaskLike>(response: DataforseoResponseLike<T> | null, fallbackMessage: string): AppError;
export declare function dataforseoOperation(path: string): string;
export declare function warnIfUpstreamTaskFailed(status: number | undefined, path: string): boolean;
export declare function warnIfUpstreamResponseFailed(response: DataforseoResponseLike<DataforseoTaskLike> | null, operation: string): void;
export declare function isTaskInProgress(task: DataforseoTaskLike): boolean;
type AssertOkOptions = {
    /** Maps a recognised access / billing failure to a product error. */
    classify?: DataforseoErrorClassifier;
    /** Request path string handed to the classifier (e.g. "/v3/backlinks/summary/live"). */
    classifyPath?: string;
    /** Treat DataForSEO's "no search results" (40501) as an empty success. */
    treatNoResultsAsEmpty?: boolean;
    /** Task status that counts as success. Live endpoints return 20000; task_post
     *  entries return 20100 "Task Created". */
    okTaskStatusCode?: number;
};
/**
 * Validates that the top-level response and its first task both succeeded, and
 * returns that (SDK-typed) task. The single status / billing ladder shared by
 * every endpoint:
 *  - access / balance failure -> classified AppError
 *  - DataForSEO's own backend erring, on the response or the task ->
 *    UPSTREAM_UNAVAILABLE
 *  - charged-but-failed task (cost present) -> DataforseoChargedTaskError
 */
export declare function assertOk<T extends DataforseoTaskLike>(response: DataforseoResponseLike<T> | null, options?: AssertOkOptions): T;
export declare function isRecord(value: unknown): value is Record<string, unknown>;
/** Reads `task.result[0].total_count` for paginated list endpoints. */
export declare function parseTaskTotalCount(task: DataforseoTaskLike): number | null;
/** Reads `task.result[0].items`, validating against a Zod schema for loosely-typed endpoints. */
export declare function parseTaskItems<T extends z.ZodTypeAny>(endpoint: string, task: DataforseoTaskLike, itemSchema: T): Array<z.infer<T>>;
export {};
