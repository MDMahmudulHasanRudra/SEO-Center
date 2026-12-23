import type { WorkflowStep } from "cloudflare:workers";
import type { PostedRankCheckTask } from "@/server/lib/dataforseo";
import { type CheckContext } from "@/server/workflows/rankCheckPaths";
/**
 * No second read starts after this long. One read polls for up to an hour, so
 * a check ends in about two hours, and a first read DataForSEO delays past the
 * window gets no second.
 */
export declare const READ_WINDOW_MS: number;
/**
 * Read a pair once more through the task queue when its first read got no
 * page back or missed a keyword that ranked, as long as `readsEndAt` hasn't
 * passed. The `firstReadStragglers` the first read left queued are collected
 * alongside, and a pair never has two tasks queued. The clock is read inside
 * the steps, so a replay makes the same decision. Reads are numbered across
 * passes for step labels only; MAX_READS_PER_CHECK caps each pair's reads.
 */
export declare function retryRankChecks(step: WorkflowStep, ctx: CheckContext, configId: string, readsEndAt: number, firstReadStragglers?: PostedRankCheckTask[]): Promise<void>;
