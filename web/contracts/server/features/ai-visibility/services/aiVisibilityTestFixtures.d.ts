import type { AiTrackerPatch } from "@/types/schemas/ai-visibility";
export declare const customer: {
    organizationId: string;
    userId: string;
    userEmail: string;
};
/** A new tracker for `project` with the given patch applied. */
export declare function configuration(patch?: AiTrackerPatch, projectId?: string): import("../repositories/aiVisibilityConfigurationRepository").ConfigurationRows;
