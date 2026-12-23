import { type BillingCustomerContext, type UsageCreditHold } from "@/server/billing/subscription";
import { type RenderUsage } from "@/shared/audit-rendering";
/** Credits held for one rendered audit, monthly balance first, then top-up. */
export type RenderingLock = UsageCreditHold;
/**
 * Holds a hosted rendered audit's estimated cost before it starts
 * (`renderingHoldCredits`). A site that falls back to Context more than that
 * covers stops crawling when the hold runs out. Throws INSUFFICIENT_CREDITS
 * when the monthly and top-up balances together cannot cover it. Returns no
 * locks outside hosted mode, where rendering is unmetered.
 *
 * Unlike a single DataForSEO call, one audit's hold is large enough to split:
 * the monthly balance covers what it can and top-up covers the rest.
 */
export declare function lockRenderingCredits(input: {
    customer: BillingCustomerContext;
    auditId: string;
    maxPages: number;
}): Promise<RenderingLock[]>;
/** Returns every held credit, for an audit that never started. */
export declare function releaseRenderingLocks(locks: RenderingLock[]): Promise<void>;
/**
 * Charges the credits the audit used against its locks, monthly first, and
 * releases the rest. Never throws: a settlement that fails leaves the hold to
 * expire, which returns it to the customer.
 */
export declare function settleRenderingLocks(input: {
    customer: BillingCustomerContext;
    auditId: string;
    locks: RenderingLock[];
    usage: RenderUsage;
}): Promise<void>;
