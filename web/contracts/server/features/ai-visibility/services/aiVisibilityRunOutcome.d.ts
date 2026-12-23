/**
 * Fails answers that never arrived (collectLateAiAnswers may still fill them
 * in) and records how the run finished.
 */
export declare function finalizeAiRun(runId: string): Promise<void>;
/** Late answers can change a run's outcome. Only a skipped check sets lastSkipReason. */
export declare function recordAiRunOutcome(runId: string): Promise<void>;
export declare function markAiRunFailed(runId: string): Promise<void>;
