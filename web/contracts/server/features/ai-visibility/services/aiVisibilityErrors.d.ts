import { AppError } from "@/server/lib/errors";
import type { AiRun } from "@/shared/ai-visibility";
export declare class AiVisibilityError extends AppError {
    readonly reason: string;
    readonly runId?: string | undefined;
    constructor(reason: string, message: string, runId?: string | undefined);
}
/**
 * Our copy for an answer that failed for a reason with no error code. A failed
 * answer stores this copy or an error code, never a provider's message.
 */
export declare const AI_ANSWER_FAILURES: {
    readonly notArrived: "Our data provider hasn't returned this answer yet. We'll show it here if it arrives.";
    readonly previousNotArrived: "Our data provider hasn't returned this answer yet. You'll only be charged credits if we get it, and the answer will appear here.";
    readonly notCollected: "Our data provider hasn't returned some answers yet. You'll only be charged credits for the ones we get.";
    readonly runFailed: "The last check could not collect answers.";
    readonly notStarted: "Collection could not start.";
    readonly stoppedBeforeStart: "Collection stopped before it started.";
    readonly stopped: "Collection stopped before it finished.";
};
/** Classify stored codes before older free-form errors are mapped for display. */
export declare function aiRunFailureNotice(status: AiRun["status"], expected: number, errors: (string | null)[]): AiRun["failureNotice"];
/**
 * The error results show for an answer: an error code the client maps to its
 * own copy, or our failure copy. Older answers stored raw text. Our own
 * failures and the provider's rejections of a request we got wrong ("Invalid
 * 'location'.") read as internal errors. Any other text was a provider outage,
 * such as "Internal Server Error.".
 */
export declare function publicAiAnswerError(error: string | null): string | null;
