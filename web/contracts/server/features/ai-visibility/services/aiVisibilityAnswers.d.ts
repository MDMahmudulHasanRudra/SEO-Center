import { pollSearch, type AiPendingTask, type Answer } from "../providers/search";
import type { AiBrand } from "@/shared/ai-visibility";
/** Brands come from the project as each answer is matched. */
export declare function runBrands(runId: string): Promise<AiBrand[] | null>;
/**
 * Reads each task once (task_get is free), a chunk at a time, and hands each
 * result over as it comes. A failed read counts as pending, to be read again.
 */
export declare function readAiTasks(runId: string, tasks: AiPendingTask[], unsaved: Set<string>, stage: "read" | "late" | "final", onResult: (task: AiPendingTask, result: Awaited<ReturnType<typeof pollSearch>>) => Promise<unknown>): Promise<Record<string, number> | undefined>;
/** Saves a finished answer with its citations and brand results, or fails it. */
export declare function saveAiOutcome(runId: string, task: {
    tag: string;
}, outcome: Answer, brands: AiBrand[]): Promise<void>;
