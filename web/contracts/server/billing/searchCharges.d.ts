import { AppError } from "@/server/lib/errors";
export type SearchProvider = "cloro" | "dataforseo";
/** Preserve request-level spend separately from a billed task failure. */
export declare function withReportedCharge(error: AppError, costUsd: number): AppError;
export declare enum ChargeAt {
    Submission = "submission",
    Completion = "completion"
}
export declare const queuedChargeAt: Record<SearchProvider, ChargeAt>;
export interface TerminalSearchCost {
    costUsd: number;
    /** Only present if the provider omitted the actual charge. */
    legacyQuoteUsd?: number;
}
/** Only receipts issued under the old terms may use an unconfirmed quote. */
export declare function terminalSearchCost(task: {
    confirmedChargesOnly?: true;
}, result: TerminalSearchCost): number;
