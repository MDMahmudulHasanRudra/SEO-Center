/** Finished runs from every trigger, oldest first. */
export declare function listTrendRuns(projectId: string, since: string, end: string): Promise<{
    id: string;
    trackerId: string;
    projectId: string;
    trigger: "baseline" | "manual" | "scheduled";
    status: "completed" | "failed" | "partial" | "queued" | "running";
    locationCode: number;
    languageCode: string;
    createdAt: string;
    completedAt: string | null;
}[]>;
/** Aggregate in SQL so exporting a period never loads answer text or all its sources. */
export declare function getTrendBreakdown(projectId: string, start: string, end: string): Promise<{
    brands: {
        domain: string;
        own: boolean;
        answers: number;
        mentions: number;
        citations: number;
    }[];
    pages: {
        url: string;
        answers: number;
        prompts: number;
    }[];
}>;
/** One row per answer with the own brand's identity and results. */
export declare function getTrendObservations(runIds: string[]): Promise<{
    runId: string;
    promptId: string;
    engine: "chatgpt" | "claude" | "gemini" | "google_ai_mode" | "google_ai_overview" | "perplexity";
    branded: boolean;
    status: "completed" | "failed" | "pending";
    hasAnswer: number;
    brandName: string | null;
    brandDomain: string | null;
    mentioned: boolean | null;
    cited: boolean | null;
}[]>;
