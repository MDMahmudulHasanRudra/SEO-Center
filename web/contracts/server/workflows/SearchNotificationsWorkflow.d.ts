import { WorkflowEntrypoint, type WorkflowEvent, type WorkflowStep } from "cloudflare:workers";
type Payload = {
    endDate: string;
    scheduledAt: number;
    resumeAfter?: string;
};
export declare class SearchNotificationsWorkflow extends WorkflowEntrypoint<Env, Payload> {
    run(event: WorkflowEvent<Payload>, engineStep: WorkflowStep): Promise<string | undefined>;
}
export {};
