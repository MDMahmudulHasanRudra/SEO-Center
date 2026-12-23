import type { EnsuredUserContext } from "@/middleware/ensure-user/types";
import { type CheckoutPlanId } from "@/shared/billing";
/**
 * Self-serve upgrades to a pricier monthly plan. Credits are what a plan
 * sells, so an upgrade is prorated by credits rather than days: it starts a
 * new monthly cycle today at the new plan's full price, with no refund for
 * the old plan's unused days, and the credits left from the old plan carry
 * over until the new cycle's refill. Autumn's default would charge only the
 * rest of the month and still grant the whole allowance, selling a month of
 * the bigger plan's credits for a day's price at the end of a cycle.
 */
type BillingCaller = Pick<EnsuredUserContext, "organizationId" | "role">;
/** What the upgrade charges today, the credits it carries over, and when
 *  and for how much the new plan renews. */
export declare function previewOrganizationPlanUpgrade(caller: BillingCaller, { planId }: {
    planId: CheckoutPlanId;
}): Promise<{
    chargeUsd: number;
    carriedUsd: number;
    renewsAt: number;
    renewalUsd: number;
}>;
/** Charges the saved card and moves the organization to the new plan. Returns
 *  a payment link only when the bank asks the customer to confirm. */
export declare function upgradeOrganizationPlan(caller: BillingCaller, { planId, origin }: {
    planId: CheckoutPlanId;
    origin: string;
}): Promise<{
    paymentUrl: string | null;
}>;
export {};
