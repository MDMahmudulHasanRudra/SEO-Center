import type { EnsuredUserContext } from "@/middleware/ensure-user/types";
type BillingCaller = Pick<EnsuredUserContext, "organizationId" | "role">;
type BillingInvoice = {
    id: string;
    /** Stripe's invoice number, as printed on the PDF. */
    number: string | null;
    createdAt: number;
    /** The billing period of the invoice's lines, in epoch ms. Null on one-off
     *  purchases such as top-ups. */
    periodStart: number | null;
    periodEnd: number | null;
    /** Major units (dollars), as Autumn reports them. */
    total: number;
    currency: string;
    status: string;
    pdfUrl: string | null;
};
export declare function listOrganizationInvoices(caller: BillingCaller): Promise<{
    invoices: BillingInvoice[];
    hasMore: boolean;
}>;
/** Stripe emails a receipt for each paid invoice to the billing email. Autumn
 *  stores the setting on the customer and triggers the email. */
export declare function setOrganizationInvoiceEmails(caller: BillingCaller, enabled: boolean): Promise<void>;
export {};
