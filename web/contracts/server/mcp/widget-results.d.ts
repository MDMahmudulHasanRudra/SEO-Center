import type { CallToolResult } from "@modelcontextprotocol/server";
import type { ToolAuthContext } from "@/server/mcp/context";
import { WidgetTool, type McpWidgetTool } from "@/shared/mcp-contracts";
type ResultAuth = Pick<ToolAuthContext, "organizationId" | "userId">;
export declare function rememberWidgetResult(tool: McpWidgetTool, args: unknown, result: CallToolResult, auth: ResultAuth): Promise<CallToolResult>;
export declare function displayWidgetResult(tool: McpWidgetTool, args: {
    projectId: string;
    resultId: string;
}, auth: ResultAuth): Promise<{
    content: ({
        type: "text";
        text: string;
        annotations?: {
            audience?: ("assistant" | "user")[] | undefined;
            priority?: number | undefined;
            lastModified?: string | undefined;
        } | undefined;
        _meta?: {
            [x: string]: unknown;
        } | undefined;
    } | {
        type: "image";
        data: string;
        mimeType: string;
        annotations?: {
            audience?: ("assistant" | "user")[] | undefined;
            priority?: number | undefined;
            lastModified?: string | undefined;
        } | undefined;
        _meta?: {
            [x: string]: unknown;
        } | undefined;
    } | {
        type: "audio";
        data: string;
        mimeType: string;
        annotations?: {
            audience?: ("assistant" | "user")[] | undefined;
            priority?: number | undefined;
            lastModified?: string | undefined;
        } | undefined;
        _meta?: {
            [x: string]: unknown;
        } | undefined;
    } | {
        uri: string;
        description?: string | undefined;
        mimeType?: string | undefined;
        size?: number | undefined;
        annotations?: {
            audience?: ("assistant" | "user")[] | undefined;
            priority?: number | undefined;
            lastModified?: string | undefined;
        } | undefined;
        _meta?: {
            [x: string]: unknown;
        } | undefined;
        icons?: {
            src: string;
            mimeType?: string | undefined;
            sizes?: string[] | undefined;
            theme?: "dark" | "light" | undefined;
        }[] | undefined;
        name: string;
        title?: string | undefined;
        type: "resource_link";
    } | {
        type: "resource";
        resource: {
            uri: string;
            mimeType?: string | undefined;
            _meta?: {
                [x: string]: unknown;
            } | undefined;
            text: string;
        } | {
            uri: string;
            mimeType?: string | undefined;
            _meta?: {
                [x: string]: unknown;
            } | undefined;
            blob: string;
        };
        annotations?: {
            audience?: ("assistant" | "user")[] | undefined;
            priority?: number | undefined;
            lastModified?: string | undefined;
        } | undefined;
        _meta?: {
            [x: string]: unknown;
        } | undefined;
    })[];
    structuredContent: {
        readonly displayed: true;
        readonly resultId: string;
    } & {
        meta?: Record<string, unknown>;
    };
    isError?: boolean | undefined;
    _meta: {
        "io.modelcontextprotocol/serverInfo"?: {
            version: string;
            websiteUrl?: string | undefined;
            description?: string | undefined;
            icons?: {
                src: string;
                mimeType?: string | undefined;
                sizes?: string[] | undefined;
                theme?: "dark" | "light" | undefined;
            }[] | undefined;
            name: string;
            title?: string | undefined;
        } | undefined;
        openSeoWidget: {
            context: {
                tool: WidgetTool;
                arguments: Record<string, unknown>;
            };
            data: Record<string, unknown>;
            text: string;
        };
    };
}>;
export {};
