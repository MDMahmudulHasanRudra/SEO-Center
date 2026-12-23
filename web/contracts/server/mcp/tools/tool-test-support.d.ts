import type { ToolAuthContext, ToolContext } from "@/server/mcp/context";
export declare function makeToolContext(overrides?: Partial<ToolAuthContext>): ToolContext;
export declare function textContent(result: {
    content?: Array<{
        type: string;
        text?: string;
    }>;
}): string;
