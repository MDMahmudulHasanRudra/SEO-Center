import { z } from "zod";
import { LocalPointStatus, LocalScanStatus } from "@/shared/local-seo";
export declare const getLocalRankTrackerTool: {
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
            trackers: z.ZodOptional<z.ZodArray<z.ZodObject<{}, z.core.$loose>>>;
            tracker: z.ZodOptional<z.ZodObject<{}, z.core.$loose>>;
            results: z.ZodOptional<z.ZodObject<{
                rows: z.ZodArray<z.ZodObject<{
                    keywordId: z.ZodString;
                    keyword: z.ZodString;
                    latest: z.ZodNullable<z.ZodObject<{
                        checkId: z.ZodString;
                        checkedAt: z.ZodString;
                        status: z.ZodEnum<typeof LocalScanStatus>;
                        averageRank: z.ZodNullable<z.ZodNumber>;
                        top3Percent: z.ZodNullable<z.ZodNumber>;
                        points: z.ZodArray<z.ZodObject<{
                            row: z.ZodNumber;
                            col: z.ZodNumber;
                            latitude: z.ZodNumber;
                            longitude: z.ZodNumber;
                            status: z.ZodEnum<typeof LocalPointStatus>;
                            rank: z.ZodNullable<z.ZodNumber>;
                        }, z.core.$loose>>;
                    }, z.core.$loose>>;
                    previous: z.ZodNullable<z.ZodObject<{
                        checkId: z.ZodString;
                        checkedAt: z.ZodString;
                        status: z.ZodEnum<typeof LocalScanStatus>;
                        averageRank: z.ZodNullable<z.ZodNumber>;
                        top3Percent: z.ZodNullable<z.ZodNumber>;
                        points: z.ZodArray<z.ZodObject<{
                            row: z.ZodNumber;
                            col: z.ZodNumber;
                            latitude: z.ZodNumber;
                            longitude: z.ZodNumber;
                            status: z.ZodEnum<typeof LocalPointStatus>;
                            rank: z.ZodNullable<z.ZodNumber>;
                        }, z.core.$loose>>;
                    }, z.core.$loose>>;
                }, z.core.$loose>>;
                totalCount: z.ZodNumber;
                offset: z.ZodNumber;
                limit: z.ZodNumber;
                nextOffset: z.ZodNullable<z.ZodNumber>;
                checkRunning: z.ZodBoolean;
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
                readonly trackers: {
                    id: string;
                    projectId: string;
                    title: string;
                    address: string | null;
                    cid: string | null;
                    placeId: string | null;
                    latitude: number;
                    longitude: number;
                    gridSize: number;
                    spacingKm: number;
                    languageCode: string;
                    scheduleInterval: "daily" | "manual" | "monthly" | "weekly";
                    nextCheckAt: string | null;
                    lastSkipReason: string | null;
                    createdAt: string;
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
                readonly tracker: {
                    id: string;
                    projectId: string;
                    title: string;
                    address: string | null;
                    cid: string | null;
                    placeId: string | null;
                    latitude: number;
                    longitude: number;
                    gridSize: number;
                    spacingKm: number;
                    languageCode: string;
                    scheduleInterval: "daily" | "manual" | "monthly" | "weekly";
                    nextCheckAt: string | null;
                    lastSkipReason: string | null;
                    createdAt: string;
                };
                readonly results: {
                    readonly rows: {
                        keywordId: string;
                        keyword: string;
                        latest: {
                            checkId: string;
                            checkedAt: string;
                            status: LocalScanStatus;
                            averageRank: number | null;
                            top3Percent: number | null;
                            points: {
                                [x: string]: unknown;
                                row: number;
                                col: number;
                                latitude: number;
                                longitude: number;
                                status: LocalPointStatus;
                                rank: number | null;
                            }[];
                        } | null;
                        previous: {
                            checkId: string;
                            checkedAt: string;
                            status: LocalScanStatus;
                            averageRank: number | null;
                            top3Percent: number | null;
                            points: {
                                [x: string]: unknown;
                                row: number;
                                col: number;
                                latitude: number;
                                longitude: number;
                                status: LocalPointStatus;
                                rank: number | null;
                            }[];
                        } | null;
                    }[];
                    readonly totalCount: number;
                    readonly offset: number;
                    readonly limit: number;
                    readonly nextOffset: number | null;
                    readonly checkRunning: boolean;
                };
            } & {
                meta?: Record<string, unknown>;
            };
        })>;
        [projectAccess]: true;
    };
};
