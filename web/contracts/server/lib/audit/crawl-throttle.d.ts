/**
 * Pacing and 429 handling for one audit's origin.
 *
 * Every 429 pauses the whole crawl for the server's Retry-After (or an
 * escalating default), and the refused URL gets one more try after the pause.
 * A URL refused again is recorded as rate limited and the crawl moves on.
 * Shopify's edge, for one, refuses individual listing pages to crawlers while
 * serving everything around them, and a single such URL used to end audits
 * thousands of pages in. The crawl stops only when the site refuses several
 * URLs in a row without serving any, or has kept the crawler waiting for hours
 * in total.
 *
 * A fresh URL's 429 also doubles the gap between requests, and the crawl keeps
 * that pace for the rest of the audit. Returning to full speed after a run of
 * served pages walked straight back into the limit: Hostinger, for one,
 * served every page at one request every two seconds and refused pages again
 * once the crawl sped back up to one a second.
 */
/** Checkpointed between chunks so a new step does not forget site limits. */
export type CrawlThrottleState = {
    intervalMs: number;
    nextRequestAt: number;
    pausedUntil: number;
    /**
     * 429s per URL still awaiting a retry. Kept here rather than in the fetch
     * loop because a pause often outlasts the chunk and the URL comes back in
     * the next one; without this it started over at its first try.
     */
    refusals: Record<string, number>;
    /** URLs given up on since the last served page. */
    givenUpRun: number;
    /** Waiting accrued over the whole audit. */
    cooldownMs: number;
};
/** `Retry-After` is either delay-seconds or an HTTP-date. */
export declare function parseRetryAfterMs(header: string | null): number | null;
export interface CrawlThrottle {
    /** False when this chunk can no longer start a request. */
    ready(): Promise<boolean>;
    /** Pause the origin on a 429 of `url`; return whether this URL may be tried again. */
    backoff(url: string, retryAfter: string | null): Promise<boolean>;
    /** Give `url` up as refused after a 429 nothing could read; pauses like backoff. */
    refuse(url: string, retryAfter: string | null): Promise<void>;
    /** A non-429 response for `url` ends a run of refusals. */
    recovered(url: string): Promise<void>;
    readonly checkpointFailed: boolean;
    readonly stopped: boolean;
    readonly state: CrawlThrottleState;
}
/** One audit's origin pacing. Long waits are resumed by the workflow. */
export declare function createCrawlThrottle(deadlineAt: number, previous?: CrawlThrottleState, persist?: (state: CrawlThrottleState) => Promise<void>): CrawlThrottle;
/** Resolves true after waiting out a 429, false once the run's budget is spent. */
export type RateLimitWait = (response: Response) => Promise<boolean>;
/**
 * One discovery run's shared wait on 429s. A refused robots.txt or sitemap is
 * retried once after the server's Retry-After. Refusals that arrive together
 * share one pause, and the run waits at most DISCOVERY_WAIT_BUDGET_MS in all
 * so the discovery step keeps to its timeout. Before this, a sitemap shard
 * refused at first contact was silently dropped with every URL in it, and a
 * refused robots.txt read as "everything allowed".
 */
export declare function createRateLimitWait(): RateLimitWait;
