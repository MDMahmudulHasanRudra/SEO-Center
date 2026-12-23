import { z } from "zod";
declare const historyPointSchema: z.ZodObject<{
    runId: z.ZodString;
    checkedAt: z.ZodString;
    position: z.ZodNullable<z.ZodNumber>;
    checked: z.ZodBoolean;
}, z.core.$strip>;
type HistoryPoint = z.infer<typeof historyPointSchema>;
type HistoryRow = {
    trackingKeywordId: string;
    keyword: string;
    pinned: boolean;
    history: HistoryPoint[];
};
export declare const getRankHistoryTool: {
    name: string;
    config: {
        title: string;
        description: string;
        inputSchema: {
            readonly projectId: z.ZodString;
            readonly trackerId: z.ZodString;
            readonly device: z.ZodOptional<z.ZodEnum<{
                desktop: "desktop";
                mobile: "mobile";
            }>>;
            readonly runs: z.ZodOptional<z.ZodNumber>;
            readonly trackingKeywordId: z.ZodOptional<z.ZodString>;
            readonly offset: z.ZodOptional<z.ZodNumber>;
            readonly limit: z.ZodOptional<z.ZodNumber>;
        };
        outputSchema: z.ZodObject<{
            meta: z.ZodOptional<z.ZodObject<{
                url: z.ZodOptional<z.ZodString>;
                projectId: z.ZodOptional<z.ZodString>;
                runId: z.ZodOptional<z.ZodString>;
                creditsCharged: z.ZodOptional<z.ZodNumber>;
                creditsRemaining: z.ZodOptional<z.ZodNumber>;
            }, z.core.$loose>>;
            trackerId: z.ZodString;
            domain: z.ZodString;
            device: z.ZodEnum<{
                desktop: "desktop";
                mobile: "mobile";
            }>;
            runs: z.ZodArray<z.ZodObject<{
                runId: z.ZodString;
                checkedAt: z.ZodString;
            }, z.core.$loose>>;
            rows: z.ZodArray<z.ZodObject<{
                trackingKeywordId: z.ZodString;
                keyword: z.ZodString;
                pinned: z.ZodBoolean;
                history: z.ZodArray<z.ZodObject<{
                    runId: z.ZodString;
                    checkedAt: z.ZodString;
                    position: z.ZodNullable<z.ZodNumber>;
                    checked: z.ZodBoolean;
                }, z.core.$loose>>;
            }, z.core.$loose>>;
            totalCount: z.ZodNumber;
            offset: z.ZodNumber;
            limit: z.ZodNumber;
            nextOffset: z.ZodNullable<z.ZodNumber>;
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
            trackerId: string;
            device?: "desktop" | "mobile" | undefined;
            runs?: number | undefined;
            trackingKeywordId?: string | undefined;
            offset?: number | undefined;
            limit?: number | undefined;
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
                readonly trackerId: string;
                readonly domain: string;
                readonly device: "desktop" | "mobile";
                readonly runs: {
                    runId: string;
                    checkedAt: string;
                }[];
                readonly rows: HistoryRow[];
                readonly totalCount: number;
                readonly offset: number;
                readonly limit: number;
                readonly nextOffset: number | null;
            } & {
                meta?: Record<string, unknown>;
            };
        }>;
        [projectAccess]: true;
    };
};
export {};
