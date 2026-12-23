import type { ObservationRow } from "./aiVisibilityConfigurationRepository";
export type ObservationWithPrompt = ObservationRow & {
    prompt: string;
    topic: string;
};
/** Answers with their prompt's exact text and current topic. */
export declare function getObservations(runIds: string[], promptId?: string): Promise<ObservationWithPrompt[]>;
export declare function getObservation(id: string): Promise<{
    id: string;
    runId: string;
    promptId: string;
    engine: "chatgpt" | "claude" | "gemini" | "google_ai_mode" | "google_ai_overview" | "perplexity";
    branded: boolean;
    status: "completed" | "failed" | "pending";
    collectedAt: string | null;
    error: string | null;
    prompt: string;
    topic: string;
    answerMarkdown: string | null;
}>;
/** The tracking table needs the answer's presence and citation count.
 * Keep full answers and source URLs in the database until opened. Select
 * matches by the same project-checked runs (at most 50), so even a run with
 * 1,800 answers needs only two reads and fits D1's parameter limit. */
export declare function getObservationSummaries(runIds: string[], promptId?: string): Promise<{
    observations: {
        id: string;
        runId: string;
        promptId: string;
        engine: "chatgpt" | "claude" | "gemini" | "google_ai_mode" | "google_ai_overview" | "perplexity";
        branded: boolean;
        status: "completed" | "failed" | "pending";
        collectedAt: string | null;
        error: string | null;
        prompt: string;
        topic: string;
        hasAnswer: number;
        citationCount: number;
    }[];
    matches: {
        id: string;
        observationId: string;
        name: string;
        domain: string;
        own: boolean;
        mentioned: boolean;
        cited: boolean;
        firstMention: number | null;
    }[];
}>;
