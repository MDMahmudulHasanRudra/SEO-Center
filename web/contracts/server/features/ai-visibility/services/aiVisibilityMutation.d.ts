import { type ConfigurationRows } from "../repositories/AiVisibilityRepository";
import type { AiTrackerPatch } from "@/types/schemas/ai-visibility";
export declare function requireConfiguration(projectId: string): Promise<ConfigurationRows>;
/** Applies a patch to the saved tracker, or to a new one in the project's market. */
export declare function projectPatch(projectId: string, patch: AiTrackerPatch, previous: ConfigurationRows | null): Promise<{
    rows: ConfigurationRows;
    created: number;
    updated: number;
    skipped: number;
}>;
