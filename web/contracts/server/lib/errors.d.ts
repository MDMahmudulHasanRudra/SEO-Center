import { type ErrorCode } from "@/shared/error-codes";
export declare class AppError extends Error {
    readonly code: ErrorCode;
    readonly details?: Record<string, string> | undefined;
    constructor(code: ErrorCode, message?: string, details?: Record<string, string> | undefined);
}
export declare function asAppError(error: unknown): AppError | null;
export declare function toClientError(error: unknown): Error;
/**
 * The error's name, message and code, then its causes, for a log line.
 * Workers Logs render an Error passed to `console.error` as its stack frames
 * alone, so a log keeps the message only when it is written out like this.
 * An error the Workflows engine threw over RPC is marked remote.
 */
export declare function describeError(error: unknown, depth?: number): string;
