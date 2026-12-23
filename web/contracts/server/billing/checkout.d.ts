import type { EnsuredUserContext } from "@/middleware/ensure-user/types";
import { type CheckoutPlanId } from "@/shared/billing";
type BillingCaller = Pick<EnsuredUserContext, "organizationId" | "role">;
export declare function createPlanCheckoutUrl(caller: BillingCaller, args: {
    planId: CheckoutPlanId;
    redirectTo: string;
    origin: string;
}): Promise<string>;
export declare function createTopUpCheckoutUrl(caller: BillingCaller, args: {
    amountUsd: number;
    origin: string;
}): Promise<string>;
export declare function createBillingPortalUrl(caller: BillingCaller, args: {
    returnTo: string;
    origin: string;
}): Promise<string>;
export {};
