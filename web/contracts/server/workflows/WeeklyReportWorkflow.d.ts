import { WorkflowEntrypoint, type WorkflowEvent, type WorkflowStep } from "cloudflare:workers";
import type { WeeklyReportWeek } from "@/server/features/weekly-report/weeklyReportWindow";
type WeeklyReportWorkflowPayload = {
    week: WeeklyReportWeek;
    activeSinceIso: string;
};
export declare class WeeklyReportWorkflow extends WorkflowEntrypoint<Env, WeeklyReportWorkflowPayload> {
    run(event: WorkflowEvent<WeeklyReportWorkflowPayload>, engineStep: WorkflowStep): Promise<void>;
}
export {};
