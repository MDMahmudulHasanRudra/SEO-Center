/**
 * Deterministic row ids for audit data.
 *
 * Crawl/lighthouse persistence happens inside Workflow steps, which retry on
 * failure. Deriving ids from stable content (audit id + URL + ...) combined
 * with `onConflictDoNothing` makes those writes idempotent across retries —
 * a partially-written batch is simply completed on the next attempt instead
 * of duplicated under fresh random ids.
 */
export declare function sha256Hex(text: string): Promise<string>;
export declare function deterministicAuditRowId(...parts: string[]): Promise<string>;
