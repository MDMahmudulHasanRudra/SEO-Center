import { WorkflowEntrypoint, type WorkflowEvent, type WorkflowStep } from "cloudflare:workers";
import type { BillingCustomerContext } from "@/server/billing/subscription";
type LocalRankPayload = {
    checkId: string;
    customer: BillingCustomerContext;
};
export declare class LocalRankWorkflow extends WorkflowEntrypoint<Env, LocalRankPayload> {
    run(event: WorkflowEvent<LocalRankPayload>, engineStep: WorkflowStep): Promise<void>;
}
export {};
