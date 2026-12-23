import { z } from "zod";
type ResearchRow = {
    keyword: string;
    searchVolume: number | null;
    keywordDifficulty: number | null;
    cpc: number | null;
    competition: number | null;
    intent: string;
};
export declare const researchKeywordsTool: {
    name: string;
    config: {
        title: string;
        description: string;
        inputSchema: {
            readonly projectId: z.ZodString;
            readonly seeds: z.ZodArray<z.ZodObject<{
                seed: z.ZodString;
                locationCode: z.ZodOptional<z.ZodNumber>;
                languageCode: z.ZodOptional<z.ZodString>;
                locationName: z.ZodOptional<z.ZodString>;
            }, z.core.$strip>>;
            readonly resultLimit: z.ZodOptional<z.ZodUnion<readonly [z.ZodLiteral<150>, z.ZodLiteral<300>, z.ZodLiteral<500>]>>;
            readonly includeClickstreamData: z.ZodOptional<z.ZodBoolean>;
            readonly groupKeywords: z.ZodOptional<z.ZodBoolean>;
        };
        outputSchema: z.ZodObject<{
            meta: z.ZodOptional<z.ZodObject<{
                url: z.ZodOptional<z.ZodString>;
                projectId: z.ZodOptional<z.ZodString>;
                runId: z.ZodOptional<z.ZodString>;
                creditsCharged: z.ZodOptional<z.ZodNumber>;
                creditsRemaining: z.ZodOptional<z.ZodNumber>;
            }, z.core.$loose>>;
            results: z.ZodArray<z.ZodUnion<readonly [z.ZodObject<{
                seed: z.ZodString;
                ok: z.ZodLiteral<true>;
                rowCount: z.ZodNumber;
                source: z.ZodString;
                usedFallback: z.ZodBoolean;
                partial: z.ZodOptional<z.ZodBoolean>;
                rows: z.ZodArray<z.ZodObject<{}, z.core.$loose>>;
            }, z.core.$loose>, z.ZodObject<{
                seed: z.ZodString;
                ok: z.ZodLiteral<false>;
                error: z.ZodString;
            }, z.core.$loose>]>>;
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
            seeds: {
                seed: string;
                locationCode?: number | undefined;
                languageCode?: string | undefined;
                locationName?: string | undefined;
            }[];
            resultLimit?: 150 | 300 | 500 | undefined;
            includeClickstreamData?: boolean | undefined;
            groupKeywords?: boolean | undefined;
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
                readonly results: ({
                    error?: undefined;
                    seed: string;
                    ok: true;
                    locationName: string | undefined;
                    rowCount: number;
                    source: import("../../features/keywords/services/research/selection").ResearchSource;
                    usedFallback: boolean;
                    partial: boolean | undefined;
                    rows: ResearchRow[];
                } | {
                    locationName?: undefined;
                    rowCount?: undefined;
                    source?: undefined;
                    usedFallback?: undefined;
                    partial?: undefined;
                    rows?: undefined;
                    seed: string;
                    ok: false;
                    error: string;
                })[];
            } & {
                meta?: Record<string, unknown>;
            };
        }>;
        [projectAccess]: true;
    };
};
export {};
