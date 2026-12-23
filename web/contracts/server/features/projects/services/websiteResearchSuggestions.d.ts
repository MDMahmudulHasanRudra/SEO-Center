import type { WebsiteResearch } from "@/types/schemas/projectWebsite";
/** Drops a topic that repeats an earlier topic's name or any prompt. */
export declare function dropRepeatedTopics(topics: WebsiteResearch["suggestedTopics"]): {
    name: string;
    prompts: string[];
}[];
/** Keeps competitors that a page read during the research verifies. */
export declare function keepVerifiedCompetitors(competitors: WebsiteResearch["competitors"], sources: Set<string>, domain: string): {
    name: string;
    domain: string;
    notes: string;
    sourceUrl: string;
}[];
