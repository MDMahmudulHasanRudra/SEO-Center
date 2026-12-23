import type { BillingCustomerContext } from "@/server/billing/subscription";
export type WebsiteStyleguideInput = {
    domain?: string;
    directUrl?: string;
    colorScheme?: "light" | "dark";
};
export declare function getWebsiteStyleguide(customer: BillingCustomerContext, input: WebsiteStyleguideInput): Promise<{
    domain: string | null;
    finalDomState: string | null;
    mode: string | null;
    colors: {
        accent: string | null;
        background: string | null;
        text: string | null;
    };
    typography: Record<string, unknown> | null;
    elementSpacing: Record<string, unknown> | null;
    shadows: Record<string, unknown> | null;
    fontLinks: Record<string, unknown> | null;
    components: Record<string, unknown> | null;
}>;
export type ResearchWebInput = {
    task: string;
    mode: "fast" | "ultra";
    jsonFormat?: Record<string, unknown>;
    sources?: string[];
    excludeSources?: string[];
};
export declare function researchWeb(customer: BillingCustomerContext, input: ResearchWebInput): Promise<{
    partial: boolean;
    answer: Record<string, unknown>;
    sources: string[];
}>;
