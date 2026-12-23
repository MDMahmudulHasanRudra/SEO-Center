import { z } from "zod";
import { BusinessValueMetric } from "@/server/features/analytics/analyticsProviderAdapters";
import { AnalyticsProvider } from "@/shared/analytics";
export declare const getAnalyticsOrganicOverviewTool: {
    name: string;
    config: {
        title: string;
        description: string;
        inputSchema: z.ZodObject<{
            projectId: z.ZodString;
            startDate: z.ZodOptional<z.ZodString>;
            endDate: z.ZodOptional<z.ZodString>;
            trend: z.ZodDefault<z.ZodOptional<z.ZodEnum<{
                daily: "daily";
                weekly: "weekly";
            }>>>;
        }, z.core.$strict>;
        outputSchema: z.ZodObject<{
            status: z.ZodEnum<{
                error: "error";
                ok: "ok";
            }>;
            error: z.ZodOptional<z.ZodObject<{
                code: z.ZodString;
                message: z.ZodString;
                retryAfterSeconds: z.ZodOptional<z.ZodNullable<z.ZodNumber>>;
                actionUrl: z.ZodOptional<z.ZodString>;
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
            startDate?: string | undefined;
            endDate?: string | undefined;
            trend: "daily" | "weekly";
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
                [x: string]: unknown;
                status: "error" | "ok";
                error?: {
                    [x: string]: unknown;
                    code: string;
                    message: string;
                    retryAfterSeconds?: number | null | undefined;
                    actionUrl?: string | undefined;
                } | undefined;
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
                readonly status: "error";
                readonly error: {
                    readonly code: string;
                    readonly message: string;
                    readonly retryAfterSeconds: number | null | undefined;
                    readonly actionUrl: string | undefined;
                };
            } & {
                meta?: Record<string, unknown>;
            };
        })>;
        [projectAccess]: true;
    };
};
export declare const getAnalyticsOrganicLandingPagesTool: {
    name: string;
    config: {
        title: string;
        description: string;
        inputSchema: z.ZodObject<{
            projectId: z.ZodString;
            startDate: z.ZodOptional<z.ZodString>;
            endDate: z.ZodOptional<z.ZodString>;
            limit: z.ZodDefault<z.ZodOptional<z.ZodNumber>>;
            offset: z.ZodDefault<z.ZodOptional<z.ZodNumber>>;
        }, z.core.$strict>;
        outputSchema: z.ZodObject<{
            status: z.ZodEnum<{
                error: "error";
                ok: "ok";
            }>;
            error: z.ZodOptional<z.ZodObject<{
                code: z.ZodString;
                message: z.ZodString;
                retryAfterSeconds: z.ZodOptional<z.ZodNullable<z.ZodNumber>>;
                actionUrl: z.ZodOptional<z.ZodString>;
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
            startDate?: string | undefined;
            endDate?: string | undefined;
            limit: number;
            offset: number;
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
                [x: string]: unknown;
                status: "error" | "ok";
                error?: {
                    [x: string]: unknown;
                    code: string;
                    message: string;
                    retryAfterSeconds?: number | null | undefined;
                    actionUrl?: string | undefined;
                } | undefined;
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
                readonly status: "error";
                readonly error: {
                    readonly code: string;
                    readonly message: string;
                    readonly retryAfterSeconds: number | null | undefined;
                    readonly actionUrl: string | undefined;
                };
            } & {
                meta?: Record<string, unknown>;
            };
        })>;
        [projectAccess]: true;
    };
};
export declare const getAnalyticsTrafficAcquisitionTool: {
    name: string;
    config: {
        title: string;
        description: string;
        inputSchema: z.ZodObject<{
            projectId: z.ZodString;
            startDate: z.ZodOptional<z.ZodString>;
            endDate: z.ZodOptional<z.ZodString>;
            limit: z.ZodDefault<z.ZodOptional<z.ZodNumber>>;
            offset: z.ZodDefault<z.ZodOptional<z.ZodNumber>>;
            breakdown: z.ZodDefault<z.ZodOptional<z.ZodEnum<{
                campaign: "campaign";
                channel_group: "channel_group";
                source_medium: "source_medium";
            }>>>;
            comparePreviousPeriod: z.ZodDefault<z.ZodOptional<z.ZodBoolean>>;
        }, z.core.$strict>;
        outputSchema: z.ZodObject<{
            status: z.ZodEnum<{
                error: "error";
                ok: "ok";
            }>;
            error: z.ZodOptional<z.ZodObject<{
                code: z.ZodString;
                message: z.ZodString;
                retryAfterSeconds: z.ZodOptional<z.ZodNullable<z.ZodNumber>>;
                actionUrl: z.ZodOptional<z.ZodString>;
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
            startDate?: string | undefined;
            endDate?: string | undefined;
            limit: number;
            offset: number;
            breakdown: "campaign" | "channel_group" | "source_medium";
            comparePreviousPeriod: boolean;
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
                [x: string]: unknown;
                status: "error" | "ok";
                error?: {
                    [x: string]: unknown;
                    code: string;
                    message: string;
                    retryAfterSeconds?: number | null | undefined;
                    actionUrl?: string | undefined;
                } | undefined;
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
                readonly status: "error";
                readonly error: {
                    readonly code: string;
                    readonly message: string;
                    readonly retryAfterSeconds: number | null | undefined;
                    readonly actionUrl: string | undefined;
                };
            } & {
                meta?: Record<string, unknown>;
            };
        })>;
        [projectAccess]: true;
    };
};
export declare const getAnalyticsConversionsTool: {
    name: string;
    config: {
        title: string;
        description: string;
        inputSchema: z.ZodObject<{
            projectId: z.ZodString;
            startDate: z.ZodOptional<z.ZodString>;
            endDate: z.ZodOptional<z.ZodString>;
            limit: z.ZodDefault<z.ZodOptional<z.ZodNumber>>;
            offset: z.ZodDefault<z.ZodOptional<z.ZodNumber>>;
            breakdown: z.ZodDefault<z.ZodOptional<z.ZodEnum<{
                event: "event";
                event_and_landing_page: "event_and_landing_page";
            }>>>;
            channel: z.ZodDefault<z.ZodOptional<z.ZodEnum<{
                all: "all";
                organic_search: "organic_search";
            }>>>;
            comparePreviousPeriod: z.ZodDefault<z.ZodOptional<z.ZodBoolean>>;
        }, z.core.$strict>;
        outputSchema: z.ZodObject<{
            status: z.ZodEnum<{
                error: "error";
                ok: "ok";
            }>;
            error: z.ZodOptional<z.ZodObject<{
                code: z.ZodString;
                message: z.ZodString;
                retryAfterSeconds: z.ZodOptional<z.ZodNullable<z.ZodNumber>>;
                actionUrl: z.ZodOptional<z.ZodString>;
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
            startDate?: string | undefined;
            endDate?: string | undefined;
            limit: number;
            offset: number;
            breakdown: "event" | "event_and_landing_page";
            channel: "all" | "organic_search";
            comparePreviousPeriod: boolean;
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
                [x: string]: unknown;
                status: "error" | "ok";
                error?: {
                    [x: string]: unknown;
                    code: string;
                    message: string;
                    retryAfterSeconds?: number | null | undefined;
                    actionUrl?: string | undefined;
                } | undefined;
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
                readonly status: "error";
                readonly error: {
                    readonly code: string;
                    readonly message: string;
                    readonly retryAfterSeconds: number | null | undefined;
                    readonly actionUrl: string | undefined;
                };
            } & {
                meta?: Record<string, unknown>;
            };
        })>;
        [projectAccess]: true;
    };
};
/**
 * A provider-neutral tool under the name it had when it read Google Analytics
 * only, so agents and saved prompts that still call that name keep working.
 * Input, output and behavior are the renamed tool's.
 */
export declare function underOldName<T extends {
    name: string;
    config: {
        title: string;
    };
}>(tool: T, oldName: string): T;
export declare const getGoogleAnalyticsPagePerformanceTool: {
    name: string;
    config: {
        title: string;
        description: string;
        inputSchema: z.ZodObject<{
            projectId: z.ZodString;
            startDate: z.ZodOptional<z.ZodString>;
            endDate: z.ZodOptional<z.ZodString>;
            limit: z.ZodDefault<z.ZodOptional<z.ZodNumber>>;
            offset: z.ZodDefault<z.ZodOptional<z.ZodNumber>>;
            includeDate: z.ZodDefault<z.ZodOptional<z.ZodBoolean>>;
            channel: z.ZodDefault<z.ZodOptional<z.ZodEnum<{
                all: "all";
                organic_search: "organic_search";
            }>>>;
        }, z.core.$strict>;
        outputSchema: z.ZodObject<{
            status: z.ZodEnum<{
                error: "error";
                ok: "ok";
            }>;
            error: z.ZodOptional<z.ZodObject<{
                code: z.ZodString;
                message: z.ZodString;
                retryAfterSeconds: z.ZodOptional<z.ZodNullable<z.ZodNumber>>;
                actionUrl: z.ZodOptional<z.ZodString>;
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
            startDate?: string | undefined;
            endDate?: string | undefined;
            limit: number;
            offset: number;
            includeDate: boolean;
            channel: "all" | "organic_search";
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
                readonly status: "error";
                readonly error: {
                    readonly code: string;
                    readonly message: string;
                    readonly retryAfterSeconds: number | null | undefined;
                    readonly actionUrl: string | undefined;
                };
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
            structuredContent: ({
                diagnostics: Record<string, unknown>[];
                diagnosticCoverage: {
                    complete: boolean;
                    limitedData: boolean;
                    fetchedRowCount: number;
                    totalRowCount: number;
                };
                status: "ok";
                source: {
                    provider: string;
                    propertyId: string;
                    propertyDisplayName: string;
                };
                request: {
                    reportKind: import("@/server/features/ga4/services/Ga4ReportDefinitions").Ga4ReportKind;
                    breakdown: string;
                    dimensions: string[];
                    metrics: ("activeUsers" | "engagedSessions" | "engagementRate" | "eventCount" | "itemRevenue" | "itemsAddedToCart" | "itemsPurchased" | "itemsViewed" | "keyEvents" | "purchaseRevenue" | "screenPageViews" | "sessionKeyEventRate" | "sessions" | "totalUsers" | "transactions" | "userEngagementDuration")[];
                    flags: {
                        includeDate: boolean;
                        onlyWithTransactions: boolean;
                    };
                    requestedDateRange: {
                        startDate: string;
                        endDate: string;
                    } | null;
                    resolvedDateRange: {
                        startDate: string;
                        endDate: string;
                    };
                    propertyTimeZone: string;
                    currencyCode: string;
                    channel: import("@/server/features/ga4/services/Ga4ReportDefinitions").Ga4Channel;
                    limit: number;
                    offset: number;
                };
                rowCount: number;
                totalRowCount: number;
                rows: Record<string, string | number | null>[];
                pageInfo: {
                    offset: number;
                    limit: number;
                    hasMore: boolean;
                    nextOffset: number | null;
                };
                reportMetadata: import("../../features/ga4/services/Ga4ReportNormalization").Ga4ReportMetadata;
                quota: import("../../features/ga4/services/Ga4ReportNormalization").Ga4Quota | null;
                warnings: string[];
                comparison: {
                    previousDateRange: {
                        startDate: string;
                        endDate: string;
                    };
                    dimensions: string[];
                    metrics: string[];
                    rows: {
                        dimensions: {
                            [k: string]: string | number | null;
                        };
                        metrics: {
                            [k: string]: {
                                current: number | null;
                                previous: number | null;
                                absoluteChange: number | null;
                                percentChange: number | null;
                            };
                        };
                    }[];
                    coverage: {
                        complete: boolean;
                        current: {
                            fetchedRowCount: number;
                            totalRowCount: number;
                        };
                        previous: {
                            fetchedRowCount: number;
                            totalRowCount: number;
                        };
                    };
                    reportMetadata: {
                        hasLimitedData: boolean;
                        current: import("../../features/ga4/services/Ga4ReportNormalization").Ga4ReportMetadata;
                        previous: import("../../features/ga4/services/Ga4ReportNormalization").Ga4ReportMetadata;
                    };
                    quota: import("../../features/ga4/services/Ga4ReportNormalization").Ga4Quota | null;
                } | undefined;
            } | {
                diagnostics: {
                    code: string;
                    severity: string;
                    message: string | null;
                    evidence: {
                        [k: string]: number;
                    };
                    threshold: {
                        matchingActivity: number;
                    };
                }[];
                ecommerceActivity: {
                    status: "detected" | "none" | "unknown";
                    dateRange: {
                        startDate: string;
                        endDate: string;
                    };
                    channel: import("@/server/features/ga4/services/Ga4ReportDefinitions").Ga4Channel;
                    breakdown: "item" | "landing_page";
                    evidence: {
                        [k: string]: number;
                    };
                    reason: string | null;
                };
                siteSearchActivity?: undefined;
                status: "ok";
                source: {
                    provider: string;
                    propertyId: string;
                    propertyDisplayName: string;
                };
                request: {
                    reportKind: import("@/server/features/ga4/services/Ga4ReportDefinitions").Ga4ReportKind;
                    breakdown: string;
                    dimensions: string[];
                    metrics: ("activeUsers" | "engagedSessions" | "engagementRate" | "eventCount" | "itemRevenue" | "itemsAddedToCart" | "itemsPurchased" | "itemsViewed" | "keyEvents" | "purchaseRevenue" | "screenPageViews" | "sessionKeyEventRate" | "sessions" | "totalUsers" | "transactions" | "userEngagementDuration")[];
                    flags: {
                        includeDate: boolean;
                        onlyWithTransactions: boolean;
                    };
                    requestedDateRange: {
                        startDate: string;
                        endDate: string;
                    } | null;
                    resolvedDateRange: {
                        startDate: string;
                        endDate: string;
                    };
                    propertyTimeZone: string;
                    currencyCode: string;
                    channel: import("@/server/features/ga4/services/Ga4ReportDefinitions").Ga4Channel;
                    limit: number;
                    offset: number;
                };
                rowCount: number;
                totalRowCount: number;
                rows: Record<string, string | number | null>[];
                pageInfo: {
                    offset: number;
                    limit: number;
                    hasMore: boolean;
                    nextOffset: number | null;
                };
                reportMetadata: import("../../features/ga4/services/Ga4ReportNormalization").Ga4ReportMetadata;
                quota: import("../../features/ga4/services/Ga4ReportNormalization").Ga4Quota | null;
                warnings: string[];
                comparison: {
                    previousDateRange: {
                        startDate: string;
                        endDate: string;
                    };
                    dimensions: string[];
                    metrics: string[];
                    rows: {
                        dimensions: {
                            [k: string]: string | number | null;
                        };
                        metrics: {
                            [k: string]: {
                                current: number | null;
                                previous: number | null;
                                absoluteChange: number | null;
                                percentChange: number | null;
                            };
                        };
                    }[];
                    coverage: {
                        complete: boolean;
                        current: {
                            fetchedRowCount: number;
                            totalRowCount: number;
                        };
                        previous: {
                            fetchedRowCount: number;
                            totalRowCount: number;
                        };
                    };
                    reportMetadata: {
                        hasLimitedData: boolean;
                        current: import("../../features/ga4/services/Ga4ReportNormalization").Ga4ReportMetadata;
                        previous: import("../../features/ga4/services/Ga4ReportNormalization").Ga4ReportMetadata;
                    };
                    quota: import("../../features/ga4/services/Ga4ReportNormalization").Ga4Quota | null;
                } | undefined;
            } | {
                ecommerceActivity?: undefined;
                diagnostics: {
                    code: string;
                    severity: string;
                    message: string | null;
                    evidence: {
                        searchTermCount: number;
                        searchEventCount: number;
                    };
                    threshold: {
                        searchEvents: number;
                    };
                }[];
                siteSearchActivity: {
                    status: "detected" | "none" | "unknown";
                    dateRange: {
                        startDate: string;
                        endDate: string;
                    };
                    searchTermCount: number;
                    searchEventCount: number;
                    reason: string | null;
                };
                status: "ok";
                source: {
                    provider: string;
                    propertyId: string;
                    propertyDisplayName: string;
                };
                request: {
                    reportKind: import("@/server/features/ga4/services/Ga4ReportDefinitions").Ga4ReportKind;
                    breakdown: string;
                    dimensions: string[];
                    metrics: ("activeUsers" | "engagedSessions" | "engagementRate" | "eventCount" | "itemRevenue" | "itemsAddedToCart" | "itemsPurchased" | "itemsViewed" | "keyEvents" | "purchaseRevenue" | "screenPageViews" | "sessionKeyEventRate" | "sessions" | "totalUsers" | "transactions" | "userEngagementDuration")[];
                    flags: {
                        includeDate: boolean;
                        onlyWithTransactions: boolean;
                    };
                    requestedDateRange: {
                        startDate: string;
                        endDate: string;
                    } | null;
                    resolvedDateRange: {
                        startDate: string;
                        endDate: string;
                    };
                    propertyTimeZone: string;
                    currencyCode: string;
                    channel: import("@/server/features/ga4/services/Ga4ReportDefinitions").Ga4Channel;
                    limit: number;
                    offset: number;
                };
                rowCount: number;
                totalRowCount: number;
                rows: Record<string, string | number | null>[];
                pageInfo: {
                    offset: number;
                    limit: number;
                    hasMore: boolean;
                    nextOffset: number | null;
                };
                reportMetadata: import("../../features/ga4/services/Ga4ReportNormalization").Ga4ReportMetadata;
                quota: import("../../features/ga4/services/Ga4ReportNormalization").Ga4Quota | null;
                warnings: string[];
                comparison: {
                    previousDateRange: {
                        startDate: string;
                        endDate: string;
                    };
                    dimensions: string[];
                    metrics: string[];
                    rows: {
                        dimensions: {
                            [k: string]: string | number | null;
                        };
                        metrics: {
                            [k: string]: {
                                current: number | null;
                                previous: number | null;
                                absoluteChange: number | null;
                                percentChange: number | null;
                            };
                        };
                    }[];
                    coverage: {
                        complete: boolean;
                        current: {
                            fetchedRowCount: number;
                            totalRowCount: number;
                        };
                        previous: {
                            fetchedRowCount: number;
                            totalRowCount: number;
                        };
                    };
                    reportMetadata: {
                        hasLimitedData: boolean;
                        current: import("../../features/ga4/services/Ga4ReportNormalization").Ga4ReportMetadata;
                        previous: import("../../features/ga4/services/Ga4ReportNormalization").Ga4ReportMetadata;
                    };
                    quota: import("../../features/ga4/services/Ga4ReportNormalization").Ga4Quota | null;
                } | undefined;
            } | {
                ecommerceActivity?: undefined;
                siteSearchActivity?: undefined;
                diagnostics: never[];
                status: "ok";
                source: {
                    provider: string;
                    propertyId: string;
                    propertyDisplayName: string;
                };
                request: {
                    reportKind: import("@/server/features/ga4/services/Ga4ReportDefinitions").Ga4ReportKind;
                    breakdown: string;
                    dimensions: string[];
                    metrics: ("activeUsers" | "engagedSessions" | "engagementRate" | "eventCount" | "itemRevenue" | "itemsAddedToCart" | "itemsPurchased" | "itemsViewed" | "keyEvents" | "purchaseRevenue" | "screenPageViews" | "sessionKeyEventRate" | "sessions" | "totalUsers" | "transactions" | "userEngagementDuration")[];
                    flags: {
                        includeDate: boolean;
                        onlyWithTransactions: boolean;
                    };
                    requestedDateRange: {
                        startDate: string;
                        endDate: string;
                    } | null;
                    resolvedDateRange: {
                        startDate: string;
                        endDate: string;
                    };
                    propertyTimeZone: string;
                    currencyCode: string;
                    channel: import("@/server/features/ga4/services/Ga4ReportDefinitions").Ga4Channel;
                    limit: number;
                    offset: number;
                };
                rowCount: number;
                totalRowCount: number;
                rows: Record<string, string | number | null>[];
                pageInfo: {
                    offset: number;
                    limit: number;
                    hasMore: boolean;
                    nextOffset: number | null;
                };
                reportMetadata: import("../../features/ga4/services/Ga4ReportNormalization").Ga4ReportMetadata;
                quota: import("../../features/ga4/services/Ga4ReportNormalization").Ga4Quota | null;
                warnings: string[];
                comparison: {
                    previousDateRange: {
                        startDate: string;
                        endDate: string;
                    };
                    dimensions: string[];
                    metrics: string[];
                    rows: {
                        dimensions: {
                            [k: string]: string | number | null;
                        };
                        metrics: {
                            [k: string]: {
                                current: number | null;
                                previous: number | null;
                                absoluteChange: number | null;
                                percentChange: number | null;
                            };
                        };
                    }[];
                    coverage: {
                        complete: boolean;
                        current: {
                            fetchedRowCount: number;
                            totalRowCount: number;
                        };
                        previous: {
                            fetchedRowCount: number;
                            totalRowCount: number;
                        };
                    };
                    reportMetadata: {
                        hasLimitedData: boolean;
                        current: import("../../features/ga4/services/Ga4ReportNormalization").Ga4ReportMetadata;
                        previous: import("../../features/ga4/services/Ga4ReportNormalization").Ga4ReportMetadata;
                    };
                    quota: import("../../features/ga4/services/Ga4ReportNormalization").Ga4Quota | null;
                } | undefined;
            }) & {
                meta?: Record<string, unknown>;
            };
        })>;
        [projectAccess]: true;
    };
};
export declare const getSearchOpportunitiesTool: {
    name: string;
    config: {
        title: string;
        description: string;
        inputSchema: z.ZodObject<{
            projectId: z.ZodString;
            startDate: z.ZodOptional<z.ZodString>;
            endDate: z.ZodOptional<z.ZodString>;
            limit: z.ZodDefault<z.ZodOptional<z.ZodNumber>>;
        }, z.core.$strict>;
        outputSchema: z.ZodObject<{
            status: z.ZodEnum<{
                error: "error";
                ok: "ok";
            }>;
            error: z.ZodOptional<z.ZodObject<{
                code: z.ZodString;
                message: z.ZodString;
                retryAfterSeconds: z.ZodOptional<z.ZodNullable<z.ZodNumber>>;
                actionUrl: z.ZodOptional<z.ZodString>;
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
            startDate?: string | undefined;
            endDate?: string | undefined;
            limit: number;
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
                status: "ok";
                source: {
                    searchConsoleSiteUrl: string;
                    analytics: {
                        provider: AnalyticsProvider;
                        id: string;
                        name: string;
                    };
                };
                request: {
                    dateRange: {
                        startDate: string;
                        endDate: string;
                    };
                    limit: number;
                    searchConsoleTimeZone: string;
                    analyticsTimeZone: string;
                };
                rowCount: number;
                totalCandidateRows: number;
                rows: {
                    page: string;
                    normalizedPage: string | null;
                    clicks: number;
                    impressions: number;
                    ctr: number;
                    position: number;
                    joinStatus: "joined" | "gsc_only";
                    analytics: Record<string, number | null> | null;
                    score: number | null;
                    scoreComponents: {
                        demand: number;
                        businessValue: number;
                        reachability: number;
                    } | null;
                }[];
                scoring: {
                    formula: string;
                    businessValueMetric: BusinessValueMetric;
                    engagementFallback: boolean;
                    scoreDataLimited: boolean;
                };
                coverage: {
                    gscRowsConsidered: number;
                    analyticsRowsConsidered: number;
                    matchedRows: number;
                    unmatchedGscRows: number;
                    unmatchedAnalyticsRows: number;
                };
                truncated: {
                    gsc: boolean;
                    analytics: boolean;
                    candidates: boolean;
                };
                warnings: string[];
                reportMetadata?: {} | undefined;
                quota?: unknown;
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
                readonly status: "error";
                readonly error: {
                    readonly code: string;
                    readonly message: string;
                    readonly retryAfterSeconds: number | null | undefined;
                    readonly actionUrl: string | undefined;
                };
            } & {
                meta?: Record<string, unknown>;
            };
        })>;
        [projectAccess]: true;
    };
};
export declare const getGoogleAnalyticsEcommercePerformanceTool: {
    name: string;
    config: {
        title: string;
        description: string;
        inputSchema: z.ZodObject<{
            projectId: z.ZodString;
            startDate: z.ZodOptional<z.ZodString>;
            endDate: z.ZodOptional<z.ZodString>;
            limit: z.ZodDefault<z.ZodOptional<z.ZodNumber>>;
            offset: z.ZodDefault<z.ZodOptional<z.ZodNumber>>;
            breakdown: z.ZodDefault<z.ZodOptional<z.ZodEnum<{
                item: "item";
                landing_page: "landing_page";
            }>>>;
            onlyWithTransactions: z.ZodDefault<z.ZodOptional<z.ZodBoolean>>;
            channel: z.ZodDefault<z.ZodOptional<z.ZodEnum<{
                all: "all";
                organic_search: "organic_search";
            }>>>;
        }, z.core.$strict>;
        outputSchema: z.ZodObject<{
            status: z.ZodEnum<{
                error: "error";
                ok: "ok";
            }>;
            error: z.ZodOptional<z.ZodObject<{
                code: z.ZodString;
                message: z.ZodString;
                retryAfterSeconds: z.ZodOptional<z.ZodNullable<z.ZodNumber>>;
                actionUrl: z.ZodOptional<z.ZodString>;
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
            startDate?: string | undefined;
            endDate?: string | undefined;
            limit: number;
            offset: number;
            breakdown: "item" | "landing_page";
            onlyWithTransactions: boolean;
            channel: "all" | "organic_search";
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
                readonly status: "error";
                readonly error: {
                    readonly code: string;
                    readonly message: string;
                    readonly retryAfterSeconds: number | null | undefined;
                    readonly actionUrl: string | undefined;
                };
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
            structuredContent: ({
                diagnostics: Record<string, unknown>[];
                diagnosticCoverage: {
                    complete: boolean;
                    limitedData: boolean;
                    fetchedRowCount: number;
                    totalRowCount: number;
                };
                status: "ok";
                source: {
                    provider: string;
                    propertyId: string;
                    propertyDisplayName: string;
                };
                request: {
                    reportKind: import("@/server/features/ga4/services/Ga4ReportDefinitions").Ga4ReportKind;
                    breakdown: string;
                    dimensions: string[];
                    metrics: ("activeUsers" | "engagedSessions" | "engagementRate" | "eventCount" | "itemRevenue" | "itemsAddedToCart" | "itemsPurchased" | "itemsViewed" | "keyEvents" | "purchaseRevenue" | "screenPageViews" | "sessionKeyEventRate" | "sessions" | "totalUsers" | "transactions" | "userEngagementDuration")[];
                    flags: {
                        includeDate: boolean;
                        onlyWithTransactions: boolean;
                    };
                    requestedDateRange: {
                        startDate: string;
                        endDate: string;
                    } | null;
                    resolvedDateRange: {
                        startDate: string;
                        endDate: string;
                    };
                    propertyTimeZone: string;
                    currencyCode: string;
                    channel: import("@/server/features/ga4/services/Ga4ReportDefinitions").Ga4Channel;
                    limit: number;
                    offset: number;
                };
                rowCount: number;
                totalRowCount: number;
                rows: Record<string, string | number | null>[];
                pageInfo: {
                    offset: number;
                    limit: number;
                    hasMore: boolean;
                    nextOffset: number | null;
                };
                reportMetadata: import("../../features/ga4/services/Ga4ReportNormalization").Ga4ReportMetadata;
                quota: import("../../features/ga4/services/Ga4ReportNormalization").Ga4Quota | null;
                warnings: string[];
                comparison: {
                    previousDateRange: {
                        startDate: string;
                        endDate: string;
                    };
                    dimensions: string[];
                    metrics: string[];
                    rows: {
                        dimensions: {
                            [k: string]: string | number | null;
                        };
                        metrics: {
                            [k: string]: {
                                current: number | null;
                                previous: number | null;
                                absoluteChange: number | null;
                                percentChange: number | null;
                            };
                        };
                    }[];
                    coverage: {
                        complete: boolean;
                        current: {
                            fetchedRowCount: number;
                            totalRowCount: number;
                        };
                        previous: {
                            fetchedRowCount: number;
                            totalRowCount: number;
                        };
                    };
                    reportMetadata: {
                        hasLimitedData: boolean;
                        current: import("../../features/ga4/services/Ga4ReportNormalization").Ga4ReportMetadata;
                        previous: import("../../features/ga4/services/Ga4ReportNormalization").Ga4ReportMetadata;
                    };
                    quota: import("../../features/ga4/services/Ga4ReportNormalization").Ga4Quota | null;
                } | undefined;
            } | {
                diagnostics: {
                    code: string;
                    severity: string;
                    message: string | null;
                    evidence: {
                        [k: string]: number;
                    };
                    threshold: {
                        matchingActivity: number;
                    };
                }[];
                ecommerceActivity: {
                    status: "detected" | "none" | "unknown";
                    dateRange: {
                        startDate: string;
                        endDate: string;
                    };
                    channel: import("@/server/features/ga4/services/Ga4ReportDefinitions").Ga4Channel;
                    breakdown: "item" | "landing_page";
                    evidence: {
                        [k: string]: number;
                    };
                    reason: string | null;
                };
                siteSearchActivity?: undefined;
                status: "ok";
                source: {
                    provider: string;
                    propertyId: string;
                    propertyDisplayName: string;
                };
                request: {
                    reportKind: import("@/server/features/ga4/services/Ga4ReportDefinitions").Ga4ReportKind;
                    breakdown: string;
                    dimensions: string[];
                    metrics: ("activeUsers" | "engagedSessions" | "engagementRate" | "eventCount" | "itemRevenue" | "itemsAddedToCart" | "itemsPurchased" | "itemsViewed" | "keyEvents" | "purchaseRevenue" | "screenPageViews" | "sessionKeyEventRate" | "sessions" | "totalUsers" | "transactions" | "userEngagementDuration")[];
                    flags: {
                        includeDate: boolean;
                        onlyWithTransactions: boolean;
                    };
                    requestedDateRange: {
                        startDate: string;
                        endDate: string;
                    } | null;
                    resolvedDateRange: {
                        startDate: string;
                        endDate: string;
                    };
                    propertyTimeZone: string;
                    currencyCode: string;
                    channel: import("@/server/features/ga4/services/Ga4ReportDefinitions").Ga4Channel;
                    limit: number;
                    offset: number;
                };
                rowCount: number;
                totalRowCount: number;
                rows: Record<string, string | number | null>[];
                pageInfo: {
                    offset: number;
                    limit: number;
                    hasMore: boolean;
                    nextOffset: number | null;
                };
                reportMetadata: import("../../features/ga4/services/Ga4ReportNormalization").Ga4ReportMetadata;
                quota: import("../../features/ga4/services/Ga4ReportNormalization").Ga4Quota | null;
                warnings: string[];
                comparison: {
                    previousDateRange: {
                        startDate: string;
                        endDate: string;
                    };
                    dimensions: string[];
                    metrics: string[];
                    rows: {
                        dimensions: {
                            [k: string]: string | number | null;
                        };
                        metrics: {
                            [k: string]: {
                                current: number | null;
                                previous: number | null;
                                absoluteChange: number | null;
                                percentChange: number | null;
                            };
                        };
                    }[];
                    coverage: {
                        complete: boolean;
                        current: {
                            fetchedRowCount: number;
                            totalRowCount: number;
                        };
                        previous: {
                            fetchedRowCount: number;
                            totalRowCount: number;
                        };
                    };
                    reportMetadata: {
                        hasLimitedData: boolean;
                        current: import("../../features/ga4/services/Ga4ReportNormalization").Ga4ReportMetadata;
                        previous: import("../../features/ga4/services/Ga4ReportNormalization").Ga4ReportMetadata;
                    };
                    quota: import("../../features/ga4/services/Ga4ReportNormalization").Ga4Quota | null;
                } | undefined;
            } | {
                ecommerceActivity?: undefined;
                diagnostics: {
                    code: string;
                    severity: string;
                    message: string | null;
                    evidence: {
                        searchTermCount: number;
                        searchEventCount: number;
                    };
                    threshold: {
                        searchEvents: number;
                    };
                }[];
                siteSearchActivity: {
                    status: "detected" | "none" | "unknown";
                    dateRange: {
                        startDate: string;
                        endDate: string;
                    };
                    searchTermCount: number;
                    searchEventCount: number;
                    reason: string | null;
                };
                status: "ok";
                source: {
                    provider: string;
                    propertyId: string;
                    propertyDisplayName: string;
                };
                request: {
                    reportKind: import("@/server/features/ga4/services/Ga4ReportDefinitions").Ga4ReportKind;
                    breakdown: string;
                    dimensions: string[];
                    metrics: ("activeUsers" | "engagedSessions" | "engagementRate" | "eventCount" | "itemRevenue" | "itemsAddedToCart" | "itemsPurchased" | "itemsViewed" | "keyEvents" | "purchaseRevenue" | "screenPageViews" | "sessionKeyEventRate" | "sessions" | "totalUsers" | "transactions" | "userEngagementDuration")[];
                    flags: {
                        includeDate: boolean;
                        onlyWithTransactions: boolean;
                    };
                    requestedDateRange: {
                        startDate: string;
                        endDate: string;
                    } | null;
                    resolvedDateRange: {
                        startDate: string;
                        endDate: string;
                    };
                    propertyTimeZone: string;
                    currencyCode: string;
                    channel: import("@/server/features/ga4/services/Ga4ReportDefinitions").Ga4Channel;
                    limit: number;
                    offset: number;
                };
                rowCount: number;
                totalRowCount: number;
                rows: Record<string, string | number | null>[];
                pageInfo: {
                    offset: number;
                    limit: number;
                    hasMore: boolean;
                    nextOffset: number | null;
                };
                reportMetadata: import("../../features/ga4/services/Ga4ReportNormalization").Ga4ReportMetadata;
                quota: import("../../features/ga4/services/Ga4ReportNormalization").Ga4Quota | null;
                warnings: string[];
                comparison: {
                    previousDateRange: {
                        startDate: string;
                        endDate: string;
                    };
                    dimensions: string[];
                    metrics: string[];
                    rows: {
                        dimensions: {
                            [k: string]: string | number | null;
                        };
                        metrics: {
                            [k: string]: {
                                current: number | null;
                                previous: number | null;
                                absoluteChange: number | null;
                                percentChange: number | null;
                            };
                        };
                    }[];
                    coverage: {
                        complete: boolean;
                        current: {
                            fetchedRowCount: number;
                            totalRowCount: number;
                        };
                        previous: {
                            fetchedRowCount: number;
                            totalRowCount: number;
                        };
                    };
                    reportMetadata: {
                        hasLimitedData: boolean;
                        current: import("../../features/ga4/services/Ga4ReportNormalization").Ga4ReportMetadata;
                        previous: import("../../features/ga4/services/Ga4ReportNormalization").Ga4ReportMetadata;
                    };
                    quota: import("../../features/ga4/services/Ga4ReportNormalization").Ga4Quota | null;
                } | undefined;
            } | {
                ecommerceActivity?: undefined;
                siteSearchActivity?: undefined;
                diagnostics: never[];
                status: "ok";
                source: {
                    provider: string;
                    propertyId: string;
                    propertyDisplayName: string;
                };
                request: {
                    reportKind: import("@/server/features/ga4/services/Ga4ReportDefinitions").Ga4ReportKind;
                    breakdown: string;
                    dimensions: string[];
                    metrics: ("activeUsers" | "engagedSessions" | "engagementRate" | "eventCount" | "itemRevenue" | "itemsAddedToCart" | "itemsPurchased" | "itemsViewed" | "keyEvents" | "purchaseRevenue" | "screenPageViews" | "sessionKeyEventRate" | "sessions" | "totalUsers" | "transactions" | "userEngagementDuration")[];
                    flags: {
                        includeDate: boolean;
                        onlyWithTransactions: boolean;
                    };
                    requestedDateRange: {
                        startDate: string;
                        endDate: string;
                    } | null;
                    resolvedDateRange: {
                        startDate: string;
                        endDate: string;
                    };
                    propertyTimeZone: string;
                    currencyCode: string;
                    channel: import("@/server/features/ga4/services/Ga4ReportDefinitions").Ga4Channel;
                    limit: number;
                    offset: number;
                };
                rowCount: number;
                totalRowCount: number;
                rows: Record<string, string | number | null>[];
                pageInfo: {
                    offset: number;
                    limit: number;
                    hasMore: boolean;
                    nextOffset: number | null;
                };
                reportMetadata: import("../../features/ga4/services/Ga4ReportNormalization").Ga4ReportMetadata;
                quota: import("../../features/ga4/services/Ga4ReportNormalization").Ga4Quota | null;
                warnings: string[];
                comparison: {
                    previousDateRange: {
                        startDate: string;
                        endDate: string;
                    };
                    dimensions: string[];
                    metrics: string[];
                    rows: {
                        dimensions: {
                            [k: string]: string | number | null;
                        };
                        metrics: {
                            [k: string]: {
                                current: number | null;
                                previous: number | null;
                                absoluteChange: number | null;
                                percentChange: number | null;
                            };
                        };
                    }[];
                    coverage: {
                        complete: boolean;
                        current: {
                            fetchedRowCount: number;
                            totalRowCount: number;
                        };
                        previous: {
                            fetchedRowCount: number;
                            totalRowCount: number;
                        };
                    };
                    reportMetadata: {
                        hasLimitedData: boolean;
                        current: import("../../features/ga4/services/Ga4ReportNormalization").Ga4ReportMetadata;
                        previous: import("../../features/ga4/services/Ga4ReportNormalization").Ga4ReportMetadata;
                    };
                    quota: import("../../features/ga4/services/Ga4ReportNormalization").Ga4Quota | null;
                } | undefined;
            }) & {
                meta?: Record<string, unknown>;
            };
        })>;
        [projectAccess]: true;
    };
};
export declare const getGoogleAnalyticsSiteSearchTool: {
    name: string;
    config: {
        title: string;
        description: string;
        inputSchema: z.ZodObject<{
            projectId: z.ZodString;
            startDate: z.ZodOptional<z.ZodString>;
            endDate: z.ZodOptional<z.ZodString>;
            limit: z.ZodDefault<z.ZodOptional<z.ZodNumber>>;
            offset: z.ZodDefault<z.ZodOptional<z.ZodNumber>>;
        }, z.core.$strict>;
        outputSchema: z.ZodObject<{
            status: z.ZodEnum<{
                error: "error";
                ok: "ok";
            }>;
            error: z.ZodOptional<z.ZodObject<{
                code: z.ZodString;
                message: z.ZodString;
                retryAfterSeconds: z.ZodOptional<z.ZodNullable<z.ZodNumber>>;
                actionUrl: z.ZodOptional<z.ZodString>;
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
            startDate?: string | undefined;
            endDate?: string | undefined;
            limit: number;
            offset: number;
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
                readonly status: "error";
                readonly error: {
                    readonly code: string;
                    readonly message: string;
                    readonly retryAfterSeconds: number | null | undefined;
                    readonly actionUrl: string | undefined;
                };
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
            structuredContent: ({
                diagnostics: Record<string, unknown>[];
                diagnosticCoverage: {
                    complete: boolean;
                    limitedData: boolean;
                    fetchedRowCount: number;
                    totalRowCount: number;
                };
                status: "ok";
                source: {
                    provider: string;
                    propertyId: string;
                    propertyDisplayName: string;
                };
                request: {
                    reportKind: import("@/server/features/ga4/services/Ga4ReportDefinitions").Ga4ReportKind;
                    breakdown: string;
                    dimensions: string[];
                    metrics: ("activeUsers" | "engagedSessions" | "engagementRate" | "eventCount" | "itemRevenue" | "itemsAddedToCart" | "itemsPurchased" | "itemsViewed" | "keyEvents" | "purchaseRevenue" | "screenPageViews" | "sessionKeyEventRate" | "sessions" | "totalUsers" | "transactions" | "userEngagementDuration")[];
                    flags: {
                        includeDate: boolean;
                        onlyWithTransactions: boolean;
                    };
                    requestedDateRange: {
                        startDate: string;
                        endDate: string;
                    } | null;
                    resolvedDateRange: {
                        startDate: string;
                        endDate: string;
                    };
                    propertyTimeZone: string;
                    currencyCode: string;
                    channel: import("@/server/features/ga4/services/Ga4ReportDefinitions").Ga4Channel;
                    limit: number;
                    offset: number;
                };
                rowCount: number;
                totalRowCount: number;
                rows: Record<string, string | number | null>[];
                pageInfo: {
                    offset: number;
                    limit: number;
                    hasMore: boolean;
                    nextOffset: number | null;
                };
                reportMetadata: import("../../features/ga4/services/Ga4ReportNormalization").Ga4ReportMetadata;
                quota: import("../../features/ga4/services/Ga4ReportNormalization").Ga4Quota | null;
                warnings: string[];
                comparison: {
                    previousDateRange: {
                        startDate: string;
                        endDate: string;
                    };
                    dimensions: string[];
                    metrics: string[];
                    rows: {
                        dimensions: {
                            [k: string]: string | number | null;
                        };
                        metrics: {
                            [k: string]: {
                                current: number | null;
                                previous: number | null;
                                absoluteChange: number | null;
                                percentChange: number | null;
                            };
                        };
                    }[];
                    coverage: {
                        complete: boolean;
                        current: {
                            fetchedRowCount: number;
                            totalRowCount: number;
                        };
                        previous: {
                            fetchedRowCount: number;
                            totalRowCount: number;
                        };
                    };
                    reportMetadata: {
                        hasLimitedData: boolean;
                        current: import("../../features/ga4/services/Ga4ReportNormalization").Ga4ReportMetadata;
                        previous: import("../../features/ga4/services/Ga4ReportNormalization").Ga4ReportMetadata;
                    };
                    quota: import("../../features/ga4/services/Ga4ReportNormalization").Ga4Quota | null;
                } | undefined;
            } | {
                diagnostics: {
                    code: string;
                    severity: string;
                    message: string | null;
                    evidence: {
                        [k: string]: number;
                    };
                    threshold: {
                        matchingActivity: number;
                    };
                }[];
                ecommerceActivity: {
                    status: "detected" | "none" | "unknown";
                    dateRange: {
                        startDate: string;
                        endDate: string;
                    };
                    channel: import("@/server/features/ga4/services/Ga4ReportDefinitions").Ga4Channel;
                    breakdown: "item" | "landing_page";
                    evidence: {
                        [k: string]: number;
                    };
                    reason: string | null;
                };
                siteSearchActivity?: undefined;
                status: "ok";
                source: {
                    provider: string;
                    propertyId: string;
                    propertyDisplayName: string;
                };
                request: {
                    reportKind: import("@/server/features/ga4/services/Ga4ReportDefinitions").Ga4ReportKind;
                    breakdown: string;
                    dimensions: string[];
                    metrics: ("activeUsers" | "engagedSessions" | "engagementRate" | "eventCount" | "itemRevenue" | "itemsAddedToCart" | "itemsPurchased" | "itemsViewed" | "keyEvents" | "purchaseRevenue" | "screenPageViews" | "sessionKeyEventRate" | "sessions" | "totalUsers" | "transactions" | "userEngagementDuration")[];
                    flags: {
                        includeDate: boolean;
                        onlyWithTransactions: boolean;
                    };
                    requestedDateRange: {
                        startDate: string;
                        endDate: string;
                    } | null;
                    resolvedDateRange: {
                        startDate: string;
                        endDate: string;
                    };
                    propertyTimeZone: string;
                    currencyCode: string;
                    channel: import("@/server/features/ga4/services/Ga4ReportDefinitions").Ga4Channel;
                    limit: number;
                    offset: number;
                };
                rowCount: number;
                totalRowCount: number;
                rows: Record<string, string | number | null>[];
                pageInfo: {
                    offset: number;
                    limit: number;
                    hasMore: boolean;
                    nextOffset: number | null;
                };
                reportMetadata: import("../../features/ga4/services/Ga4ReportNormalization").Ga4ReportMetadata;
                quota: import("../../features/ga4/services/Ga4ReportNormalization").Ga4Quota | null;
                warnings: string[];
                comparison: {
                    previousDateRange: {
                        startDate: string;
                        endDate: string;
                    };
                    dimensions: string[];
                    metrics: string[];
                    rows: {
                        dimensions: {
                            [k: string]: string | number | null;
                        };
                        metrics: {
                            [k: string]: {
                                current: number | null;
                                previous: number | null;
                                absoluteChange: number | null;
                                percentChange: number | null;
                            };
                        };
                    }[];
                    coverage: {
                        complete: boolean;
                        current: {
                            fetchedRowCount: number;
                            totalRowCount: number;
                        };
                        previous: {
                            fetchedRowCount: number;
                            totalRowCount: number;
                        };
                    };
                    reportMetadata: {
                        hasLimitedData: boolean;
                        current: import("../../features/ga4/services/Ga4ReportNormalization").Ga4ReportMetadata;
                        previous: import("../../features/ga4/services/Ga4ReportNormalization").Ga4ReportMetadata;
                    };
                    quota: import("../../features/ga4/services/Ga4ReportNormalization").Ga4Quota | null;
                } | undefined;
            } | {
                ecommerceActivity?: undefined;
                diagnostics: {
                    code: string;
                    severity: string;
                    message: string | null;
                    evidence: {
                        searchTermCount: number;
                        searchEventCount: number;
                    };
                    threshold: {
                        searchEvents: number;
                    };
                }[];
                siteSearchActivity: {
                    status: "detected" | "none" | "unknown";
                    dateRange: {
                        startDate: string;
                        endDate: string;
                    };
                    searchTermCount: number;
                    searchEventCount: number;
                    reason: string | null;
                };
                status: "ok";
                source: {
                    provider: string;
                    propertyId: string;
                    propertyDisplayName: string;
                };
                request: {
                    reportKind: import("@/server/features/ga4/services/Ga4ReportDefinitions").Ga4ReportKind;
                    breakdown: string;
                    dimensions: string[];
                    metrics: ("activeUsers" | "engagedSessions" | "engagementRate" | "eventCount" | "itemRevenue" | "itemsAddedToCart" | "itemsPurchased" | "itemsViewed" | "keyEvents" | "purchaseRevenue" | "screenPageViews" | "sessionKeyEventRate" | "sessions" | "totalUsers" | "transactions" | "userEngagementDuration")[];
                    flags: {
                        includeDate: boolean;
                        onlyWithTransactions: boolean;
                    };
                    requestedDateRange: {
                        startDate: string;
                        endDate: string;
                    } | null;
                    resolvedDateRange: {
                        startDate: string;
                        endDate: string;
                    };
                    propertyTimeZone: string;
                    currencyCode: string;
                    channel: import("@/server/features/ga4/services/Ga4ReportDefinitions").Ga4Channel;
                    limit: number;
                    offset: number;
                };
                rowCount: number;
                totalRowCount: number;
                rows: Record<string, string | number | null>[];
                pageInfo: {
                    offset: number;
                    limit: number;
                    hasMore: boolean;
                    nextOffset: number | null;
                };
                reportMetadata: import("../../features/ga4/services/Ga4ReportNormalization").Ga4ReportMetadata;
                quota: import("../../features/ga4/services/Ga4ReportNormalization").Ga4Quota | null;
                warnings: string[];
                comparison: {
                    previousDateRange: {
                        startDate: string;
                        endDate: string;
                    };
                    dimensions: string[];
                    metrics: string[];
                    rows: {
                        dimensions: {
                            [k: string]: string | number | null;
                        };
                        metrics: {
                            [k: string]: {
                                current: number | null;
                                previous: number | null;
                                absoluteChange: number | null;
                                percentChange: number | null;
                            };
                        };
                    }[];
                    coverage: {
                        complete: boolean;
                        current: {
                            fetchedRowCount: number;
                            totalRowCount: number;
                        };
                        previous: {
                            fetchedRowCount: number;
                            totalRowCount: number;
                        };
                    };
                    reportMetadata: {
                        hasLimitedData: boolean;
                        current: import("../../features/ga4/services/Ga4ReportNormalization").Ga4ReportMetadata;
                        previous: import("../../features/ga4/services/Ga4ReportNormalization").Ga4ReportMetadata;
                    };
                    quota: import("../../features/ga4/services/Ga4ReportNormalization").Ga4Quota | null;
                } | undefined;
            } | {
                ecommerceActivity?: undefined;
                siteSearchActivity?: undefined;
                diagnostics: never[];
                status: "ok";
                source: {
                    provider: string;
                    propertyId: string;
                    propertyDisplayName: string;
                };
                request: {
                    reportKind: import("@/server/features/ga4/services/Ga4ReportDefinitions").Ga4ReportKind;
                    breakdown: string;
                    dimensions: string[];
                    metrics: ("activeUsers" | "engagedSessions" | "engagementRate" | "eventCount" | "itemRevenue" | "itemsAddedToCart" | "itemsPurchased" | "itemsViewed" | "keyEvents" | "purchaseRevenue" | "screenPageViews" | "sessionKeyEventRate" | "sessions" | "totalUsers" | "transactions" | "userEngagementDuration")[];
                    flags: {
                        includeDate: boolean;
                        onlyWithTransactions: boolean;
                    };
                    requestedDateRange: {
                        startDate: string;
                        endDate: string;
                    } | null;
                    resolvedDateRange: {
                        startDate: string;
                        endDate: string;
                    };
                    propertyTimeZone: string;
                    currencyCode: string;
                    channel: import("@/server/features/ga4/services/Ga4ReportDefinitions").Ga4Channel;
                    limit: number;
                    offset: number;
                };
                rowCount: number;
                totalRowCount: number;
                rows: Record<string, string | number | null>[];
                pageInfo: {
                    offset: number;
                    limit: number;
                    hasMore: boolean;
                    nextOffset: number | null;
                };
                reportMetadata: import("../../features/ga4/services/Ga4ReportNormalization").Ga4ReportMetadata;
                quota: import("../../features/ga4/services/Ga4ReportNormalization").Ga4Quota | null;
                warnings: string[];
                comparison: {
                    previousDateRange: {
                        startDate: string;
                        endDate: string;
                    };
                    dimensions: string[];
                    metrics: string[];
                    rows: {
                        dimensions: {
                            [k: string]: string | number | null;
                        };
                        metrics: {
                            [k: string]: {
                                current: number | null;
                                previous: number | null;
                                absoluteChange: number | null;
                                percentChange: number | null;
                            };
                        };
                    }[];
                    coverage: {
                        complete: boolean;
                        current: {
                            fetchedRowCount: number;
                            totalRowCount: number;
                        };
                        previous: {
                            fetchedRowCount: number;
                            totalRowCount: number;
                        };
                    };
                    reportMetadata: {
                        hasLimitedData: boolean;
                        current: import("../../features/ga4/services/Ga4ReportNormalization").Ga4ReportMetadata;
                        previous: import("../../features/ga4/services/Ga4ReportNormalization").Ga4ReportMetadata;
                    };
                    quota: import("../../features/ga4/services/Ga4ReportNormalization").Ga4Quota | null;
                } | undefined;
            }) & {
                meta?: Record<string, unknown>;
            };
        })>;
        [projectAccess]: true;
    };
};
export declare const getGoogleAnalyticsAudienceBreakdownTool: {
    name: string;
    config: {
        title: string;
        description: string;
        inputSchema: z.ZodObject<{
            projectId: z.ZodString;
            startDate: z.ZodOptional<z.ZodString>;
            endDate: z.ZodOptional<z.ZodString>;
            limit: z.ZodDefault<z.ZodOptional<z.ZodNumber>>;
            offset: z.ZodDefault<z.ZodOptional<z.ZodNumber>>;
            breakdown: z.ZodDefault<z.ZodOptional<z.ZodEnum<{
                country: "country";
                device: "device";
                new_vs_returning: "new_vs_returning";
            }>>>;
            channel: z.ZodDefault<z.ZodOptional<z.ZodEnum<{
                all: "all";
                organic_search: "organic_search";
            }>>>;
            comparePreviousPeriod: z.ZodDefault<z.ZodOptional<z.ZodBoolean>>;
        }, z.core.$strict>;
        outputSchema: z.ZodObject<{
            status: z.ZodEnum<{
                error: "error";
                ok: "ok";
            }>;
            error: z.ZodOptional<z.ZodObject<{
                code: z.ZodString;
                message: z.ZodString;
                retryAfterSeconds: z.ZodOptional<z.ZodNullable<z.ZodNumber>>;
                actionUrl: z.ZodOptional<z.ZodString>;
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
            startDate?: string | undefined;
            endDate?: string | undefined;
            limit: number;
            offset: number;
            breakdown: "country" | "device" | "new_vs_returning";
            channel: "all" | "organic_search";
            comparePreviousPeriod: boolean;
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
                readonly status: "error";
                readonly error: {
                    readonly code: string;
                    readonly message: string;
                    readonly retryAfterSeconds: number | null | undefined;
                    readonly actionUrl: string | undefined;
                };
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
            structuredContent: ({
                diagnostics: Record<string, unknown>[];
                diagnosticCoverage: {
                    complete: boolean;
                    limitedData: boolean;
                    fetchedRowCount: number;
                    totalRowCount: number;
                };
                status: "ok";
                source: {
                    provider: string;
                    propertyId: string;
                    propertyDisplayName: string;
                };
                request: {
                    reportKind: import("@/server/features/ga4/services/Ga4ReportDefinitions").Ga4ReportKind;
                    breakdown: string;
                    dimensions: string[];
                    metrics: ("activeUsers" | "engagedSessions" | "engagementRate" | "eventCount" | "itemRevenue" | "itemsAddedToCart" | "itemsPurchased" | "itemsViewed" | "keyEvents" | "purchaseRevenue" | "screenPageViews" | "sessionKeyEventRate" | "sessions" | "totalUsers" | "transactions" | "userEngagementDuration")[];
                    flags: {
                        includeDate: boolean;
                        onlyWithTransactions: boolean;
                    };
                    requestedDateRange: {
                        startDate: string;
                        endDate: string;
                    } | null;
                    resolvedDateRange: {
                        startDate: string;
                        endDate: string;
                    };
                    propertyTimeZone: string;
                    currencyCode: string;
                    channel: import("@/server/features/ga4/services/Ga4ReportDefinitions").Ga4Channel;
                    limit: number;
                    offset: number;
                };
                rowCount: number;
                totalRowCount: number;
                rows: Record<string, string | number | null>[];
                pageInfo: {
                    offset: number;
                    limit: number;
                    hasMore: boolean;
                    nextOffset: number | null;
                };
                reportMetadata: import("../../features/ga4/services/Ga4ReportNormalization").Ga4ReportMetadata;
                quota: import("../../features/ga4/services/Ga4ReportNormalization").Ga4Quota | null;
                warnings: string[];
                comparison: {
                    previousDateRange: {
                        startDate: string;
                        endDate: string;
                    };
                    dimensions: string[];
                    metrics: string[];
                    rows: {
                        dimensions: {
                            [k: string]: string | number | null;
                        };
                        metrics: {
                            [k: string]: {
                                current: number | null;
                                previous: number | null;
                                absoluteChange: number | null;
                                percentChange: number | null;
                            };
                        };
                    }[];
                    coverage: {
                        complete: boolean;
                        current: {
                            fetchedRowCount: number;
                            totalRowCount: number;
                        };
                        previous: {
                            fetchedRowCount: number;
                            totalRowCount: number;
                        };
                    };
                    reportMetadata: {
                        hasLimitedData: boolean;
                        current: import("../../features/ga4/services/Ga4ReportNormalization").Ga4ReportMetadata;
                        previous: import("../../features/ga4/services/Ga4ReportNormalization").Ga4ReportMetadata;
                    };
                    quota: import("../../features/ga4/services/Ga4ReportNormalization").Ga4Quota | null;
                } | undefined;
            } | {
                diagnostics: {
                    code: string;
                    severity: string;
                    message: string | null;
                    evidence: {
                        [k: string]: number;
                    };
                    threshold: {
                        matchingActivity: number;
                    };
                }[];
                ecommerceActivity: {
                    status: "detected" | "none" | "unknown";
                    dateRange: {
                        startDate: string;
                        endDate: string;
                    };
                    channel: import("@/server/features/ga4/services/Ga4ReportDefinitions").Ga4Channel;
                    breakdown: "item" | "landing_page";
                    evidence: {
                        [k: string]: number;
                    };
                    reason: string | null;
                };
                siteSearchActivity?: undefined;
                status: "ok";
                source: {
                    provider: string;
                    propertyId: string;
                    propertyDisplayName: string;
                };
                request: {
                    reportKind: import("@/server/features/ga4/services/Ga4ReportDefinitions").Ga4ReportKind;
                    breakdown: string;
                    dimensions: string[];
                    metrics: ("activeUsers" | "engagedSessions" | "engagementRate" | "eventCount" | "itemRevenue" | "itemsAddedToCart" | "itemsPurchased" | "itemsViewed" | "keyEvents" | "purchaseRevenue" | "screenPageViews" | "sessionKeyEventRate" | "sessions" | "totalUsers" | "transactions" | "userEngagementDuration")[];
                    flags: {
                        includeDate: boolean;
                        onlyWithTransactions: boolean;
                    };
                    requestedDateRange: {
                        startDate: string;
                        endDate: string;
                    } | null;
                    resolvedDateRange: {
                        startDate: string;
                        endDate: string;
                    };
                    propertyTimeZone: string;
                    currencyCode: string;
                    channel: import("@/server/features/ga4/services/Ga4ReportDefinitions").Ga4Channel;
                    limit: number;
                    offset: number;
                };
                rowCount: number;
                totalRowCount: number;
                rows: Record<string, string | number | null>[];
                pageInfo: {
                    offset: number;
                    limit: number;
                    hasMore: boolean;
                    nextOffset: number | null;
                };
                reportMetadata: import("../../features/ga4/services/Ga4ReportNormalization").Ga4ReportMetadata;
                quota: import("../../features/ga4/services/Ga4ReportNormalization").Ga4Quota | null;
                warnings: string[];
                comparison: {
                    previousDateRange: {
                        startDate: string;
                        endDate: string;
                    };
                    dimensions: string[];
                    metrics: string[];
                    rows: {
                        dimensions: {
                            [k: string]: string | number | null;
                        };
                        metrics: {
                            [k: string]: {
                                current: number | null;
                                previous: number | null;
                                absoluteChange: number | null;
                                percentChange: number | null;
                            };
                        };
                    }[];
                    coverage: {
                        complete: boolean;
                        current: {
                            fetchedRowCount: number;
                            totalRowCount: number;
                        };
                        previous: {
                            fetchedRowCount: number;
                            totalRowCount: number;
                        };
                    };
                    reportMetadata: {
                        hasLimitedData: boolean;
                        current: import("../../features/ga4/services/Ga4ReportNormalization").Ga4ReportMetadata;
                        previous: import("../../features/ga4/services/Ga4ReportNormalization").Ga4ReportMetadata;
                    };
                    quota: import("../../features/ga4/services/Ga4ReportNormalization").Ga4Quota | null;
                } | undefined;
            } | {
                ecommerceActivity?: undefined;
                diagnostics: {
                    code: string;
                    severity: string;
                    message: string | null;
                    evidence: {
                        searchTermCount: number;
                        searchEventCount: number;
                    };
                    threshold: {
                        searchEvents: number;
                    };
                }[];
                siteSearchActivity: {
                    status: "detected" | "none" | "unknown";
                    dateRange: {
                        startDate: string;
                        endDate: string;
                    };
                    searchTermCount: number;
                    searchEventCount: number;
                    reason: string | null;
                };
                status: "ok";
                source: {
                    provider: string;
                    propertyId: string;
                    propertyDisplayName: string;
                };
                request: {
                    reportKind: import("@/server/features/ga4/services/Ga4ReportDefinitions").Ga4ReportKind;
                    breakdown: string;
                    dimensions: string[];
                    metrics: ("activeUsers" | "engagedSessions" | "engagementRate" | "eventCount" | "itemRevenue" | "itemsAddedToCart" | "itemsPurchased" | "itemsViewed" | "keyEvents" | "purchaseRevenue" | "screenPageViews" | "sessionKeyEventRate" | "sessions" | "totalUsers" | "transactions" | "userEngagementDuration")[];
                    flags: {
                        includeDate: boolean;
                        onlyWithTransactions: boolean;
                    };
                    requestedDateRange: {
                        startDate: string;
                        endDate: string;
                    } | null;
                    resolvedDateRange: {
                        startDate: string;
                        endDate: string;
                    };
                    propertyTimeZone: string;
                    currencyCode: string;
                    channel: import("@/server/features/ga4/services/Ga4ReportDefinitions").Ga4Channel;
                    limit: number;
                    offset: number;
                };
                rowCount: number;
                totalRowCount: number;
                rows: Record<string, string | number | null>[];
                pageInfo: {
                    offset: number;
                    limit: number;
                    hasMore: boolean;
                    nextOffset: number | null;
                };
                reportMetadata: import("../../features/ga4/services/Ga4ReportNormalization").Ga4ReportMetadata;
                quota: import("../../features/ga4/services/Ga4ReportNormalization").Ga4Quota | null;
                warnings: string[];
                comparison: {
                    previousDateRange: {
                        startDate: string;
                        endDate: string;
                    };
                    dimensions: string[];
                    metrics: string[];
                    rows: {
                        dimensions: {
                            [k: string]: string | number | null;
                        };
                        metrics: {
                            [k: string]: {
                                current: number | null;
                                previous: number | null;
                                absoluteChange: number | null;
                                percentChange: number | null;
                            };
                        };
                    }[];
                    coverage: {
                        complete: boolean;
                        current: {
                            fetchedRowCount: number;
                            totalRowCount: number;
                        };
                        previous: {
                            fetchedRowCount: number;
                            totalRowCount: number;
                        };
                    };
                    reportMetadata: {
                        hasLimitedData: boolean;
                        current: import("../../features/ga4/services/Ga4ReportNormalization").Ga4ReportMetadata;
                        previous: import("../../features/ga4/services/Ga4ReportNormalization").Ga4ReportMetadata;
                    };
                    quota: import("../../features/ga4/services/Ga4ReportNormalization").Ga4Quota | null;
                } | undefined;
            } | {
                ecommerceActivity?: undefined;
                siteSearchActivity?: undefined;
                diagnostics: never[];
                status: "ok";
                source: {
                    provider: string;
                    propertyId: string;
                    propertyDisplayName: string;
                };
                request: {
                    reportKind: import("@/server/features/ga4/services/Ga4ReportDefinitions").Ga4ReportKind;
                    breakdown: string;
                    dimensions: string[];
                    metrics: ("activeUsers" | "engagedSessions" | "engagementRate" | "eventCount" | "itemRevenue" | "itemsAddedToCart" | "itemsPurchased" | "itemsViewed" | "keyEvents" | "purchaseRevenue" | "screenPageViews" | "sessionKeyEventRate" | "sessions" | "totalUsers" | "transactions" | "userEngagementDuration")[];
                    flags: {
                        includeDate: boolean;
                        onlyWithTransactions: boolean;
                    };
                    requestedDateRange: {
                        startDate: string;
                        endDate: string;
                    } | null;
                    resolvedDateRange: {
                        startDate: string;
                        endDate: string;
                    };
                    propertyTimeZone: string;
                    currencyCode: string;
                    channel: import("@/server/features/ga4/services/Ga4ReportDefinitions").Ga4Channel;
                    limit: number;
                    offset: number;
                };
                rowCount: number;
                totalRowCount: number;
                rows: Record<string, string | number | null>[];
                pageInfo: {
                    offset: number;
                    limit: number;
                    hasMore: boolean;
                    nextOffset: number | null;
                };
                reportMetadata: import("../../features/ga4/services/Ga4ReportNormalization").Ga4ReportMetadata;
                quota: import("../../features/ga4/services/Ga4ReportNormalization").Ga4Quota | null;
                warnings: string[];
                comparison: {
                    previousDateRange: {
                        startDate: string;
                        endDate: string;
                    };
                    dimensions: string[];
                    metrics: string[];
                    rows: {
                        dimensions: {
                            [k: string]: string | number | null;
                        };
                        metrics: {
                            [k: string]: {
                                current: number | null;
                                previous: number | null;
                                absoluteChange: number | null;
                                percentChange: number | null;
                            };
                        };
                    }[];
                    coverage: {
                        complete: boolean;
                        current: {
                            fetchedRowCount: number;
                            totalRowCount: number;
                        };
                        previous: {
                            fetchedRowCount: number;
                            totalRowCount: number;
                        };
                    };
                    reportMetadata: {
                        hasLimitedData: boolean;
                        current: import("../../features/ga4/services/Ga4ReportNormalization").Ga4ReportMetadata;
                        previous: import("../../features/ga4/services/Ga4ReportNormalization").Ga4ReportMetadata;
                    };
                    quota: import("../../features/ga4/services/Ga4ReportNormalization").Ga4Quota | null;
                } | undefined;
            }) & {
                meta?: Record<string, unknown>;
            };
        })>;
        [projectAccess]: true;
    };
};
export declare const getGoogleAnalyticsMeasurementHealthTool: {
    name: string;
    config: {
        title: string;
        description: string;
        inputSchema: z.ZodObject<{
            projectId: z.ZodString;
        }, z.core.$strict>;
        outputSchema: z.ZodObject<{
            status: z.ZodEnum<{
                error: "error";
                ok: "ok";
            }>;
            error: z.ZodOptional<z.ZodObject<{
                code: z.ZodString;
                message: z.ZodString;
                retryAfterSeconds: z.ZodOptional<z.ZodNullable<z.ZodNumber>>;
                actionUrl: z.ZodOptional<z.ZodString>;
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
                status: "ok";
                source: {
                    provider: "google_analytics_admin";
                    propertyId: string;
                    propertyDisplayName: string;
                };
                summary: {
                    dataStreamCount: number;
                    webStreamCount: number;
                    keyEventCount: number;
                    customDimensionCount: number;
                    customMetricCount: number;
                    issueCount: number;
                };
                issues: string[];
                webStreams: {
                    streamId: string;
                    displayName: string;
                    measurementId: string | null;
                    defaultUri: string | null;
                    createTime: string | null;
                    updateTime: string | null;
                    enhancedMeasurement: {
                        streamEnabled: boolean;
                        scrollsEnabled: boolean;
                        outboundClicksEnabled: boolean;
                        siteSearchEnabled: boolean;
                        videoEngagementEnabled: boolean;
                        fileDownloadsEnabled: boolean;
                        pageChangesEnabled: boolean;
                        formInteractionsEnabled: boolean;
                        searchQueryParameter: string;
                        uriQueryParameter: string;
                    };
                }[];
                otherStreams: {
                    streamId: string;
                    type: string;
                    displayName: string;
                }[];
                keyEvents: {
                    eventName: string;
                    createTime?: string | undefined;
                    deletable?: boolean | undefined;
                    custom?: boolean | undefined;
                    countingMethod: string;
                    defaultValue?: {
                        numericValue: number;
                        currencyCode: string;
                    } | undefined;
                }[];
                customDefinitions: {
                    dimensions: {
                        parameterName: string;
                        displayName: string;
                        description: string;
                        scope: string;
                        disallowAdsPersonalization: boolean;
                    }[];
                    metrics: {
                        parameterName: string;
                        displayName: string;
                        description: string;
                        measurementUnit: string;
                        scope: string;
                        restrictedMetricType: string[];
                    }[];
                };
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
                readonly status: "error";
                readonly error: {
                    readonly code: string;
                    readonly message: string;
                    readonly retryAfterSeconds: number | null | undefined;
                    readonly actionUrl: string | undefined;
                };
            } & {
                meta?: Record<string, unknown>;
            };
        })>;
        [projectAccess]: true;
    };
};
