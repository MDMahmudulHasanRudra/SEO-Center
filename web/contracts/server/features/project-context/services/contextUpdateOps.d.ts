import { type KeyPageRole, type ProjectContextUpdate } from "@/types/schemas/projectContext";
type ResolvedOp = {
    kind: "setBrandName";
    brandName: string | null;
} | {
    kind: "upsertSection";
    key: string;
    title: string | null;
    content: string;
} | {
    kind: "deleteSection";
    key: string;
} | {
    kind: "upsertCompetitors";
    rows: {
        domain: string;
        name: string | null;
        notes: string | null;
    }[];
} | {
    kind: "deleteCompetitors";
    domains: string[];
} | {
    kind: "upsertKeyPages";
    rows: {
        url: string;
        role: KeyPageRole | null;
        topic: string | null;
        notes: string | null;
    }[];
} | {
    kind: "deleteKeyPages";
    urls: string[];
} | {
    kind: "appendResearchLog";
    summary: string;
} | {
    kind: "deleteResearchLog";
    ids: string[];
};
/**
 * Resolves the batch against the state as it evolves, so a single call cannot
 * slip past a cap by splitting one list across several ops. Nothing is written
 * here: a rejected op throws before the first write, which is what keeps a
 * partially-applied batch impossible.
 */
export declare function resolveContextUpdates(updates: ProjectContextUpdate[], current: {
    customKeys: Set<string>;
    domains: Set<string>;
    urls: Set<string>;
}): ResolvedOp[];
export {};
