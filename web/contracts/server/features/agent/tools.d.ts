import { type ToolSet } from "ai";
import type { ToolContext } from "@/server/mcp/context";
import { StarterSkill, type Activity } from "@/types/schemas/agent";
export type AgentTool = {
    detail?: (input: unknown) => string | undefined;
    title: string;
    changesProject?: boolean;
    run: (input: unknown, context: ToolContext, activity: Activity) => Promise<{
        text: string;
        images: {
            data: string;
            mimeType: string;
        }[];
    }>;
};
export declare function createAgentTools(projectId: string, activity: Activity[], starter?: StarterSkill): {
    tools: ToolSet;
    actions: Map<string, AgentTool>;
    workflow: string | undefined;
};
