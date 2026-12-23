import { z } from "zod";
import { DistanceUnit } from "@/shared/distance-unit";
export declare const getBusinessProfileTool: {
    name: string;
    config: {
        title: string;
        description: string;
        inputSchema: {
            readonly businessName: z.ZodOptional<z.ZodString>;
            readonly cid: z.ZodOptional<z.ZodString>;
            readonly placeId: z.ZodOptional<z.ZodString>;
            readonly near: z.ZodOptional<z.ZodObject<{
                latitude: z.ZodNumber;
                longitude: z.ZodNumber;
                radiusKm: z.ZodOptional<z.ZodNumber>;
            }, z.core.$strip>>;
            readonly locationCode: z.ZodOptional<z.ZodNumber>;
            readonly languageCode: z.ZodOptional<z.ZodString>;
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
            profile: z.ZodNullable<z.ZodObject<{}, z.core.$loose>>;
        }, z.core.$loose>;
        annotations: {
            readOnlyHint: boolean;
            openWorldHint: boolean;
            destructiveHint: boolean;
        };
    };
    handler: {
        (args: {
            businessName?: string | undefined;
            cid?: string | undefined;
            placeId?: string | undefined;
            near?: {
                latitude: number;
                longitude: number;
                radiusKm?: number | undefined;
            } | undefined;
            locationCode?: number | undefined;
            languageCode?: string | undefined;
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
                readonly profile: Record<string, unknown> | null;
            } & {
                meta?: Record<string, unknown>;
            };
        }>;
        [projectAccess]: true;
    };
};
export declare const getBusinessReviewsTool: {
    name: string;
    config: {
        title: string;
        description: string;
        inputSchema: {
            readonly businessName: z.ZodOptional<z.ZodString>;
            readonly cid: z.ZodOptional<z.ZodString>;
            readonly placeId: z.ZodOptional<z.ZodString>;
            readonly near: z.ZodOptional<z.ZodObject<{
                latitude: z.ZodNumber;
                longitude: z.ZodNumber;
                radiusKm: z.ZodOptional<z.ZodNumber>;
            }, z.core.$strip>>;
            readonly locationCode: z.ZodOptional<z.ZodNumber>;
            readonly languageCode: z.ZodOptional<z.ZodString>;
            readonly projectId: z.ZodString;
            readonly depth: z.ZodOptional<z.ZodNumber>;
            readonly sortBy: z.ZodOptional<z.ZodEnum<{
                highest_rating: "highest_rating";
                lowest_rating: "lowest_rating";
                newest: "newest";
                relevant: "relevant";
            }>>;
            readonly includeOtherSources: z.ZodOptional<z.ZodBoolean>;
            readonly taskId: z.ZodOptional<z.ZodString>;
        };
        outputSchema: z.ZodObject<{
            meta: z.ZodOptional<z.ZodObject<{
                url: z.ZodOptional<z.ZodString>;
                projectId: z.ZodOptional<z.ZodString>;
                runId: z.ZodOptional<z.ZodString>;
                creditsCharged: z.ZodOptional<z.ZodNumber>;
                creditsRemaining: z.ZodOptional<z.ZodNumber>;
            }, z.core.$loose>>;
            status: z.ZodEnum<{
                completed: "completed";
                processing: "processing";
            }>;
            taskId: z.ZodString;
            reviews: z.ZodOptional<z.ZodArray<z.ZodObject<{}, z.core.$loose>>>;
            totals: z.ZodOptional<z.ZodNullable<z.ZodObject<{}, z.core.$loose>>>;
        }, z.core.$loose>;
        annotations: {
            readOnlyHint: boolean;
            openWorldHint: boolean;
            destructiveHint: boolean;
        };
    };
    handler: {
        (args: {
            businessName?: string | undefined;
            cid?: string | undefined;
            placeId?: string | undefined;
            near?: {
                latitude: number;
                longitude: number;
                radiusKm?: number | undefined;
            } | undefined;
            locationCode?: number | undefined;
            languageCode?: string | undefined;
            projectId: string;
            depth?: number | undefined;
            sortBy?: "highest_rating" | "lowest_rating" | "newest" | "relevant" | undefined;
            includeOtherSources?: boolean | undefined;
            taskId?: string | undefined;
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
                readonly status: "processing";
                readonly taskId: string;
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
                readonly status: "completed";
                readonly taskId: string;
                readonly reviews: Record<string, unknown>[];
                readonly totals: {
                    title: {} | null;
                    reviews_count: {} | null;
                    rating: {} | null;
                    cid: {} | null;
                    place_id: {} | null;
                } | null;
            } & {
                meta?: Record<string, unknown>;
            };
        })>;
        [projectAccess]: true;
    };
};
export declare const getBusinessUpdatesTool: {
    name: string;
    config: {
        title: string;
        description: string;
        inputSchema: {
            readonly businessName: z.ZodOptional<z.ZodString>;
            readonly cid: z.ZodOptional<z.ZodString>;
            readonly placeId: z.ZodOptional<z.ZodString>;
            readonly near: z.ZodOptional<z.ZodObject<{
                latitude: z.ZodNumber;
                longitude: z.ZodNumber;
                radiusKm: z.ZodOptional<z.ZodNumber>;
            }, z.core.$strip>>;
            readonly locationCode: z.ZodOptional<z.ZodNumber>;
            readonly languageCode: z.ZodOptional<z.ZodString>;
            readonly projectId: z.ZodString;
            readonly depth: z.ZodOptional<z.ZodNumber>;
            readonly taskId: z.ZodOptional<z.ZodString>;
        };
        outputSchema: z.ZodObject<{
            meta: z.ZodOptional<z.ZodObject<{
                url: z.ZodOptional<z.ZodString>;
                projectId: z.ZodOptional<z.ZodString>;
                runId: z.ZodOptional<z.ZodString>;
                creditsCharged: z.ZodOptional<z.ZodNumber>;
                creditsRemaining: z.ZodOptional<z.ZodNumber>;
            }, z.core.$loose>>;
            status: z.ZodEnum<{
                completed: "completed";
                processing: "processing";
            }>;
            taskId: z.ZodString;
            updates: z.ZodOptional<z.ZodArray<z.ZodObject<{}, z.core.$loose>>>;
        }, z.core.$loose>;
        annotations: {
            readOnlyHint: boolean;
            openWorldHint: boolean;
            destructiveHint: boolean;
        };
    };
    handler: {
        (args: {
            businessName?: string | undefined;
            cid?: string | undefined;
            placeId?: string | undefined;
            near?: {
                latitude: number;
                longitude: number;
                radiusKm?: number | undefined;
            } | undefined;
            locationCode?: number | undefined;
            languageCode?: string | undefined;
            projectId: string;
            depth?: number | undefined;
            taskId?: string | undefined;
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
                readonly status: "processing";
                readonly taskId: string;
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
                readonly status: "completed";
                readonly taskId: string;
                readonly updates: Record<string, unknown>[];
            } & {
                meta?: Record<string, unknown>;
            };
        })>;
        [projectAccess]: true;
    };
};
export declare const listBusinessCategoriesTool: {
    name: string;
    config: {
        title: string;
        description: string;
        inputSchema: {
            readonly projectId: z.ZodString;
            readonly query: z.ZodOptional<z.ZodString>;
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
            categories: z.ZodArray<z.ZodObject<{
                category: z.ZodString;
                businessCount: z.ZodNullable<z.ZodNumber>;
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
            query?: string | undefined;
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
                readonly categories: {
                    category: string;
                    businessCount: number | null;
                }[];
            } & {
                meta?: Record<string, unknown>;
            };
        }>;
        [projectAccess]: true;
    };
};
type GridPoint = {
    row: number;
    col: number;
    latitude: number;
    longitude: number;
};
type GridPointResult = GridPoint & {
    rank: number | null;
    resultsCount?: number;
    topResult?: {
        title: string | null;
        cid: string | null;
    } | null;
    error?: boolean;
};
export declare const getLocalRankGridTool: {
    name: string;
    config: {
        title: string;
        description: string;
        inputSchema: {
            readonly projectId: z.ZodString;
            readonly keyword: z.ZodString;
            readonly target: z.ZodObject<{
                cid: z.ZodOptional<z.ZodString>;
                placeId: z.ZodOptional<z.ZodString>;
                name: z.ZodOptional<z.ZodString>;
            }, z.core.$strip>;
            readonly center: z.ZodObject<{
                latitude: z.ZodNumber;
                longitude: z.ZodNumber;
            }, z.core.$strip>;
            readonly gridSize: z.ZodOptional<z.ZodUnion<readonly [z.ZodLiteral<3>, z.ZodLiteral<5>]>>;
            readonly spacingKm: z.ZodOptional<z.ZodNumber>;
            readonly device: z.ZodOptional<z.ZodEnum<{
                desktop: "desktop";
                mobile: "mobile";
            }>>;
            readonly zoom: z.ZodOptional<z.ZodNumber>;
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
            status: z.ZodEnum<{
                completed: "completed";
                processing: "processing";
            }>;
            distanceUnit: z.ZodOptional<z.ZodEnum<typeof DistanceUnit>>;
            pointsReady: z.ZodOptional<z.ZodNumber>;
            pointsTotal: z.ZodOptional<z.ZodNumber>;
            retryAfterSeconds: z.ZodOptional<z.ZodNumber>;
            grid: z.ZodOptional<z.ZodArray<z.ZodObject<{
                row: z.ZodNumber;
                col: z.ZodNumber;
                latitude: z.ZodNumber;
                longitude: z.ZodNumber;
                rank: z.ZodNullable<z.ZodNumber>;
                resultsCount: z.ZodOptional<z.ZodNumber>;
                topResult: z.ZodOptional<z.ZodNullable<z.ZodObject<{
                    title: z.ZodNullable<z.ZodString>;
                    cid: z.ZodNullable<z.ZodString>;
                }, z.core.$loose>>>;
                error: z.ZodOptional<z.ZodBoolean>;
            }, z.core.$loose>>>;
            summary: z.ZodOptional<z.ZodObject<{
                pointsSearched: z.ZodNumber;
                pointsFound: z.ZodNumber;
                averageRank: z.ZodNullable<z.ZodNumber>;
                top3Count: z.ZodNumber;
                top10Count: z.ZodNumber;
            }, z.core.$loose>>;
            matchedBusiness: z.ZodOptional<z.ZodNullable<z.ZodObject<{
                title: z.ZodNullable<z.ZodString>;
                cid: z.ZodNullable<z.ZodString>;
                placeId: z.ZodNullable<z.ZodString>;
            }, z.core.$loose>>>;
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
            keyword: string;
            target: {
                cid?: string | undefined;
                placeId?: string | undefined;
                name?: string | undefined;
            };
            center: {
                latitude: number;
                longitude: number;
            };
            gridSize?: 3 | 5 | undefined;
            spacingKm?: number | undefined;
            device?: "desktop" | "mobile" | undefined;
            zoom?: number | undefined;
            languageCode?: string | undefined;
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
                readonly status: "processing";
                readonly pointsReady: number;
                readonly pointsTotal: number;
                readonly retryAfterSeconds: 60;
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
                readonly status: "completed";
                readonly distanceUnit: DistanceUnit;
                readonly grid: GridPointResult[];
                readonly summary: {
                    pointsSearched: number;
                    pointsFound: number;
                    averageRank: number | null;
                    top3Count: number;
                    top10Count: number;
                };
                readonly matchedBusiness: null;
            } & {
                meta?: Record<string, unknown>;
            };
        })>;
        [projectAccess]: true;
    };
};
export {};
