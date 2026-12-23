import type { BillingCustomerContext } from "@/server/billing/subscription";
import type { PostedAiTrackingTask } from "@/server/lib/dataforseo";
import type { AiReservation } from "../providers/search";
/** The same reservation can cover several posts of uncharged items. */
export type AiPostedHold = AiReservation & {
    tasks: PostedAiTrackingTask[];
};
/** Settle each reported charge once, independently of answer parsing or storage. */
export declare function settleAiRun(runId: string, customer: BillingCustomerContext, holds: AiPostedHold[], taskCosts?: Record<string, number>): Promise<void>;
