/** Deletes up to 80 finished runs older than 13 months, with their answers. */
export declare function pruneAiHistory(now: Date): Promise<void>;
