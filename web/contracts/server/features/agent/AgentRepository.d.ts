import { TurnStatus, type AgentRating, type HistoryOptions, type Turn } from "@/types/schemas/agent";
type Owner = {
    userId: string;
    projectId: string;
};
type ReadOptions = HistoryOptions & {
    ids?: string[];
    count?: number;
};
declare function read(owner: Owner, options?: ReadOptions): Promise<{
    turns: {
        updatedAt: string;
        position: number;
        id: string;
        startedAt: string | null;
        rating: AgentRating | null;
        question: string;
        answer: string;
        status: TurnStatus;
        activity: {
            title: string;
            detail?: string | undefined;
            report?: {
                title: string;
                savedAt: number;
            } | undefined;
            quote?: boolean | undefined;
            changesProject?: boolean | undefined;
            changedGoogleConnection?: "ga4" | "gsc" | undefined;
            starter?: import("@/types/schemas/agent").StarterSkill | undefined;
            recommendedSkill?: import("@/types/schemas/agent").StarterSkill | undefined;
            loadedSkill?: import("@/types/schemas/agent").StarterSkill | undefined;
            url?: string | undefined;
            failed?: boolean | undefined;
            startedAt?: number | undefined;
        }[];
        error: string | null;
    }[];
    latest: {
        threadId: string;
        position: number;
        id: string;
        startedAt: string | null;
        updatedAt: string;
        question: string;
        answer: string;
        activity: string;
        rating: AgentRating | null;
        status: TurnStatus;
        error: string | null;
    } | undefined;
    recovered: boolean;
    older: {
        id: string;
        position: number;
        updatedAt: string;
    } | null;
    newer: {
        id: string;
        position: number;
        updatedAt: string;
    } | null;
}>;
declare function claimSuggestion(owner: Owner, parentId: string | null): Promise<string | {
    questions: string[];
    save(suggestedQuestion: string | null): Promise<string | null>;
} | null>;
declare function recentKeywords(projectId: string): Promise<string[]>;
declare function start(owner: Owner, last: {
    threadId: string;
} | undefined, turn: Turn): Promise<string>;
declare function checkpoint(threadId: string, turn: Turn): Promise<boolean>;
declare function rate(owner: Owner, id: string, rating: AgentRating | null): Promise<void>;
declare function stop(owner: Owner, id: string): Promise<void>;
export declare const AgentRepository: {
    rate: typeof rate;
    read: typeof read;
    start: typeof start;
    checkpoint: typeof checkpoint;
    stop: typeof stop;
    claimSuggestion: typeof claimSuggestion;
    recentKeywords: typeof recentKeywords;
};
export {};
