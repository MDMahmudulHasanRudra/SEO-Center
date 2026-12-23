import { type CloroMonitor } from "./client";
import { type DataforseoApiResponse } from "@/server/lib/dataforseo/envelope";
export declare function monitorCloro<T>(monitor: CloroMonitor, payload: object, parse: (result: unknown) => T, options: {
    timeoutMs?: number;
    retryConcurrency?: () => boolean;
}): Promise<DataforseoApiResponse<T>>;
interface Receipt {
    index: number;
    taskId: string;
    quoteUsd: number;
}
/** Cloro may reject individual entries or return them out of order. */
export declare function postCloroTasks(monitor: CloroMonitor, payloads: object[], onRejected?: (index: number, upstream: boolean, code?: string) => void): Promise<DataforseoApiResponse<Receipt[]>>;
export declare function fetchCloroTaskResult(taskId: string): Promise<{
    readonly status: "pending";
    readonly message?: undefined;
    readonly upstreamFailure?: undefined;
    readonly providerCode?: undefined;
    readonly result?: undefined;
    readonly costUsd?: undefined;
    readonly legacyQuoteUsd?: undefined;
} | {
    readonly status: "failed";
    readonly message: string;
    readonly costUsd: number;
    readonly upstreamFailure: boolean;
    readonly providerCode: "CONCURRENCY_LIMIT_EXCEEDED" | "INTERNAL_SERVER_ERROR" | "UPSTREAM_ERROR" | "VALIDATION_ERROR" | undefined;
    readonly result?: undefined;
    readonly legacyQuoteUsd?: undefined;
} | {
    readonly message?: undefined;
    readonly upstreamFailure?: undefined;
    readonly providerCode?: undefined;
    readonly status: "completed";
    readonly result: unknown;
    readonly costUsd: number;
    readonly legacyQuoteUsd: number | undefined;
}>;
export {};
