import type { WorkflowStepConfig } from "cloudflare:workers";
/**
 * Explicit step configs for the site-audit workflow.
 *
 * Without these, steps inherit the platform default (10-minute timeout,
 * multiple retries with backoff) — production audits against slow/hostile
 * sites burned ~65 minutes replaying a doomed step before erroring. Every
 * step now has a timeout sized to its real work and a small retry budget.
 */
/** Redirect probe of the start URL: up to 5 hops at 10s each. */
export declare const START_URL_STEP: WorkflowStepConfig;
/** Robots + sitemap walk (bounded at 300 docs / 15s per fetch internally). */
export declare const DISCOVERY_STEP: WorkflowStepConfig;
/**
 * One crawl chunk: ~90s soft crawl deadline + persistence headroom. Workflows
 * now and then loses an attempt whose code finished (WorkflowInternalError),
 * and a long audit runs enough chunks to hit two losses in a row, so one
 * retry is not enough. Chunk writes are idempotent.
 */
export declare const CRAWL_CHUNK_STEP: WorkflowStepConfig;
/**
 * One Lighthouse URL (mobile + desktop). DataForSEO charges these calls, so a
 * Workflow replay must never issue them again after the step starts.
 */
export declare const LIGHTHOUSE_FETCH_STEP: WorkflowStepConfig;
/**
 * Confirms a rendered audit's credit lock. Finalizing a lock twice is refused,
 * so a replay must not run it again; a failed settlement expires on its own.
 * Each of its (up to two) finalizes can wait out an Autumn outage of about 90
 * seconds.
 */
export declare const SETTLE_RENDERING_STEP: WorkflowStepConfig;
/** R2 + DB persistence is idempotent and safe to retry after the paid step. */
export declare const LIGHTHOUSE_PERSIST_STEP: WorkflowStepConfig;
/** Small DB-only steps (validate, select sample, finalize, mark-failed). */
export declare const DB_STEP: WorkflowStepConfig;
/** Cross-page checks read every page row of the audit — allow more time. */
export declare const MULTIPAGE_CHECKS_STEP: WorkflowStepConfig;
