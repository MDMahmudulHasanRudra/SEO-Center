export type ContextRequest = {
    path: string;
    method?: "GET" | "POST";
    query?: Record<string, string>;
    body?: Record<string, unknown>;
    timeoutMs: number;
};
export type ContextResponse = {
    status: number;
    ok: boolean;
    /** Undefined when the body was not JSON or was cut off at the byte bound. */
    json: unknown;
    /** What Context billed for this request, or null when it didn't say. */
    credits: number | null;
};
/**
 * One request to Context. Never retried: Context bills a request whether or
 * not its result turned out usable. Throws only when no response arrived.
 */
export declare function callContext(contextFetch: typeof fetch, request: ContextRequest): Promise<ContextResponse>;
