import { AppError } from "./errors";
export declare enum ProviderLimit {
    Concurrency = "concurrency",
    PerMinute = "per-minute"
}
export declare class ProviderLimitError extends AppError {
    readonly limit: ProviderLimit;
    readonly retryAfterMs: number;
    constructor(limit: ProviderLimit, headers: Headers, details: Record<string, string>);
}
/** All attempts share the caller's deadline, credit hold and optional AI budget. */
export declare function withProviderBackoff<T>(signal: AbortSignal, run: () => Promise<T>, takeRetry?: () => boolean): Promise<T>;
