/**
 * Per-audit crawl scratchpad — a SQLite-backed Durable Object.
 *
 * Holds all transient crawl state for one audit (id = auditId): the frontier
 * (URL queue + seen-set), each page's internal link targets, and a slim
 * mirror of page rows. This keeps chatty crawl-loop writes off Postgres,
 * removes the ~1MiB Workflow step-output limits (nothing large flows through
 * step returns anymore), and gives the finalize link checks a local SQL
 * database.
 *
 * Lifecycle: seeded by the discover-urls step, read/written by every crawl
 * chunk, queried once at finalize, then destroyed on success. A self-cleanup
 * alarm set on every construction guarantees any instantiation — including a
 * write racing in after destroy() — is wiped after 7 days (failed audits'
 * state doubles as the resume/debug artifact until then).
 *
 * SQL mutations are synchronous; key-value checkpoints await durable writes.
 * Writes are idempotent: the workflow retries steps, so
 * every insert is OR IGNORE / OR REPLACE on a stable key.
 */
import { DurableObject } from "cloudflare:workers";
import type { CrawlThrottleState } from "@/server/lib/audit/crawl-throttle";
export interface ClaimedUrl {
    url: string;
    /** Clicks from the start URL; null when only reachable via sitemap. */
    depth: number | null;
    inSitemap: boolean;
}
interface ClaimedChunk {
    urls: ClaimedUrl[];
    /**
     * True when a prior attempt of this chunk already claimed work — i.e. the
     * caller is a workflow step retry after that attempt died mid-crawl. The
     * crawler uses this to retry far more conservatively (the usual cause of a
     * dead attempt is exceededMemory).
     */
    isRetry: boolean;
}
export interface FrontierStats {
    /** Pages attempted (crawled or errored) so far. */
    attempted: number;
    /** URLs still waiting to be crawled. */
    pending: number;
    /** Every URL ever enqueued (attempted + pending + leased). */
    seen: number;
}
interface ScratchpadPageRow {
    pageId: string;
    url: string;
    statusCode: number;
    fetchClass: string;
    redirectUrl: string | null;
}
/** One crawled page's internal link targets — the whole row is one write. */
export interface ScratchpadPageLinksRow {
    pageId: string;
    url: string;
    /** Same-origin link targets, already deduped by the page analyzer. */
    targets: string[];
}
interface RecordBatchInput {
    /** URLs whose crawl attempt finished (successfully or not). */
    crawledUrls: string[];
    pages: ScratchpadPageRow[];
    links: ScratchpadPageLinksRow[];
    /** Newly discovered same-origin URLs to enqueue (already policy-filtered). */
    discovered: Array<{
        url: string;
        depth: number | null;
    }>;
}
interface BrokenLinkRow {
    sourcePageId: string;
    sourceUrl: string;
    targetUrl: string;
    targetStatus: number;
}
interface OrphanPageRow {
    pageId: string;
    url: string;
}
export declare class AuditScratchpad extends DurableObject {
    constructor(ctx: DurableObjectState, workerEnv: Env);
    seedStart(url: string): Promise<void>;
    getCrawlThrottle(): Promise<CrawlThrottleState | undefined>;
    saveCrawlThrottle(state: CrawlThrottleState): Promise<void>;
    seedSitemapUrls(urls: string[]): Promise<void>;
    /**
     * Lease the next batch of pending URLs for one crawl chunk. Idempotent per
     * chunkNo: a retried step gets back exactly the URLs its failed attempt
     * had leased. `pagesLeft` is what remains of the audit's page budget; the
     * order and how the budget shapes it are on FRONTIER_CLAIM_SQL.
     */
    claimChunk(chunkNo: number, limit: number, pagesLeft: number): Promise<ClaimedChunk>;
    /** Persist one crawled sub-batch: completions, mirror rows, links, frontier. */
    recordBatch(input: RecordBatchInput): Promise<FrontierStats>;
    /** Return unattempted leases to the queue (chunk soft-deadline hit). */
    releaseUrls(urls: string[]): Promise<void>;
    getStats(): Promise<FrontierStats>;
    /**
     * The two finalize checks that need link edges, as local SQL. Mirrors the
     * former Postgres implementations in multipage.ts exactly.
     */
    runFinalizeChecks(input: {
        startUrl: string;
        crawlCompleted: boolean;
    }): Promise<{
        brokenLinks: BrokenLinkRow[];
        orphanPages: OrphanPageRow[];
    }>;
    /** Wipe all state (success path, or explicit audit deletion). */
    destroy(): Promise<void>;
    /** Same wipe exposed under the common erasure RPC used by account deletion. */
    destroyForErasure(): Promise<void>;
    /**
     * Self-cleanup for audits whose workflow died without reaching finalize.
     * Full destroy(), not just deleteAll(): under our compatibility date,
     * deleteAll() does not clear alarm state, and a leftover alarm would keep
     * the object (and its billing) alive.
     */
    alarm(): Promise<void>;
    private ensureCleanupAlarm;
    private selectClaimed;
    private stats;
}
/** Stub for the audit's scratchpad DO (one instance per audit id). */
export declare function getAuditScratchpad(auditId: string): DurableObjectStub<AuditScratchpad>;
export {};
