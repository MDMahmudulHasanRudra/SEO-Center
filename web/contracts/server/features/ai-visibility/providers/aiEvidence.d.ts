import type { AiEngine } from "@/shared/ai-visibility";
import type { LlmResponseResult } from "@/server/lib/dataforseoLlmSchemas";
export interface AiCitation {
    url: string;
    domain: string;
    title: string | null;
    position: number;
}
export interface ParsedAiAnswer {
    /** Null when the engine gave no answer (or Google showed no AI Overview). */
    answerMarkdown: string | null;
    /** Plain prose for brand matching; empty without an answer. */
    answerText: string;
    citations: AiCitation[];
    collectedAt: string | null;
}
/**
 * Normalize one DataForSEO task result. No URL fetches or model calls: all
 * evidence comes from the captured result. Returns null for an unreadable
 * result.
 */
export declare function parseDataforseoAnswer(raw: unknown, engine: AiEngine): ParsedAiAnswer | null;
/** A Google page without an overview is a successful check with no answer. */
export declare function parseCloroAnswer(raw: unknown, engine: AiEngine): ParsedAiAnswer | null;
/**
 * Normalize one live LLM Responses answer. The message sections hold the
 * answer, and their annotations hold the cited pages.
 */
export declare function parseLlmResponseAnswer(result: LlmResponseResult): ParsedAiAnswer;
/**
 * Plain answer prose for brand matching. Citation pills (`[1]`, `[example.com]`)
 * are evidence of a source, not a textual mention, so they are removed.
 */
export declare function markdownToText(markdown: string): string;
