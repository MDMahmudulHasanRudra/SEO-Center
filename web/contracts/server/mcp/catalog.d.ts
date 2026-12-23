import type { CallToolResult, ToolAnnotations } from "@modelcontextprotocol/server";
import type { z } from "zod";
import type { ToolContext } from "@/server/mcp/context";
import type { ProjectAuthorized } from "@/server/mcp/project-auth";
export type ToolSchema = z.ZodObject | z.ZodRawShape;
export type ToolArgs<Input extends ToolSchema> = Input extends z.ZodType ? z.infer<Input> : Input extends z.ZodRawShape ? z.infer<z.ZodObject<Input>> : never;
type ToolResult<Output extends ToolSchema> = CallToolResult & {
    structuredContent: ToolArgs<Output>;
};
type ToolHandler<Args, Result> = ((args: Args, context: ToolContext) => Result | Promise<Result>) & (Required<Args> extends {
    projectId: unknown;
} ? ProjectAuthorized : unknown);
export type OpenSeoToolDefinition<Input extends ToolSchema, Output extends ToolSchema> = {
    name: string;
    config: {
        title?: string;
        description: string;
        inputSchema: Input;
        outputSchema: Output;
        annotations?: ToolAnnotations;
        _meta?: Record<string, unknown>;
    };
    handler: ToolHandler<ToolArgs<Input>, ToolResult<Output>>;
};
export declare function registerOpenSeoTools(register: <Input extends ToolSchema, Output extends ToolSchema>(tool: OpenSeoToolDefinition<Input, Output>) => void, { aliases }?: {
    aliases?: boolean | undefined;
}): void;
export {};
