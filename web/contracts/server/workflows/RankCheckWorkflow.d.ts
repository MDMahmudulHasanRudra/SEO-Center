import { WorkflowEntrypoint, type WorkflowEvent, type WorkflowStep } from "cloudflare:workers";
import { type BillingCustomerContext } from "@/server/billing/subscription";
import { type SerpProvider } from "@/server/lib/serp-provider";
interface RankCheckParams {
    runId: string;
    configId: string;
    billingCustomer: BillingCustomerContext;
    projectId: string;
    domain: string;
    locationCode: number;
    languageCode: string;
    locationName?: string;
    devices: "both" | "desktop" | "mobile";
    serpDepth: number;
    trigger: "manual" | "scheduled";
    keywordIds?: string[];
    serpProvider?: SerpProvider;
    maxCostCredits?: number;
}
export declare class RankCheckWorkflow extends WorkflowEntrypoint<Env, RankCheckParams> {
    run(event: WorkflowEvent<RankCheckParams>, step: WorkflowStep): Promise<void>;
    private runScoped;
}
export {};
