import { type AiBrand } from "@/shared/ai-visibility";
import type { ParsedAiAnswer } from "../providers/aiEvidence";
export declare function ownedAiDomain(hostname: string, owned: string): boolean;
export declare function aiMentionSpans(text: string, names: string[]): {
    start: number;
    end: number;
}[];
/** Answer text naming the brand. A brand named "acme.com" is written "Acme". */
export declare function aiBrandNames(brand: Pick<AiBrand, "name" | "domain" | "own">): string[];
/**
 * A brand is mentioned when its name or domain appears in the answer prose,
 * and cited when the answer cites a page on its domain. A generic brand name
 * can count as a mention of something else; that is accepted for simplicity.
 */
export declare function matchAiBrand(answer: ParsedAiAnswer, brand: Pick<AiBrand, "name" | "domain" | "own">): {
    mentioned: boolean;
    cited: boolean;
    firstMention: number;
};
/** The project's own brand. Prompt cohorts must include diagnostics that name it only by URL. */
export declare function aiPromptIsBranded(prompt: string, brand: Pick<AiBrand, "name" | "domain">): boolean;
