export type AutumnInvoice = {
    planIds: Array<string>;
    stripeId: string;
    processorType: string;
    status: string;
    total: number;
    currency: string;
    createdAt: number;
};
/** Maps a paid Autumn invoice to a Dub /track/sale body, or null when the
 *  invoice shouldn't be tracked. Autumn's `total` is in major units (dollars);
 *  Dub wants minor units. Prices are USD-only, so skip anything else rather
 *  than carrying a per-currency minor-unit table.
 *
 *  Refunds are not clawed back automatically: Autumn keeps a refunded
 *  invoice's status as "paid" and this response doesn't expose refund
 *  amounts, so refunded referral commissions must be adjusted manually in
 *  the Dub dashboard. */
export declare function buildDubSaleRequest(invoice: AutumnInvoice, organizationId: string): {
    invoiceId: string;
    amount: number;
    currency: string;
    eventName: string;
    paymentProcessor: string;
    metadata: {
        type: string;
    };
} | null;
