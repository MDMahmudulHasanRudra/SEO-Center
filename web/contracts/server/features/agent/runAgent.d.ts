import type { EnsuredProject, EnsuredUserContext } from "@/middleware/ensure-user/types";
import { StarterSkill, type Turn } from "@/types/schemas/agent";
export type AgentContext = EnsuredUserContext & {
    project: EnsuredProject;
    projectId: string;
};
export declare function runAgent({ user, request, turn, skill, previous, replyTo, signal, update, checkpoint, metrics, }: {
    user: AgentContext;
    request: Request;
    turn: Turn;
    skill?: StarterSkill;
    previous: Turn[];
    replyTo?: Turn;
    signal: AbortSignal;
    update: (flush?: boolean) => void;
    checkpoint: () => Promise<void>;
    metrics: {
        model: string;
        steps: number;
        cost: number;
    };
}): Promise<void>;
