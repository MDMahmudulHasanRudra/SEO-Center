import type { BillingCustomerStatusSnapshot } from "./customer-status-model";
export declare const LOOPS_BILLING_PLAN_NONE = "none";
export declare function getBillingLoopsContactProperties(snapshot: Pick<BillingCustomerStatusSnapshot, "paidPlanId" | "paidPlanStatus" | "pastDue" | "canceledAt">): {
    billingPlanId: string;
    billingPlanStatus: string;
    billingState: string;
};
