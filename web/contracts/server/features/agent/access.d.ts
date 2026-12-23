import type { AgentContext } from "./runAgent";
export type AgentOwner = Pick<AgentContext, "userId" | "organizationId" | "projectId">;
export declare function agentEnabled({ userId, organizationId, projectId, }: AgentOwner): Promise<boolean>;
export declare function requireAgent(target: AgentOwner): Promise<void>;
