export type BillingCustomerStatusSnapshot = {
    organizationId: string;
    isPaying: boolean;
    paidPlanId: string | null;
    paidPlanStatus: string | null;
    pastDue: boolean;
    canceledAt: number | null;
    /** Whether the paid plan charges a base price, read off the plan Autumn
     *  returns with the subscription. Null when the plan wasn't expanded, as in
     *  rows stored before the sync started asking for it. */
    paidPlanPriced: boolean | null;
    customerJson: string;
    syncedAt: string;
};
export declare function deriveBillingCustomerStatusSnapshot(input: unknown): BillingCustomerStatusSnapshot;
