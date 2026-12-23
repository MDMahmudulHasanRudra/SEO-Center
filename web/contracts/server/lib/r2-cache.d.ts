/**
 * Cache TTL constants in seconds.
 */
export declare const CACHE_TTL: {
    /** Related keyword research results */
    readonly researchResult: 86400;
};
export declare const AI_SEARCH_PROMPT_CACHE_NAMESPACE = "ai-search:prompt-response";
/** Full R2 object-key prefix for a cache namespace, for prefix listing. */
export declare function cacheObjectPrefix(namespace: string): string;
/**
 * Build a deterministic cache key from an endpoint slug and input params.
 * Uses a SHA-256 digest for stability across runtimes.
 */
export declare function buildCacheKey(prefix: string, params: Record<string, unknown>): Promise<string>;
/**
 * Get a cached JSON value from R2. Returns null on miss or expiry, and when R2
 * is failing, so the caller fetches live instead of failing the user's action.
 * Callers should validate the shape with Zod before trusting it — schema
 * drift between writes and reads is otherwise silent.
 */
export declare function getCached(key: string): Promise<unknown>;
/**
 * getCached for entries whose miss would buy paid work again (read receipts)
 * or tell the caller something false (a saved result "expired"): an R2
 * failure throws instead of reading as a miss.
 */
export declare function getCachedStrict(key: string): Promise<unknown>;
/**
 * Store a JSON value in R2 with a soft TTL via custom metadata.
 */
export declare function setCached<T>(key: string, data: T, ttlSeconds: number, metadata?: Record<string, string>): Promise<void>;
