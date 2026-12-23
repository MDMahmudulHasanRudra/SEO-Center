import type { WorkflowStep } from "cloudflare:workers";
import type { CloroCreditHold } from "@/server/lib/cloro/metered";
import type { BillingCustomerContext } from "@/server/billing/subscription";
import type { PostedRankCheckTask, RankCheckResult, RankCheckTaskInput } from "@/server/lib/dataforseo";
import type { SerpProvider } from "@/server/lib/serp-provider";
import type { RankTrackingConfig } from "@/types/schemas/rank-tracking";
export declare const SINGLE_ATTEMPT_STEP_CONFIG: {
    retries: {
        limit: number;
        delay: "1 second";
    };
    timeout: "5 minutes";
};
type KeywordEntry = {
    id: string;
    keyword: string;
};
export type RankCheckResultWithDevice = RankCheckResult & {
    device: "desktop" | "mobile";
};
export declare function mapResultsToSnapshotRows(runId: string, results: RankCheckResultWithDevice[]): {
    runId: string;
    trackingKeywordId: string;
    keyword: string;
    device: "desktop" | "mobile";
    position: number | null;
    url: string | null;
    serpFeatures: string | null;
}[];
type FailedPair = Pick<RankCheckTaskInput, "keywordId" | "device">;
export interface CheckContext {
    providerFailures: Map<string, FailedPair>;
    billingCustomer: BillingCustomerContext;
    /** Defaults to "dataforseo" so in-flight runs replayed across a deploy stay on DataForSEO. */
    serpProvider?: SerpProvider;
    /**
     * Workflow-owned ledger updated immediately as each durable Cloro submission
     * or collection step returns, so `finally` settles every open hold and billed
     * cost even if a subsequent save or cleanup step throws.
     */
    cloroLedger?: CloroHoldLedger;
    keywords: KeywordEntry[];
    devices: RankTrackingConfig["devices"];
    serpDepth: number;
    domain: string;
    locationCode: number;
    languageCode: string;
    locationName?: string;
    runId: string;
}
export interface CloroHoldLedger {
    openHolds: CloroCreditHold[];
    chargedByHold: Record<string, number>;
}
/** Expand keywords into one task input per keyword/device pair. */
export declare function expandToTaskInputs(keywords: KeywordEntry[], devices: RankTrackingConfig["devices"]): RankCheckTaskInput[];
export declare const COLLECT_STEP_CONFIG: {
    retries: {
        limit: number;
        delay: "10 seconds";
    };
    timeout: "5 minutes";
};
/**
 * Post tasks to DataForSEO's standard queue (~30% of live cost), one metered
 * step per 100, then poll task_get on `pollIntervals`, along with the
 * `carried` tasks an earlier read left queued. `onCollected` runs inside each
 * collect step with that round's results. A task that's rejected or fails gets
 * no result. While the clock is before `moveOnUntil`, polling ends once only
 * stragglers are left and returns them to carry into the next read. Polling
 * that runs out of intervals gives up on what is left: `timedOut`.
 */
export declare function runQueuedTasks(step: WorkflowStep, ctx: CheckContext, tasks: RankCheckTaskInput[], label: string, { onCollected, pollIntervals, carried, moveOnUntil, }?: {
    onCollected?: (results: RankCheckResultWithDevice[]) => Promise<void>;
    pollIntervals?: WorkflowSleepDuration[];
    carried?: PostedRankCheckTask[];
    moveOnUntil?: number;
}): Promise<{
    collected: RankCheckResultWithDevice[];
    stragglers: PostedRankCheckTask[];
    timedOut: boolean;
}>;
/**
 * Read every keyword/device pair once through the task queue, writing snapshots
 * as tasks complete. Further reads are made by retryRankChecks, which also
 * collects the `stragglers` this read left queued.
 */
export declare function runQueuedCheck(step: WorkflowStep, ctx: CheckContext, readsEndAt: number): Promise<{
    stragglers: PostedRankCheckTask[];
    timedOut: boolean;
}>;
export {};
