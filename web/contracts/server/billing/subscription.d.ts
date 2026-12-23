import type { EnsuredUserContext } from "@/middleware/ensure-user/types";
import { AUTUMN_SEO_DATA_BALANCE_FEATURE_ID, AUTUMN_SEO_DATA_TOPUP_BALANCE_FEATURE_ID } from "@/shared/billing";
import type { CreditFeature } from "@/shared/billing-credit-features";
export type BillingCustomerContext = Pick<EnsuredUserContext, "organizationId" | "userEmail" | "userId"> & {
    projectId?: string;
};
export declare function getOrCreateOrganizationCustomer(context: BillingCustomerContext): Promise<{
    id: string;
}>;
export declare function customerHasPaidPlan(customerId: string, opts?: {
    retryDenied?: boolean;
}): Promise<boolean>;
/**
 * The plan that grants the organization's paid entitlement. Null on the free
 * plan, for paid access granted by hand, and for an organization with no
 * Autumn customer yet (see customerHasPaidPlan).
 */
export declare function getPaidPlanId(customerId: string): Promise<string | null>;
export declare function getUsageCreditsRemaining(customerId: string): Promise<{
    monthlyRemaining: number;
    topupRemaining: number;
    topupBudgetReached: boolean;
}>;
/**
 * Confirm a depleted balance against the full customer object. Autumn's
 * /check has briefly returned stale balances after upgrades. Proceed on the
 * confirmed reading and log disagreements for investigation.
 */
export declare function checkUsageCreditsDepleted(customer: BillingCustomerContext): Promise<{
    depleted: boolean;
    monthlyRemaining: number;
    topupRemaining: number;
    /** Depleted because the monthly auto-reload budget is spent, with top-up
     *  credits still in the balance; the refusal copy says to raise it. */
    budgetReached: boolean;
}>;
export type UsageCreditFeatureId = typeof AUTUMN_SEO_DATA_BALANCE_FEATURE_ID | typeof AUTUMN_SEO_DATA_TOPUP_BALANCE_FEATURE_ID;
export type UsageCreditHold = {
    lockId: string;
    featureId: UsageCreditFeatureId;
    estimatedCredits: number;
    /** Indexes of the reserved provider calls this hold covers. */
    callIndexes: readonly number[];
};
/**
 * Atomically holds `credits` on one balance feature. Autumn refuses the hold
 * (allowed: false) when the balance is short, so concurrent calls cannot all
 * pass on the same reading the way a plain balance check lets them.
 *
 * The SDK fails open on a failed request (timeout, 5xx) with `allowed: true,
 * balance: null`, including one Autumn actually processed; that is a broken
 * read, not a wallet, so retry it (untilAutumnAnswers) and then fail closed.
 * Every retry reuses the lockId: a 409 `lock_already_exists` means an earlier
 * attempt's hold landed (a refusal creates no lock, and the lockId is new), so
 * the call proceeds on it instead of stranding a second hold for HOLD_TTL_MS.
 * The SDK's own 5xx retry is off (AUTUMN_TRACK_RETRY_OPTIONS). An absent
 * feature reads `allowed: false, balance: null` and is a genuine refusal.
 */
export declare function holdCredits(args: {
    customerId: string;
    featureId: UsageCreditFeatureId;
    estimatedCredits: number;
    callIndexes: readonly number[];
    properties: Record<string, unknown>;
    ttlMs?: number;
    lockPrefix?: string;
}): Promise<{
    hold: UsageCreditHold;
    allowed: boolean;
    balance: import("autumn-js").Balance | null;
}>;
export declare const TASK_HOLD_CREDITS = 25;
/**
 * Holds credits for one research task that
 * `checkUsageCreditsDepleted` admitted, so a burst of them can't all start on
 * the same balance: the reading that admitted each one is the same until
 * their spend is billed. The hold is at most the pool's balance, so any
 * positive balance still admits one task, however small, but Autumn refuses a
 * hold once the balance is held by others. Returns null when refused.
 * Release the hold with `releaseTaskCredits` once the work is billed.
 */
export declare function holdTaskCredits(customer: BillingCustomerContext, balance: {
    monthlyRemaining: number;
    topupRemaining: number;
}): Promise<UsageCreditHold | null>;
/** Releases a `holdTaskCredits` hold. Never throws: an unreleased hold
 *  expires on its own at the hold TTL. */
export declare function releaseTaskCredits(customer: BillingCustomerContext, hold: UsageCreditHold): Promise<void>;
/**
 * Reserves credits for a batch of provider calls before they are made, from
 * one estimate per call, and places each call where a hold of its own would
 * land: in order, on monthly `usage_credits` while they cover it, else on
 * `topup_credits`, else the call is refused. At most one hold per pool, so
 * the common case (monthly covers the batch) is a single Autumn request.
 *
 * Throws INSUFFICIENT_CREDITS when no call fits; `refusedCalls` lists the
 * ones that did not when some did. Either way the refusal event and the
 * credits-exhausted email event are sent. A top-up balance that covers the
 * estimate and still refuses is the organization's monthly auto-reload
 * budget (Autumn's usage limit): the error says so, as nothing but raising
 * it or the next cycle helps. Any other refusal gives the estimate and the
 * balance, for the agent to tell the user, unless Autumn returned no monthly
 * balance to quote.
 * The caller must settle every returned hold with `settleUsageCredits` once
 * its calls' real cost is known.
 */
export declare function reserveUsageCredits(args: {
    customer: BillingCustomerContext;
    customerId: string;
    callCredits: number[];
    creditFeature?: CreditFeature;
    /** Provider name recorded on the hold (defaults to "dataforseo"). */
    provider?: string;
    /** How long an unsettled hold keeps its credits; see holdCredits. */
    ttlMs?: number;
}): Promise<{
    holds: UsageCreditHold[];
    refusedCalls: number[];
}>;
/**
 * Confirms `credits` against a hold (Autumn deducts that amount, above or
 * below the hold, and returns the rest), or releases the hold when `credits`
 * is 0. Retries while Autumn gives no answer. `landed: false` means the
 * deduction may be lost; the hold then expires at its TTL.
 */
export declare function finalizeHold(hold: UsageCreditHold, credits: number, properties: Record<string, unknown>): Promise<{
    landed: boolean;
    error?: unknown;
}>;
/**
 * Settles a hold on the provider's real cost: confirms the deduction at the
 * actual credits (Autumn deducts the override, above or below the hold, and
 * returns the rest) or releases the hold when nothing was billed. A hold can
 * cover several provider calls; each is credited separately, so a batch is
 * charged exactly what the same calls would cost one by one. Never
 * throws: the customer already has the data, so a finalize that still fails
 * after its retries is logged with everything needed to reconcile it and the
 * hold expires at its TTL.
 */
export declare function settleUsageCredits(args: {
    customer: BillingCustomerContext;
    hold: UsageCreditHold;
    /** Resolved from the billed path by the caller; unknown for an unbilled call. */
    creditFeature?: CreditFeature;
    /** Provider name recorded on the settlement (defaults to "dataforseo"). */
    provider?: string;
    /** Billed provider calls under this hold; empty when none was charged. */
    costs: Array<{
        costUsd: number;
        path: string[];
    }>;
}): Promise<void>;
/**
 * Deducts a USD provider cost from the org's shared usage-credit pool after
 * the fact: applies the platform markup, converts to credits, spends monthly
 * `usage_credits` first then `topup_credits`, and emits the
 * usage:credits_consume event. LLM research uses this (token cost is
 * unknowable up front); DataForSEO calls reserve-then-settle instead. Pass
 * `monthlyRemaining` from the balance check that gated the call.
 */
export declare function trackUsageCreditSpend(args: {
    customer: BillingCustomerContext;
    customerId: string;
    creditFeature: CreditFeature;
    costUsd: number;
    monthlyRemaining: number;
    /**
     * Admitted research spends available top-ups, then overdraws monthly credits.
     * Every hosted org has a monthly balance; a top-up balance may not exist yet.
     */
    overdraft?: {
        topupRemaining: number;
    };
    properties?: Record<string, unknown>;
}): Promise<{
    monthlyCredits: number;
    topupCredits: number;
}>;
