import { type PlanStatus } from "@/shared/billing";
import { type AutoReloadStatus } from "@/server/billing/auto-reload-status";
import type { BillingCustomerContext } from "@/server/billing/subscription";
export declare function initializeOrganizationBilling({ organization, user, }: {
    organization: {
        id: string;
    };
    user: {
        email: string;
    };
}): Promise<void>;
/** The organization's plan and credits, as the billing screens show them. */
type BillingAccount = {
    planStatus: PlanStatus;
    /** The plan that granted the paid entitlement. Null on the free plan and
     *  for paid access granted by hand. */
    paidPlanId: string | null;
    /** The paid plan's display name from Autumn; its ID when Autumn has no
     *  subscription to name it from. */
    paidPlanName: string | null;
    /** What the paid plan grants each month, in USD. 0 on the free plan. */
    monthlyCreditsUsd: number;
    monthlyRemainingUsd: number;
    topUpRemainingUsd: number;
    hasManagedAccess: boolean;
    isPastDue: boolean;
    /** When the monthly credits refill, in epoch ms. Null for the free plan's
     *  one-time credits and for a paid plan canceled at period end, which ends
     *  then instead of refilling. */
    monthlyRefillsAt: number | null;
    /** Stripe emails a receipt for each paid invoice. */
    invoiceEmailsEnabled: boolean;
    /** Automatic top-up purchases. Null when never set up. */
    autoReload: AutoReloadStatus | null;
    /** Whether turning auto-reload on charges the card for the first reload
     *  at once; the page says so on the button. */
    autoReloadPrimesOnEnable: boolean;
};
export declare function getOrganizationBillingAccount(context: BillingCustomerContext): Promise<BillingAccount>;
export {};
