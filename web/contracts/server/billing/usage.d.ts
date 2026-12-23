/** The organization's usage over the last 30 days, in USD, as the billing
 *  page charts it. */
export declare function getOrganizationBillingUsage(organizationId: string, timezone: string): Promise<{
    days: {
        date: number;
        usd: number;
    }[];
    features: {
        label: string;
        usd: number;
    }[];
    projects: {
        label: string;
        usd: number;
    }[];
}>;
export type BillingUsage = Awaited<ReturnType<typeof getOrganizationBillingUsage>>;
