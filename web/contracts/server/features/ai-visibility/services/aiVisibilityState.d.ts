import { type AiTrackerState } from "@/shared/ai-visibility";
export declare function getTracker(input: {
    projectId: string;
}, { reconcile }?: {
    reconcile?: boolean | undefined;
}): Promise<AiTrackerState>;
