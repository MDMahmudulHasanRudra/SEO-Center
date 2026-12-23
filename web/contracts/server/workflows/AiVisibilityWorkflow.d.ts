import { runPromptBatch } from "@/server/features/ai-visibility/services/aiPromptAnswers";
import { WorkflowEntrypoint, type WorkflowEvent, type WorkflowStep } from "cloudflare:workers";
import { runPromptResearch } from "@/server/features/ai-visibility/services/aiPromptResearch";
import type { BillingCustomerContext } from "@/server/billing/subscription";
type AiVisibilityPayload = ({
    runId: string;
    provider?: "cloro";
} | {
    promptBatch: Parameters<typeof runPromptBatch>[0];
} | {
    promptResearch: Parameters<typeof runPromptResearch>[0];
} | {
    setupProjectId: string;
    runSeededTracking?: boolean;
}) & {
    customer: BillingCustomerContext;
};
export declare class AiVisibilityWorkflow extends WorkflowEntrypoint<Env, AiVisibilityPayload> {
    run(event: WorkflowEvent<AiVisibilityPayload>, engineStep: WorkflowStep): Promise<{
        costUsd: number;
    } | {
        count: number;
    } | {
        review: import("@/types/schemas/projectWebsite").WebsiteResearch | null;
    } | undefined>;
}
export {};
