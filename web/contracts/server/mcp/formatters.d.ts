import type { CallToolResult } from "@modelcontextprotocol/server";
export declare const MCP_TEXT_CHAR_BUDGET = 40000;
type McpResponseMeta = {
    url?: string;
    projectId?: string;
    runId?: string;
    creditsCharged?: number;
    creditsRemaining?: number;
};
type McpImageBlock = {
    data: string;
    mimeType: string;
};
export declare function mcpResponse<const T extends Record<string, unknown>>(opts: {
    text: string;
    images?: McpImageBlock[];
    meta?: McpResponseMeta;
    structuredContent: T;
}): CallToolResult & {
    structuredContent: T & {
        meta?: Record<string, unknown>;
    };
};
/**
 * A short preview of a long text field for a list response. mcpResponse puts
 * `text` AND `structuredContent` on the wire and clients count both, so a list
 * page carries every preview twice — full summaries or instructions at their
 * caps would be tens of KB on the one call every agent is told to make first.
 * The single-item read is where the whole field is returned.
 */
export declare const truncatePreview: (value: string, max?: number) => string;
export {};
