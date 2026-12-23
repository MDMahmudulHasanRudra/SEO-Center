import type { AgentContext } from "./runAgent";
export declare function suggestQuestion(user: AgentContext, parentId: string | null): Promise<string | null>;
