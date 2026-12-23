import type { BillingCustomerContext } from "@/server/billing/subscription";
export type SearchCompaniesInput = {
    query: string;
    mode: "fast" | "ultra";
    countries?: string[];
    employeesMin?: number;
    employeesMax?: number;
    cursor?: string;
};
export declare function searchCompanies(customer: BillingCustomerContext, input: SearchCompaniesInput): Promise<{
    companies: {
        name: string;
        domain: string;
        description: string | null;
        industries: string[];
        headquarters: string | null;
        employees: string | null;
        foundedYear: number | null;
        organizationType: string | null;
        operatingStatus: string | null;
        revenueMinUsd: number | null;
        revenueMaxUsd: number | null;
        fundingTotalUsd: number | null;
        latestRound: string | null;
        stockSymbols: string[];
        socials: {
            [k: string]: string;
        };
    }[];
    nextCursor: string | null;
}>;
