import { z } from "zod";
export declare const getRankTrackerTool: {
    name: string;
    config: {
        title: string;
        description: string;
        inputSchema: {
            readonly projectId: z.ZodString;
            readonly trackerId: z.ZodOptional<z.ZodString>;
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
            configs: z.ZodOptional<z.ZodArray<z.ZodObject<{}, z.core.$loose>>>;
            config: z.ZodOptional<z.ZodObject<{}, z.core.$loose>>;
            results: z.ZodOptional<z.ZodObject<{
                rows: z.ZodArray<z.ZodObject<{}, z.core.$loose>>;
                totalCount: z.ZodNumber;
                offset: z.ZodNumber;
                limit: z.ZodNumber;
                nextOffset: z.ZodNullable<z.ZodNumber>;
                run: z.ZodNullable<z.ZodObject<{
                    id: z.ZodString;
                    lastCheckedAt: z.ZodNullable<z.ZodString>;
                    completedAt: z.ZodNullable<z.ZodString>;
                    status: z.ZodEnum<{
                        completed: "completed";
                        failed: "failed";
                        pending: "pending";
                        running: "running";
                    }>;
                    errorMessage: z.ZodNullable<z.ZodString>;
                }, z.core.$loose>>;
            }, z.core.$loose>>;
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
            trackerId?: string | undefined;
            offset?: number | undefined;
            limit?: number | undefined;
        }, toolContext: import("@/server/mcp/context").ToolContext): Promise<({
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
                readonly configs: {
                    id: string;
                    projectId: string;
                    domain: string;
                    locationCode: number;
                    languageCode: string;
                    devices: "both" | "desktop" | "mobile";
                    scheduleInterval: "daily" | "manual" | "monthly" | "weekly";
                    locationName: string | null;
                    isActive: boolean;
                    lastCheckedAt: string | null;
                    nextCheckAt: string | null;
                    lastSkipReason: string | null;
                    createdAt: string;
                    serpDepth: number;
                    scheduledCheckQueued: boolean;
                }[];
            } & {
                meta?: Record<string, unknown>;
            };
        }) | ({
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
                readonly config: {
                    id: string;
                    projectId: string;
                    domain: string;
                    locationCode: number;
                    languageCode: string;
                    devices: "both" | "desktop" | "mobile";
                    scheduleInterval: "daily" | "manual" | "monthly" | "weekly";
                    locationName: string | null;
                    isActive: boolean;
                    lastCheckedAt: string | null;
                    nextCheckAt: string | null;
                    lastSkipReason: string | null;
                    createdAt: string;
                    serpDepth: number;
                    scheduledCheckQueued: boolean;
                };
                readonly results: {
                    readonly run: {
                        id: string;
                        lastCheckedAt: string | null;
                        completedAt: string | null;
                        status: "pending" | "running" | "completed" | "failed";
                        errorMessage: string | null;
                    } | null;
                    readonly rows: {
                        trackingKeywordId: string;
                        keyword: string;
                        matchCase: boolean;
                        pinned: boolean;
                        searchVolume: number | null;
                        keywordDifficulty: number | null;
                        cpc: number | null;
                        desktop: import("@/types/schemas/rank-tracking").RankTrackingDeviceResult;
                        mobile: import("@/types/schemas/rank-tracking").RankTrackingDeviceResult;
                        googleSerpUrl: string;
                    }[];
                    readonly totalCount: number;
                    readonly offset: number;
                    readonly limit: number;
                    readonly nextOffset: number | null;
                };
            } & {
                meta?: Record<string, unknown>;
            };
        })>;
        [projectAccess]: true;
    };
};
