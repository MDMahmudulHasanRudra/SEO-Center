import type { CrawledPageResult } from "@/server/lib/audit/types";
/**
 * Rolling fetch-concurrency window for the crawl. Unlike fixed batches, a
 * slow page only occupies one slot instead of stalling a whole batch. The
 * window adapts to the site: it shrinks when fetches error/block/crawl
 * slowly (politeness toward struggling or defensive sites) and grows when
 * the site answers fast.
 */
interface CrawlWindowLimits {
    /** Window size a chunk starts with, before any observations. */
    initial: number;
    min: number;
    max: number;
    /**
     * Total HTML the in-flight window may buffer at once. Each in-flight page
     * holds its body (decoded to a UTF-16 string, roughly doubling it), and the
     * workflow shares its isolate's 128 MB memory limit with the rest of the
     * worker — production audits died with exceededMemory when a fast site let
     * the window grow unchecked.
     */
    budgetBytes: number;
}
export declare const CRAWL_WINDOW: CrawlWindowLimits;
/**
 * Limits for a chunk whose earlier attempt died mid-crawl — in production
 * often exceededMemory on a heavy-page site, so a retry must not re-run the
 * exact memory profile that just killed the isolate.
 */
export declare const RETRY_CRAWL_WINDOW: CrawlWindowLimits;
export declare function clampCrawlWindow(size: number, limits: CrawlWindowLimits): number;
/**
 * Adapt the window to the last persisted sub-batch. Shrinks on trouble
 * (errors, blocks, very slow responses), grows only on a clean, mostly fast,
 * full-size batch, and is always capped so the batch's average page size
 * times the window stays inside the in-flight byte budget.
 */
export declare function adjustCrawlWindow(windowSize: number, recent: CrawledPageResult[], limits?: CrawlWindowLimits): number;
export {};
