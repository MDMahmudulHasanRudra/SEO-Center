import type { BillingCustomerStatusSnapshot } from "./customer-status-model";
export type BillingLifecycleEvent = {
    name: "subscription_started" | "plan_changed" | "payment_failed" | "subscription_canceled";
    planId: string;
};
type LifecycleSnapshot = Pick<BillingCustomerStatusSnapshot, "paidPlanId" | "paidPlanStatus" | "isPaying" | "pastDue" | "canceledAt" | "paidPlanPriced">;
/**
 * Compares the customer as it was at the last webhook with the customer as it
 * is now and names the transitions worth an email. A retried webhook compares
 * identical snapshots and yields nothing, which is the dedup.
 *
 * A move between priced plans is `plan_changed`, not a new subscription, so
 * an upgrade gets what its new plan sends (the Max welcome) without a
 * second thank-you for subscribing.
 *
 * Silent on purpose: un-cancelling, and a past-due subscription finally
 * expiring (they already got the payment email and did not choose to leave).
 */
export declare function deriveBillingLifecycleEvents(stored: LifecycleSnapshot, next: LifecycleSnapshot): BillingLifecycleEvent[];
/** Contact-level summary for Loops audience filters. Covers every plan that
 *  grants `paid_plan`, not just priced ones, so segments keep matching the
 *  existing `billingPlanId`/`billingPlanStatus` properties. */
export declare function getBillingState(snapshot: Pick<LifecycleSnapshot, "paidPlanId" | "paidPlanStatus" | "pastDue" | "canceledAt">): string;
export {};
