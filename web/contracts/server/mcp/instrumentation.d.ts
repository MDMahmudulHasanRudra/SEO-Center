import type { CallToolResult, StandardSchemaWithJSON } from "@modelcontextprotocol/server";
import type { z } from "zod";
import { type McpProps, type ToolContext } from "@/server/mcp/context";
type ToolHandler<TArgs> = (args: TArgs, context: ToolContext) => CallToolResult | Promise<CallToolResult>;
/**
 * Reports calls the SDK rejects on input validation. It validates before the
 * tool handler runs and turns a failure into an isError result, so
 * instrumentMcpToolHandler never sees them, and the schema's validate is the
 * only hook on that path. It takes no request context, so auth comes from the
 * props, which is also where hosted credentials get their client id today.
 */
export declare function instrumentMcpToolInput(toolName: string, schema: StandardSchemaWithJSON, authProps: McpProps): StandardSchemaWithJSON;
/**
 * Wraps an MCP tool handler so failures reach PostHog. Unlike TanStack server
 * functions (covered by errorHandlingMiddleware), the MCP route has no error
 * middleware, so tool failures are otherwise invisible in error reporting.
 *
 * This captures two classes of failure:
 *  - Exceptions thrown by the handler (DataForSEO outages, auth failures, …),
 *    gated by shouldCaptureAppErrorCode to keep expected errors out of PostHog.
 *  - Output-schema validation failures. The SDK validates structuredContent
 *    against the output schema *after* the handler returns and converts a
 *    failure into a -32602 JSON-RPC error it never rethrows, so we re-run the
 *    same validation to surface the mismatch instead of shipping it silently.
 */
export declare function instrumentMcpToolHandler<TArgs>(toolName: string, outputSchema: z.ZodType | undefined, handler: ToolHandler<TArgs>): (args: TArgs, context: ToolContext) => Promise<CallToolResult>;
export {};
