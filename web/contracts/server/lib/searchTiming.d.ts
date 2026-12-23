/** One set of timings per search, even when several users share a Worker.
 * Send only these numeric fields with the result, never a task id or URL. */
export declare function withKeywordTimings<T>(run: () => Promise<T>): Promise<Awaited<T> & {
    timings: {
        server_ms: number;
    };
}>;
export declare function timeSearch<T>(stage: "provider" | "credits" | "cache_read" | "cache_write" | "results" | "persist", operation: string, run: () => Promise<T>): Promise<T>;
