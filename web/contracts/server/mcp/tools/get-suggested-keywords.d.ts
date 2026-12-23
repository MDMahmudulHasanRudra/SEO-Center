import { z } from "zod";
import { KeywordSuggestionReason } from "@/shared/keyword-suggestions";
export declare const getSuggestedKeywordsTool: {
    name: string;
    config: {
        title: string;
        description: string;
        inputSchema: {
            readonly projectId: z.ZodString;
        };
        outputSchema: z.ZodObject<{
            meta: z.ZodOptional<z.ZodObject<{
                url: z.ZodOptional<z.ZodString>;
                projectId: z.ZodOptional<z.ZodString>;
                runId: z.ZodOptional<z.ZodString>;
                creditsCharged: z.ZodOptional<z.ZodNumber>;
                creditsRemaining: z.ZodOptional<z.ZodNumber>;
            }, z.core.$loose>>;
            suggestions: z.ZodArray<z.ZodObject<{
                keyword: z.ZodString;
                reason: z.ZodEnum<typeof KeywordSuggestionReason>;
            }, z.core.$loose>>;
            searchConsoleConnected: z.ZodBoolean;
        }, z.core.$loose>;
        annotations: {
            readOnlyHint: boolean;
            openWorldHint: boolean;
            destructiveHint: boolean;
        };
    };
    handler: {
        (args: {
            projectId: string;
        }, toolContext: import("@/server/mcp/context").ToolContext): Promise<{
            [x: string]: unknown;
            _meta?: {
                [x: string]: unknown;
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
            } | undefined;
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
            structuredContent?: unknown;
            isError?: boolean | undefined;
        } & {
            structuredContent: {
                readonly suggestions: {
                    reason: KeywordSuggestionReason;
                    keyword: string;
                }[];
                readonly searchConsoleConnected: boolean;
            } & {
                meta?: Record<string, unknown>;
            };
        }>;
        [projectAccess]: true;
    };
};
