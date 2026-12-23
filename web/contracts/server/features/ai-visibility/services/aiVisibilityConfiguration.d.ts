import type { AiTrackerPatch } from "@/types/schemas/ai-visibility";
import { type AiBrand, type AiEngine } from "@/shared/ai-visibility";
import type { ConfigurationRows, PromptRow, TrackerRow } from "../repositories/AiVisibilityRepository";
export declare function trackerEngines(tracker: TrackerRow): AiEngine[];
export declare function activeAiPrompts(config: ConfigurationRows): PromptRow[];
/** Topics of unarchived prompts, in name order. */
export declare function aiTopics(config: ConfigurationRows): string[];
/** The prompts and engines a check collects: every answer it pays for. */
export declare function aiScope(config: ConfigurationRows, promptIds?: string[]): {
    prompts: {
        archived: boolean;
        createdAt: string;
        id: string;
        paused: boolean;
        text: string;
        topic: string;
        trackerId: string;
    }[];
    engines: AiEngine[];
};
/** The project's own brand, then its competitors, from shared project context. */
export declare function aiBrands(project: {
    name: string;
    brandName: string | null;
    domain: string | null;
}, competitors: {
    name: string | null;
    domain: string;
}[]): AiBrand[];
export declare function projectAiConfiguration(input: {
    previous: ConfigurationRows | null;
    projectId: string;
    projectMarket: {
        locationCode: number;
        languageCode: string;
    };
    patch: AiTrackerPatch;
    now: string;
}): {
    rows: ConfigurationRows;
    created: number;
    updated: number;
    skipped: number;
};
