import type { WorkflowStep } from "cloudflare:workers";
/**
 * The Docker edition's runtime, celld, runs a workflow's steps inside one
 * handler until the workflow waits, and stops that handler once it passes
 * CELLD_HANDLER_BUDGET_S. The instance then stays "running" without making
 * progress until the runtime restarts (denoland/celld#299). A short sleep
 * after a stretch of steps ends the handler, so the next step starts in a
 * fresh one. On Cloudflare the sleep is just a one-second pause.
 *
 * A replay skips steps that already completed in well under YIELD_AFTER_MS,
 * so it never calls the sleeps an earlier run made, and the sleep before a
 * step is named after that step, so a later run never reuses a completed one.
 */
export declare function yieldingStep(step: WorkflowStep): WorkflowStep;
