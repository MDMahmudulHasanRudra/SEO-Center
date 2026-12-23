import { z } from "zod";
export declare const saveKeywordsTool: {
    name: string;
    config: {
        title: string;
        description: string;
        inputSchema: {
            readonly projectId: z.ZodString;
            readonly keywords: z.ZodArray<z.ZodString>;
            readonly metrics: z.ZodOptional<z.ZodArray<z.ZodObject<{
                keyword: z.ZodString;
                searchVolume: z.ZodOptional<z.ZodNullable<z.ZodNumber>>;
                cpc: z.ZodOptional<z.ZodNullable<z.ZodNumber>>;
                competition: z.ZodOptional<z.ZodNullable<z.ZodNumber>>;
                keywordDifficulty: z.ZodOptional<z.ZodNullable<z.ZodNumber>>;
                intent: z.ZodOptional<z.ZodNullable<z.ZodEnum<{
                    commercial: "commercial";
                    informational: "informational";
                    navigational: "navigational";
                    transactional: "transactional";
                    unknown: "unknown";
                }>>>;
                monthlySearches: z.ZodOptional<z.ZodArray<z.ZodObject<{
                    year: z.ZodNumber;
                    month: z.ZodNumber;
                    searchVolume: z.ZodNumber;
                }, z.core.$strip>>>;
            }, z.core.$strip>>>;
            readonly tags: z.ZodOptional<z.ZodArray<z.ZodString>>;
            readonly tagMode: z.ZodOptional<z.ZodEnum<{
                append: "append";
                replace: "replace";
            }>>;
            readonly locationCode: z.ZodOptional<z.ZodNumber>;
            readonly languageCode: z.ZodOptional<z.ZodString>;
        };
        outputSchema: z.ZodObject<{
            meta: z.ZodOptional<z.ZodObject<{
                url: z.ZodOptional<z.ZodString>;
                projectId: z.ZodOptional<z.ZodString>;
                runId: z.ZodOptional<z.ZodString>;
                creditsCharged: z.ZodOptional<z.ZodNumber>;
                creditsRemaining: z.ZodOptional<z.ZodNumber>;
            }, z.core.$loose>>;
            projectId: z.ZodString;
            savedCount: z.ZodNumber;
            keywords: z.ZodArray<z.ZodString>;
            tags: z.ZodArray<z.ZodString>;
            tagMode: z.ZodEnum<{
                append: "append";
                replace: "replace";
            }>;
            locationCode: z.ZodNumber;
            languageCode: z.ZodString;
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
            keywords: string[];
            metrics?: {
                keyword: string;
                searchVolume?: number | null | undefined;
                cpc?: number | null | undefined;
                competition?: number | null | undefined;
                keywordDifficulty?: number | null | undefined;
                intent?: "commercial" | "informational" | "navigational" | "transactional" | "unknown" | null | undefined;
                monthlySearches?: {
                    year: number;
                    month: number;
                    searchVolume: number;
                }[] | undefined;
            }[] | undefined;
            tags?: string[] | undefined;
            tagMode?: "append" | "replace" | undefined;
            locationCode?: number | undefined;
            languageCode?: string | undefined;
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
                readonly projectId: string;
                readonly savedCount: number;
                readonly keywords: string[];
                readonly tags: string[];
                readonly tagMode: "append" | "replace";
                readonly locationCode: number;
                readonly languageCode: string;
            } & {
                meta?: Record<string, unknown>;
            };
        }>;
        [projectAccess]: true;
    };
};
