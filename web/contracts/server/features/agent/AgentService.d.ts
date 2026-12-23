import { TurnStatus, type AgentRating, type HistoryOptions, type SendInput } from "@/types/schemas/agent";
import { type AgentOwner as Owner } from "./access";
import type { AgentContext } from "./runAgent";
declare function history(user: Owner, options?: HistoryOptions): Promise<{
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
export declare function streamTurn(user: AgentContext, input: SendInput, request: Request): Promise<Response>;
export declare const AgentService: {
    send(user: AgentContext, input: SendInput, request: Request): Promise<Response>;
    history: typeof history;
    rate(user: Owner, id: string, rating: AgentRating | null): Promise<void>;
    updates(user: Owner, ids: string[]): Promise<{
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
    }[]>;
    suggestQuestion(user: AgentContext, parentId: string | null): Promise<string | null>;
    stop: (owner: {
        userId: string;
        projectId: string;
    }, id: string) => Promise<void>;
};
export {};
