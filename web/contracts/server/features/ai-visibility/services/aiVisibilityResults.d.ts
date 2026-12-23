import type { AiAnswer, AiObservationRow, AiResults, AiRun, AiSources } from "@/shared/ai-visibility";
import type { AiPageResultsInput, AiResultsInput, AiSourcesInput } from "@/types/schemas/ai-visibility";
import { type ObservationRow, type RunRow } from "../repositories/AiVisibilityRepository";
export declare function aiRunView(run: RunRow, observations: Pick<ObservationRow, "status" | "error">[]): AiRun;
export declare function loadAiResults(input: AiResultsInput): Promise<AiResults>;
/**
 * App reads: up to limit rows of the bounded set in one call, with history
 * metadata. The MCP results contract remains paged.
 */
export declare function loadAiPageResults(input: AiPageResultsInput): Promise<{
    runId: string;
    run: AiRun | null;
    totalCount: number;
    summaries: import("@/shared/ai-visibility").AiBrandSummary[];
    coverage: {
        expected: number;
        completed: number;
        noAnswer: number;
        failed: number;
        pending: number;
    };
    appliedFilters: {
        topic: string | undefined;
        engines: ("chatgpt" | "claude" | "gemini" | "google_ai_mode" | "google_ai_overview" | "perplexity")[] | undefined;
        competitorGap: boolean;
        branded: "all" | "branded" | "neutral";
    };
    truncated: boolean;
    rows: AiObservationRow[];
    historyRuns: {
        id: string;
        createdAt: string;
        trigger: "baseline" | "manual" | "scheduled";
    }[];
}>;
export declare function loadAiAnswer(input: {
    projectId: string;
    observationId: string;
}, { full }?: {
    full?: boolean | undefined;
}): Promise<AiAnswer>;
/** Every answer of one run in full, from a single result-set read. */
export declare function loadAiFullAnswers(input: AiResultsInput): Promise<{
    result: {
        runId: string;
        run: AiRun | null;
        rows: AiObservationRow[];
        totalCount: number;
        summaries: import("@/shared/ai-visibility").AiBrandSummary[];
        coverage: {
            expected: number;
            completed: number;
            noAnswer: number;
            failed: number;
            pending: number;
        };
        appliedFilters: {
            topic: string | undefined;
            engines: ("chatgpt" | "claude" | "gemini" | "google_ai_mode" | "google_ai_overview" | "perplexity")[] | undefined;
            competitorGap: boolean;
            branded: "all" | "branded" | "neutral";
        };
        truncated: boolean;
    };
    answers: AiAnswer[];
}>;
export declare function loadAiSources(input: AiSourcesInput): Promise<AiSources>;
