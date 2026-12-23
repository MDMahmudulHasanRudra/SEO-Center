import type { SaveAiTrackerInput } from "@/types/schemas/ai-visibility";
/** Creates or edits tracking. A new tracker starts weekly, first check a week out. */
export declare function saveTracker(input: SaveAiTrackerInput): Promise<{
    state: import("@/shared/ai-visibility").AiTrackerState;
    created: number;
    updated: number;
    skipped: number;
}>;
