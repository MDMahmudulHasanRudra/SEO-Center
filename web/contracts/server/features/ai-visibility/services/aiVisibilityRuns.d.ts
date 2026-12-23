import { type ConfigurationRows, type RunRow } from "../repositories/AiVisibilityRepository";
import { type BillingCustomerContext } from "@/server/billing/subscription";
import { type AiRun } from "@/shared/ai-visibility";
import type { RunAiCheckInput } from "@/types/schemas/ai-visibility";
/** Fails a run and its unfinished answers. Safe on a finished run. */
export declare function failAiRun(runId: string, error: string): Promise<void>;
/** Fails an active run whose workflow has stopped, so it never blocks the tracker. */
export declare function reconcileAiRun(run: RunRow): Promise<RunRow>;
export declare function startRun(config: ConfigurationRows, trigger: RunRow["trigger"], billing: BillingCustomerContext, { promptIds, maxCostUsd, onApproved, }?: {
    promptIds?: string[];
    maxCostUsd?: number;
    onApproved?: () => Promise<void>;
}): Promise<AiRun>;
export declare function runCheck(input: RunAiCheckInput, billing: BillingCustomerContext): Promise<AiRun>;
export declare function getRun(input: {
    projectId: string;
    runId: string;
}): Promise<AiRun>;
