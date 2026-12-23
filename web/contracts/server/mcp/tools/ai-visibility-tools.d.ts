import { z } from "zod";
export declare const generateAiVisibilityPromptsTool: {
    name: string;
    config: {
        title: string;
        description: string;
        inputSchema: {
            projectId: z.ZodString;
            topic: z.ZodOptional<z.ZodString>;
            excludePrompts: z.ZodDefault<z.ZodArray<z.ZodString>>;
            locationCode: z.ZodNumber;
            languageCode: z.ZodString;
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
                error: "error";
                success: "success";
            }>;
            data: z.ZodOptional<z.ZodObject<{
                topic: z.ZodString;
                prompts: z.ZodArray<z.ZodString>;
            }, z.core.$loose>>;
            code: z.ZodOptional<z.ZodString>;
            message: z.ZodOptional<z.ZodString>;
            recovery: z.ZodOptional<z.ZodString>;
            runId: z.ZodOptional<z.ZodString>;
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
            topic?: string | undefined;
            excludePrompts: string[];
            locationCode: number;
            languageCode: string;
        } & {
            projectId: string;
        }, toolContext: import("@/server/mcp/context").ToolContext): Promise<{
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
            structuredContent: {
                readonly status: "error";
                readonly code: string;
                readonly message: string;
                readonly recovery: string;
                readonly runId?: string | undefined;
            } & {
                meta?: Record<string, unknown>;
            };
            isError: boolean;
        } | ({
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
                readonly status: "success";
                readonly data: {
                    [x: string]: unknown;
                    topic: string;
                    prompts: string[];
                };
            } & {
                meta?: Record<string, unknown>;
            };
        })>;
        [projectAccess]: true;
    };
};
export declare const completeAiResearchSetupTool: {
    name: string;
    config: {
        title: string;
        description: string;
        inputSchema: {
            projectId: z.ZodString;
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
                error: "error";
                success: "success";
            }>;
            data: z.ZodOptional<z.ZodObject<{
                keywords: z.ZodArray<z.ZodString>;
                status: z.ZodEnum<{
                    failed: "failed";
                    none: "none";
                    ready: "ready";
                    review: "review";
                    running: "running";
                }>;
                review: z.ZodNullable<z.ZodObject<{}, z.core.$loose>>;
            }, z.core.$loose>>;
            code: z.ZodOptional<z.ZodString>;
            message: z.ZodOptional<z.ZodString>;
            recovery: z.ZodOptional<z.ZodString>;
            runId: z.ZodOptional<z.ZodString>;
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
        } & {
            projectId: string;
        }, toolContext: import("@/server/mcp/context").ToolContext): Promise<{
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
            structuredContent: {
                readonly status: "error";
                readonly code: string;
                readonly message: string;
                readonly recovery: string;
                readonly runId?: string | undefined;
            } & {
                meta?: Record<string, unknown>;
            };
            isError: boolean;
        } | ({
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
                readonly status: "success";
                readonly data: {
                    [x: string]: unknown;
                    keywords: string[];
                    status: "failed" | "none" | "ready" | "review" | "running";
                    review: {
                        [x: string]: unknown;
                    } | null;
                };
            } & {
                meta?: Record<string, unknown>;
            };
        })>;
        [projectAccess]: true;
    };
};
export declare const researchAiVisibilityPromptsTool: {
    name: string;
    config: {
        title: string;
        description: string;
        inputSchema: {
            projectId: z.ZodString;
            poll: z.ZodOptional<z.ZodBoolean>;
            keyword: z.ZodString;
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
                error: "error";
                success: "success";
            }>;
            data: z.ZodOptional<z.ZodObject<{
                running: z.ZodBoolean;
                stage: z.ZodOptional<z.ZodEnum<typeof import("@/shared/ai-visibility").PromptResearchStage>>;
                partial: z.ZodBoolean;
                keyword: z.ZodString;
                prompts: z.ZodArray<z.ZodObject<{
                    text: z.ZodString;
                    variants: z.ZodArray<z.ZodString>;
                    sources: z.ZodArray<z.ZodObject<{
                        domain: z.ZodString;
                        url: z.ZodString;
                        title: z.ZodNullable<z.ZodString>;
                        own: z.ZodBoolean;
                    }, z.core.$loose>>;
                    ownDomainCited: z.ZodBoolean;
                    brandMentioned: z.ZodBoolean;
                    tracked: z.ZodBoolean;
                }, z.core.$loose>>;
            }, z.core.$loose>>;
            code: z.ZodOptional<z.ZodString>;
            message: z.ZodOptional<z.ZodString>;
            recovery: z.ZodOptional<z.ZodString>;
            runId: z.ZodOptional<z.ZodString>;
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
            poll?: boolean | undefined;
            keyword: string;
        } & {
            projectId: string;
        }, toolContext: import("@/server/mcp/context").ToolContext): Promise<{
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
            structuredContent: {
                readonly status: "error";
                readonly code: string;
                readonly message: string;
                readonly recovery: string;
                readonly runId?: string | undefined;
            } & {
                meta?: Record<string, unknown>;
            };
            isError: boolean;
        } | ({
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
                readonly status: "success";
                readonly data: {
                    [x: string]: unknown;
                    running: boolean;
                    stage?: import("@/shared/ai-visibility").PromptResearchStage | undefined;
                    partial: boolean;
                    keyword: string;
                    prompts: {
                        [x: string]: unknown;
                        text: string;
                        variants: string[];
                        sources: {
                            [x: string]: unknown;
                            domain: string;
                            url: string;
                            title: string | null;
                            own: boolean;
                        }[];
                        ownDomainCited: boolean;
                        brandMentioned: boolean;
                        tracked: boolean;
                    }[];
                };
            } & {
                meta?: Record<string, unknown>;
            };
        })>;
        [projectAccess]: true;
    };
};
export declare const getAiVisibilityTrackerTool: {
    name: string;
    config: {
        title: string;
        description: string;
        inputSchema: {
            projectId: z.ZodString;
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
                error: "error";
                success: "success";
            }>;
            data: z.ZodOptional<z.ZodObject<{
                configured: z.ZodBoolean;
                providerConfigured: z.ZodBoolean;
                tracker: z.ZodNullable<z.ZodObject<{
                    id: z.ZodString;
                    projectId: z.ZodString;
                    enabled: z.ZodBoolean;
                    locationCode: z.ZodNumber;
                    languageCode: z.ZodString;
                    scheduleInterval: z.ZodString;
                    nextCheckAt: z.ZodNullable<z.ZodString>;
                    lastSkipReason: z.ZodNullable<z.ZodString>;
                    createdAt: z.ZodString;
                }, z.core.$loose>>;
                topics: z.ZodArray<z.ZodString>;
                prompts: z.ZodArray<z.ZodObject<{
                    id: z.ZodString;
                    text: z.ZodString;
                    topic: z.ZodString;
                    paused: z.ZodBoolean;
                    archived: z.ZodBoolean;
                    branded: z.ZodBoolean;
                    hasResults: z.ZodBoolean;
                }, z.core.$loose>>;
                brands: z.ZodArray<z.ZodObject<{
                    name: z.ZodString;
                    domain: z.ZodString;
                    own: z.ZodBoolean;
                }, z.core.$loose>>;
                engines: z.ZodArray<z.ZodEnum<{
                    chatgpt: "chatgpt";
                    claude: "claude";
                    gemini: "gemini";
                    google_ai_mode: "google_ai_mode";
                    google_ai_overview: "google_ai_overview";
                    perplexity: "perplexity";
                }>>;
                capabilities: z.ZodArray<z.ZodObject<{
                    engine: z.ZodEnum<{
                        chatgpt: "chatgpt";
                        claude: "claude";
                        gemini: "gemini";
                        google_ai_mode: "google_ai_mode";
                        google_ai_overview: "google_ai_overview";
                        perplexity: "perplexity";
                    }>;
                    label: z.ZodString;
                    unsupportedLocationCodes: z.ZodArray<z.ZodNumber>;
                    maxPromptLength: z.ZodNumber;
                    note: z.ZodString;
                    modelApi: z.ZodBoolean;
                }, z.core.$loose>>;
                recentRuns: z.ZodArray<z.ZodObject<{
                    expected: z.ZodNumber;
                    completed: z.ZodNumber;
                    failed: z.ZodNumber;
                    pending: z.ZodNumber;
                    id: z.ZodString;
                    failureNotice: z.ZodNullable<z.ZodObject<{
                        title: z.ZodString;
                        detail: z.ZodString;
                    }, z.core.$loose>>;
                    status: z.ZodEnum<{
                        completed: "completed";
                        failed: "failed";
                        partial: "partial";
                        queued: "queued";
                        running: "running";
                    }>;
                    trigger: z.ZodEnum<{
                        baseline: "baseline";
                        manual: "manual";
                        scheduled: "scheduled";
                    }>;
                    createdAt: z.ZodString;
                    completedAt: z.ZodNullable<z.ZodString>;
                    pollAfterSeconds: z.ZodNumber;
                }, z.core.$loose>>;
            }, z.core.$loose>>;
            code: z.ZodOptional<z.ZodString>;
            message: z.ZodOptional<z.ZodString>;
            recovery: z.ZodOptional<z.ZodString>;
            runId: z.ZodOptional<z.ZodString>;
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
        } & {
            projectId: string;
        }, toolContext: import("@/server/mcp/context").ToolContext): Promise<{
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
            structuredContent: {
                readonly status: "error";
                readonly code: string;
                readonly message: string;
                readonly recovery: string;
                readonly runId?: string | undefined;
            } & {
                meta?: Record<string, unknown>;
            };
            isError: boolean;
        } | ({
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
                readonly status: "success";
                readonly data: {
                    [x: string]: unknown;
                    configured: boolean;
                    providerConfigured: boolean;
                    tracker: {
                        [x: string]: unknown;
                        id: string;
                        projectId: string;
                        enabled: boolean;
                        locationCode: number;
                        languageCode: string;
                        scheduleInterval: string;
                        nextCheckAt: string | null;
                        lastSkipReason: string | null;
                        createdAt: string;
                    } | null;
                    topics: string[];
                    prompts: {
                        [x: string]: unknown;
                        id: string;
                        text: string;
                        topic: string;
                        paused: boolean;
                        archived: boolean;
                        branded: boolean;
                        hasResults: boolean;
                    }[];
                    brands: {
                        [x: string]: unknown;
                        name: string;
                        domain: string;
                        own: boolean;
                    }[];
                    engines: ("chatgpt" | "claude" | "gemini" | "google_ai_mode" | "google_ai_overview" | "perplexity")[];
                    capabilities: {
                        [x: string]: unknown;
                        engine: "chatgpt" | "claude" | "gemini" | "google_ai_mode" | "google_ai_overview" | "perplexity";
                        label: string;
                        unsupportedLocationCodes: number[];
                        maxPromptLength: number;
                        note: string;
                        modelApi: boolean;
                    }[];
                    recentRuns: {
                        [x: string]: unknown;
                        expected: number;
                        completed: number;
                        failed: number;
                        pending: number;
                        id: string;
                        failureNotice: {
                            [x: string]: unknown;
                            title: string;
                            detail: string;
                        } | null;
                        status: "completed" | "failed" | "partial" | "queued" | "running";
                        trigger: "baseline" | "manual" | "scheduled";
                        createdAt: string;
                        completedAt: string | null;
                        pollAfterSeconds: number;
                    }[];
                };
            } & {
                meta?: Record<string, unknown>;
            };
        })>;
        [projectAccess]: true;
    };
};
export declare const saveAiVisibilityTrackerTool: {
    name: string;
    config: {
        title: string;
        description: string;
        inputSchema: {
            projectId: z.ZodString;
            engines: z.ZodOptional<z.ZodArray<z.ZodEnum<{
                chatgpt: "chatgpt";
                claude: "claude";
                gemini: "gemini";
                google_ai_mode: "google_ai_mode";
                google_ai_overview: "google_ai_overview";
                perplexity: "perplexity";
            }>>>;
            locationCode: z.ZodOptional<z.ZodNumber>;
            languageCode: z.ZodOptional<z.ZodString>;
            prompts: z.ZodOptional<z.ZodArray<z.ZodObject<{
                id: z.ZodOptional<z.ZodString>;
                text: z.ZodString;
                topic: z.ZodOptional<z.ZodString>;
                paused: z.ZodOptional<z.ZodBoolean>;
            }, z.core.$strip>>>;
            archivePromptIds: z.ZodOptional<z.ZodArray<z.ZodString>>;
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
                error: "error";
                success: "success";
            }>;
            data: z.ZodOptional<z.ZodObject<{
                state: z.ZodObject<{
                    configured: z.ZodBoolean;
                    providerConfigured: z.ZodBoolean;
                    tracker: z.ZodNullable<z.ZodObject<{
                        id: z.ZodString;
                        projectId: z.ZodString;
                        enabled: z.ZodBoolean;
                        locationCode: z.ZodNumber;
                        languageCode: z.ZodString;
                        scheduleInterval: z.ZodString;
                        nextCheckAt: z.ZodNullable<z.ZodString>;
                        lastSkipReason: z.ZodNullable<z.ZodString>;
                        createdAt: z.ZodString;
                    }, z.core.$loose>>;
                    topics: z.ZodArray<z.ZodString>;
                    prompts: z.ZodArray<z.ZodObject<{
                        id: z.ZodString;
                        text: z.ZodString;
                        topic: z.ZodString;
                        paused: z.ZodBoolean;
                        archived: z.ZodBoolean;
                        branded: z.ZodBoolean;
                        hasResults: z.ZodBoolean;
                    }, z.core.$loose>>;
                    brands: z.ZodArray<z.ZodObject<{
                        name: z.ZodString;
                        domain: z.ZodString;
                        own: z.ZodBoolean;
                    }, z.core.$loose>>;
                    engines: z.ZodArray<z.ZodEnum<{
                        chatgpt: "chatgpt";
                        claude: "claude";
                        gemini: "gemini";
                        google_ai_mode: "google_ai_mode";
                        google_ai_overview: "google_ai_overview";
                        perplexity: "perplexity";
                    }>>;
                    capabilities: z.ZodArray<z.ZodObject<{
                        engine: z.ZodEnum<{
                            chatgpt: "chatgpt";
                            claude: "claude";
                            gemini: "gemini";
                            google_ai_mode: "google_ai_mode";
                            google_ai_overview: "google_ai_overview";
                            perplexity: "perplexity";
                        }>;
                        label: z.ZodString;
                        unsupportedLocationCodes: z.ZodArray<z.ZodNumber>;
                        maxPromptLength: z.ZodNumber;
                        note: z.ZodString;
                        modelApi: z.ZodBoolean;
                    }, z.core.$loose>>;
                    recentRuns: z.ZodArray<z.ZodObject<{
                        expected: z.ZodNumber;
                        completed: z.ZodNumber;
                        failed: z.ZodNumber;
                        pending: z.ZodNumber;
                        id: z.ZodString;
                        failureNotice: z.ZodNullable<z.ZodObject<{
                            title: z.ZodString;
                            detail: z.ZodString;
                        }, z.core.$loose>>;
                        status: z.ZodEnum<{
                            completed: "completed";
                            failed: "failed";
                            partial: "partial";
                            queued: "queued";
                            running: "running";
                        }>;
                        trigger: z.ZodEnum<{
                            baseline: "baseline";
                            manual: "manual";
                            scheduled: "scheduled";
                        }>;
                        createdAt: z.ZodString;
                        completedAt: z.ZodNullable<z.ZodString>;
                        pollAfterSeconds: z.ZodNumber;
                    }, z.core.$loose>>;
                }, z.core.$loose>;
                created: z.ZodNumber;
                updated: z.ZodNumber;
                skipped: z.ZodNumber;
            }, z.core.$loose>>;
            code: z.ZodOptional<z.ZodString>;
            message: z.ZodOptional<z.ZodString>;
            recovery: z.ZodOptional<z.ZodString>;
            runId: z.ZodOptional<z.ZodString>;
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
            engines?: ("chatgpt" | "claude" | "gemini" | "google_ai_mode" | "google_ai_overview" | "perplexity")[] | undefined;
            locationCode?: number | undefined;
            languageCode?: string | undefined;
            prompts?: {
                id?: string | undefined;
                text: string;
                topic?: string | undefined;
                paused?: boolean | undefined;
            }[] | undefined;
            archivePromptIds?: string[] | undefined;
        } & {
            projectId: string;
        }, toolContext: import("@/server/mcp/context").ToolContext): Promise<{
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
            structuredContent: {
                readonly status: "error";
                readonly code: string;
                readonly message: string;
                readonly recovery: string;
                readonly runId?: string | undefined;
            } & {
                meta?: Record<string, unknown>;
            };
            isError: boolean;
        } | ({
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
                readonly status: "success";
                readonly data: {
                    [x: string]: unknown;
                    state: {
                        [x: string]: unknown;
                        configured: boolean;
                        providerConfigured: boolean;
                        tracker: {
                            [x: string]: unknown;
                            id: string;
                            projectId: string;
                            enabled: boolean;
                            locationCode: number;
                            languageCode: string;
                            scheduleInterval: string;
                            nextCheckAt: string | null;
                            lastSkipReason: string | null;
                            createdAt: string;
                        } | null;
                        topics: string[];
                        prompts: {
                            [x: string]: unknown;
                            id: string;
                            text: string;
                            topic: string;
                            paused: boolean;
                            archived: boolean;
                            branded: boolean;
                            hasResults: boolean;
                        }[];
                        brands: {
                            [x: string]: unknown;
                            name: string;
                            domain: string;
                            own: boolean;
                        }[];
                        engines: ("chatgpt" | "claude" | "gemini" | "google_ai_mode" | "google_ai_overview" | "perplexity")[];
                        capabilities: {
                            [x: string]: unknown;
                            engine: "chatgpt" | "claude" | "gemini" | "google_ai_mode" | "google_ai_overview" | "perplexity";
                            label: string;
                            unsupportedLocationCodes: number[];
                            maxPromptLength: number;
                            note: string;
                            modelApi: boolean;
                        }[];
                        recentRuns: {
                            [x: string]: unknown;
                            expected: number;
                            completed: number;
                            failed: number;
                            pending: number;
                            id: string;
                            failureNotice: {
                                [x: string]: unknown;
                                title: string;
                                detail: string;
                            } | null;
                            status: "completed" | "failed" | "partial" | "queued" | "running";
                            trigger: "baseline" | "manual" | "scheduled";
                            createdAt: string;
                            completedAt: string | null;
                            pollAfterSeconds: number;
                        }[];
                    };
                    created: number;
                    updated: number;
                    skipped: number;
                };
            } & {
                meta?: Record<string, unknown>;
            };
        })>;
        [projectAccess]: true;
    };
};
export declare const estimateAiVisibilityCostTool: {
    name: string;
    config: {
        title: string;
        description: string;
        inputSchema: {
            projectId: z.ZodString;
            scheduleInterval: z.ZodOptional<z.ZodEnum<{
                daily: "daily";
                monthly: "monthly";
                weekly: "weekly";
            }>>;
            patch: z.ZodOptional<z.ZodObject<{
                engines: z.ZodOptional<z.ZodArray<z.ZodEnum<{
                    chatgpt: "chatgpt";
                    claude: "claude";
                    gemini: "gemini";
                    google_ai_mode: "google_ai_mode";
                    google_ai_overview: "google_ai_overview";
                    perplexity: "perplexity";
                }>>>;
                locationCode: z.ZodOptional<z.ZodNumber>;
                languageCode: z.ZodOptional<z.ZodString>;
                prompts: z.ZodOptional<z.ZodArray<z.ZodObject<{
                    id: z.ZodOptional<z.ZodString>;
                    text: z.ZodString;
                    topic: z.ZodOptional<z.ZodString>;
                    paused: z.ZodOptional<z.ZodBoolean>;
                }, z.core.$strip>>>;
                archivePromptIds: z.ZodOptional<z.ZodArray<z.ZodString>>;
            }, z.core.$strip>>;
            promptIds: z.ZodOptional<z.ZodArray<z.ZodString>>;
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
                error: "error";
                success: "success";
            }>;
            data: z.ZodOptional<z.ZodObject<{
                promptCount: z.ZodNumber;
                engineCount: z.ZodNumber;
                observations: z.ZodNumber;
                providerCostUsd: z.ZodNumber;
                costUsd: z.ZodNumber;
                costCredits: z.ZodNumber;
                runNowCostUsd: z.ZodNumber;
                baselineCostUsd: z.ZodNullable<z.ZodNumber>;
                runNowCostCredits: z.ZodNumber;
                scheduleInterval: z.ZodString;
                checksPerMonth: z.ZodNumber;
                monthlyCostUsd: z.ZodNumber;
                currency: z.ZodLiteral<"USD">;
                warnings: z.ZodArray<z.ZodString>;
            }, z.core.$loose>>;
            code: z.ZodOptional<z.ZodString>;
            message: z.ZodOptional<z.ZodString>;
            recovery: z.ZodOptional<z.ZodString>;
            runId: z.ZodOptional<z.ZodString>;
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
            scheduleInterval?: "daily" | "monthly" | "weekly" | undefined;
            patch?: {
                engines?: ("chatgpt" | "claude" | "gemini" | "google_ai_mode" | "google_ai_overview" | "perplexity")[] | undefined;
                locationCode?: number | undefined;
                languageCode?: string | undefined;
                prompts?: {
                    id?: string | undefined;
                    text: string;
                    topic?: string | undefined;
                    paused?: boolean | undefined;
                }[] | undefined;
                archivePromptIds?: string[] | undefined;
            } | undefined;
            promptIds?: string[] | undefined;
        } & {
            projectId: string;
        }, toolContext: import("@/server/mcp/context").ToolContext): Promise<{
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
            structuredContent: {
                readonly status: "error";
                readonly code: string;
                readonly message: string;
                readonly recovery: string;
                readonly runId?: string | undefined;
            } & {
                meta?: Record<string, unknown>;
            };
            isError: boolean;
        } | ({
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
                readonly status: "success";
                readonly data: {
                    [x: string]: unknown;
                    promptCount: number;
                    engineCount: number;
                    observations: number;
                    providerCostUsd: number;
                    costUsd: number;
                    costCredits: number;
                    runNowCostUsd: number;
                    baselineCostUsd: number | null;
                    runNowCostCredits: number;
                    scheduleInterval: string;
                    checksPerMonth: number;
                    monthlyCostUsd: number;
                    currency: "USD";
                    warnings: string[];
                };
            } & {
                meta?: Record<string, unknown>;
            };
        })>;
        [projectAccess]: true;
    };
};
export declare const setAiVisibilityScheduleTool: {
    name: string;
    config: {
        title: string;
        description: string;
        inputSchema: {
            projectId: z.ZodString;
            enabled: z.ZodBoolean;
            maxBaselineCostUsd: z.ZodOptional<z.ZodNumber>;
            scheduleInterval: z.ZodOptional<z.ZodEnum<{
                daily: "daily";
                monthly: "monthly";
                weekly: "weekly";
            }>>;
            scheduleTime: z.ZodOptional<z.ZodObject<{
                weekday: z.ZodOptional<z.ZodNumber>;
                hour: z.ZodNumber;
                minute: z.ZodNumber;
                timeZone: z.ZodOptional<z.ZodString>;
            }, z.core.$strip>>;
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
                error: "error";
                success: "success";
            }>;
            data: z.ZodOptional<z.ZodObject<{
                state: z.ZodObject<{
                    configured: z.ZodBoolean;
                    providerConfigured: z.ZodBoolean;
                    tracker: z.ZodNullable<z.ZodObject<{
                        id: z.ZodString;
                        projectId: z.ZodString;
                        enabled: z.ZodBoolean;
                        locationCode: z.ZodNumber;
                        languageCode: z.ZodString;
                        scheduleInterval: z.ZodString;
                        nextCheckAt: z.ZodNullable<z.ZodString>;
                        lastSkipReason: z.ZodNullable<z.ZodString>;
                        createdAt: z.ZodString;
                    }, z.core.$loose>>;
                    topics: z.ZodArray<z.ZodString>;
                    prompts: z.ZodArray<z.ZodObject<{
                        id: z.ZodString;
                        text: z.ZodString;
                        topic: z.ZodString;
                        paused: z.ZodBoolean;
                        archived: z.ZodBoolean;
                        branded: z.ZodBoolean;
                        hasResults: z.ZodBoolean;
                    }, z.core.$loose>>;
                    brands: z.ZodArray<z.ZodObject<{
                        name: z.ZodString;
                        domain: z.ZodString;
                        own: z.ZodBoolean;
                    }, z.core.$loose>>;
                    engines: z.ZodArray<z.ZodEnum<{
                        chatgpt: "chatgpt";
                        claude: "claude";
                        gemini: "gemini";
                        google_ai_mode: "google_ai_mode";
                        google_ai_overview: "google_ai_overview";
                        perplexity: "perplexity";
                    }>>;
                    capabilities: z.ZodArray<z.ZodObject<{
                        engine: z.ZodEnum<{
                            chatgpt: "chatgpt";
                            claude: "claude";
                            gemini: "gemini";
                            google_ai_mode: "google_ai_mode";
                            google_ai_overview: "google_ai_overview";
                            perplexity: "perplexity";
                        }>;
                        label: z.ZodString;
                        unsupportedLocationCodes: z.ZodArray<z.ZodNumber>;
                        maxPromptLength: z.ZodNumber;
                        note: z.ZodString;
                        modelApi: z.ZodBoolean;
                    }, z.core.$loose>>;
                    recentRuns: z.ZodArray<z.ZodObject<{
                        expected: z.ZodNumber;
                        completed: z.ZodNumber;
                        failed: z.ZodNumber;
                        pending: z.ZodNumber;
                        id: z.ZodString;
                        failureNotice: z.ZodNullable<z.ZodObject<{
                            title: z.ZodString;
                            detail: z.ZodString;
                        }, z.core.$loose>>;
                        status: z.ZodEnum<{
                            completed: "completed";
                            failed: "failed";
                            partial: "partial";
                            queued: "queued";
                            running: "running";
                        }>;
                        trigger: z.ZodEnum<{
                            baseline: "baseline";
                            manual: "manual";
                            scheduled: "scheduled";
                        }>;
                        createdAt: z.ZodString;
                        completedAt: z.ZodNullable<z.ZodString>;
                        pollAfterSeconds: z.ZodNumber;
                    }, z.core.$loose>>;
                }, z.core.$loose>;
                run: z.ZodNullable<z.ZodObject<{
                    expected: z.ZodNumber;
                    completed: z.ZodNumber;
                    failed: z.ZodNumber;
                    pending: z.ZodNumber;
                    id: z.ZodString;
                    failureNotice: z.ZodNullable<z.ZodObject<{
                        title: z.ZodString;
                        detail: z.ZodString;
                    }, z.core.$loose>>;
                    status: z.ZodEnum<{
                        completed: "completed";
                        failed: "failed";
                        partial: "partial";
                        queued: "queued";
                        running: "running";
                    }>;
                    trigger: z.ZodEnum<{
                        baseline: "baseline";
                        manual: "manual";
                        scheduled: "scheduled";
                    }>;
                    createdAt: z.ZodString;
                    completedAt: z.ZodNullable<z.ZodString>;
                    pollAfterSeconds: z.ZodNumber;
                }, z.core.$loose>>;
            }, z.core.$loose>>;
            code: z.ZodOptional<z.ZodString>;
            message: z.ZodOptional<z.ZodString>;
            recovery: z.ZodOptional<z.ZodString>;
            runId: z.ZodOptional<z.ZodString>;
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
            enabled: boolean;
            maxBaselineCostUsd?: number | undefined;
            scheduleInterval?: "daily" | "monthly" | "weekly" | undefined;
            scheduleTime?: {
                weekday?: number | undefined;
                hour: number;
                minute: number;
                timeZone?: string | undefined;
            } | undefined;
        } & {
            projectId: string;
        }, toolContext: import("@/server/mcp/context").ToolContext): Promise<{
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
            structuredContent: {
                readonly status: "error";
                readonly code: string;
                readonly message: string;
                readonly recovery: string;
                readonly runId?: string | undefined;
            } & {
                meta?: Record<string, unknown>;
            };
            isError: boolean;
        } | ({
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
                readonly status: "success";
                readonly data: {
                    [x: string]: unknown;
                    state: {
                        [x: string]: unknown;
                        configured: boolean;
                        providerConfigured: boolean;
                        tracker: {
                            [x: string]: unknown;
                            id: string;
                            projectId: string;
                            enabled: boolean;
                            locationCode: number;
                            languageCode: string;
                            scheduleInterval: string;
                            nextCheckAt: string | null;
                            lastSkipReason: string | null;
                            createdAt: string;
                        } | null;
                        topics: string[];
                        prompts: {
                            [x: string]: unknown;
                            id: string;
                            text: string;
                            topic: string;
                            paused: boolean;
                            archived: boolean;
                            branded: boolean;
                            hasResults: boolean;
                        }[];
                        brands: {
                            [x: string]: unknown;
                            name: string;
                            domain: string;
                            own: boolean;
                        }[];
                        engines: ("chatgpt" | "claude" | "gemini" | "google_ai_mode" | "google_ai_overview" | "perplexity")[];
                        capabilities: {
                            [x: string]: unknown;
                            engine: "chatgpt" | "claude" | "gemini" | "google_ai_mode" | "google_ai_overview" | "perplexity";
                            label: string;
                            unsupportedLocationCodes: number[];
                            maxPromptLength: number;
                            note: string;
                            modelApi: boolean;
                        }[];
                        recentRuns: {
                            [x: string]: unknown;
                            expected: number;
                            completed: number;
                            failed: number;
                            pending: number;
                            id: string;
                            failureNotice: {
                                [x: string]: unknown;
                                title: string;
                                detail: string;
                            } | null;
                            status: "completed" | "failed" | "partial" | "queued" | "running";
                            trigger: "baseline" | "manual" | "scheduled";
                            createdAt: string;
                            completedAt: string | null;
                            pollAfterSeconds: number;
                        }[];
                    };
                    run: {
                        [x: string]: unknown;
                        expected: number;
                        completed: number;
                        failed: number;
                        pending: number;
                        id: string;
                        failureNotice: {
                            [x: string]: unknown;
                            title: string;
                            detail: string;
                        } | null;
                        status: "completed" | "failed" | "partial" | "queued" | "running";
                        trigger: "baseline" | "manual" | "scheduled";
                        createdAt: string;
                        completedAt: string | null;
                        pollAfterSeconds: number;
                    } | null;
                };
            } & {
                meta?: Record<string, unknown>;
            };
        })>;
        [projectAccess]: true;
    };
};
export declare const runAiVisibilityCheckTool: {
    name: string;
    config: {
        title: string;
        description: string;
        inputSchema: {
            projectId: z.ZodString;
            maxCostUsd: z.ZodNumber;
            promptIds: z.ZodOptional<z.ZodArray<z.ZodString>>;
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
                error: "error";
                success: "success";
            }>;
            data: z.ZodOptional<z.ZodObject<{
                expected: z.ZodNumber;
                completed: z.ZodNumber;
                failed: z.ZodNumber;
                pending: z.ZodNumber;
                id: z.ZodString;
                failureNotice: z.ZodNullable<z.ZodObject<{
                    title: z.ZodString;
                    detail: z.ZodString;
                }, z.core.$loose>>;
                status: z.ZodEnum<{
                    completed: "completed";
                    failed: "failed";
                    partial: "partial";
                    queued: "queued";
                    running: "running";
                }>;
                trigger: z.ZodEnum<{
                    baseline: "baseline";
                    manual: "manual";
                    scheduled: "scheduled";
                }>;
                createdAt: z.ZodString;
                completedAt: z.ZodNullable<z.ZodString>;
                pollAfterSeconds: z.ZodNumber;
            }, z.core.$loose>>;
            code: z.ZodOptional<z.ZodString>;
            message: z.ZodOptional<z.ZodString>;
            recovery: z.ZodOptional<z.ZodString>;
            runId: z.ZodOptional<z.ZodString>;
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
            maxCostUsd: number;
            promptIds?: string[] | undefined;
        } & {
            projectId: string;
        }, toolContext: import("@/server/mcp/context").ToolContext): Promise<{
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
            structuredContent: {
                readonly status: "error";
                readonly code: string;
                readonly message: string;
                readonly recovery: string;
                readonly runId?: string | undefined;
            } & {
                meta?: Record<string, unknown>;
            };
            isError: boolean;
        } | ({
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
                readonly status: "success";
                readonly data: {
                    [x: string]: unknown;
                    expected: number;
                    completed: number;
                    failed: number;
                    pending: number;
                    id: string;
                    failureNotice: {
                        [x: string]: unknown;
                        title: string;
                        detail: string;
                    } | null;
                    status: "completed" | "failed" | "partial" | "queued" | "running";
                    trigger: "baseline" | "manual" | "scheduled";
                    createdAt: string;
                    completedAt: string | null;
                    pollAfterSeconds: number;
                };
            } & {
                meta?: Record<string, unknown>;
            };
        })>;
        [projectAccess]: true;
    };
};
export declare const getAiVisibilityRunTool: {
    name: string;
    config: {
        title: string;
        description: string;
        inputSchema: {
            projectId: z.ZodString;
            runId: z.ZodString;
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
                error: "error";
                success: "success";
            }>;
            data: z.ZodOptional<z.ZodObject<{
                expected: z.ZodNumber;
                completed: z.ZodNumber;
                failed: z.ZodNumber;
                pending: z.ZodNumber;
                id: z.ZodString;
                failureNotice: z.ZodNullable<z.ZodObject<{
                    title: z.ZodString;
                    detail: z.ZodString;
                }, z.core.$loose>>;
                status: z.ZodEnum<{
                    completed: "completed";
                    failed: "failed";
                    partial: "partial";
                    queued: "queued";
                    running: "running";
                }>;
                trigger: z.ZodEnum<{
                    baseline: "baseline";
                    manual: "manual";
                    scheduled: "scheduled";
                }>;
                createdAt: z.ZodString;
                completedAt: z.ZodNullable<z.ZodString>;
                pollAfterSeconds: z.ZodNumber;
            }, z.core.$loose>>;
            code: z.ZodOptional<z.ZodString>;
            message: z.ZodOptional<z.ZodString>;
            recovery: z.ZodOptional<z.ZodString>;
            runId: z.ZodOptional<z.ZodString>;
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
            runId: string;
        } & {
            projectId: string;
        }, toolContext: import("@/server/mcp/context").ToolContext): Promise<{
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
            structuredContent: {
                readonly status: "error";
                readonly code: string;
                readonly message: string;
                readonly recovery: string;
                readonly runId?: string | undefined;
            } & {
                meta?: Record<string, unknown>;
            };
            isError: boolean;
        } | ({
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
                readonly status: "success";
                readonly data: {
                    [x: string]: unknown;
                    expected: number;
                    completed: number;
                    failed: number;
                    pending: number;
                    id: string;
                    failureNotice: {
                        [x: string]: unknown;
                        title: string;
                        detail: string;
                    } | null;
                    status: "completed" | "failed" | "partial" | "queued" | "running";
                    trigger: "baseline" | "manual" | "scheduled";
                    createdAt: string;
                    completedAt: string | null;
                    pollAfterSeconds: number;
                };
            } & {
                meta?: Record<string, unknown>;
            };
        })>;
        [projectAccess]: true;
    };
};
export declare const getAiVisibilityResultsTool: {
    name: string;
    config: {
        title: string;
        description: string;
        inputSchema: {
            projectId: z.ZodString;
            runId: z.ZodOptional<z.ZodNullable<z.ZodString>>;
            topic: z.ZodOptional<z.ZodNullable<z.ZodString>>;
            engines: z.ZodOptional<z.ZodNullable<z.ZodArray<z.ZodEnum<{
                chatgpt: "chatgpt";
                claude: "claude";
                gemini: "gemini";
                google_ai_mode: "google_ai_mode";
                google_ai_overview: "google_ai_overview";
                perplexity: "perplexity";
            }>>>>;
            promptId: z.ZodOptional<z.ZodNullable<z.ZodString>>;
            includeHistory: z.ZodDefault<z.ZodBoolean>;
            competitorGap: z.ZodDefault<z.ZodBoolean>;
            branded: z.ZodDefault<z.ZodEnum<{
                all: "all";
                branded: "branded";
                neutral: "neutral";
            }>>;
            cursor: z.ZodOptional<z.ZodNullable<z.ZodString>>;
            limit: z.ZodDefault<z.ZodNumber>;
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
                error: "error";
                success: "success";
            }>;
            data: z.ZodOptional<z.ZodObject<{
                runId: z.ZodNullable<z.ZodString>;
                run: z.ZodNullable<z.ZodObject<{
                    expected: z.ZodNumber;
                    completed: z.ZodNumber;
                    failed: z.ZodNumber;
                    pending: z.ZodNumber;
                    id: z.ZodString;
                    failureNotice: z.ZodNullable<z.ZodObject<{
                        title: z.ZodString;
                        detail: z.ZodString;
                    }, z.core.$loose>>;
                    status: z.ZodEnum<{
                        completed: "completed";
                        failed: "failed";
                        partial: "partial";
                        queued: "queued";
                        running: "running";
                    }>;
                    trigger: z.ZodEnum<{
                        baseline: "baseline";
                        manual: "manual";
                        scheduled: "scheduled";
                    }>;
                    createdAt: z.ZodString;
                    completedAt: z.ZodNullable<z.ZodString>;
                    pollAfterSeconds: z.ZodNumber;
                }, z.core.$loose>>;
                rows: z.ZodArray<z.ZodObject<{
                    id: z.ZodString;
                    runId: z.ZodString;
                    promptId: z.ZodString;
                    prompt: z.ZodString;
                    topic: z.ZodString;
                    branded: z.ZodBoolean;
                    engine: z.ZodEnum<{
                        chatgpt: "chatgpt";
                        claude: "claude";
                        gemini: "gemini";
                        google_ai_mode: "google_ai_mode";
                        google_ai_overview: "google_ai_overview";
                        perplexity: "perplexity";
                    }>;
                    status: z.ZodEnum<{
                        completed: "completed";
                        failed: "failed";
                        pending: "pending";
                    }>;
                    brands: z.ZodArray<z.ZodObject<{
                        name: z.ZodString;
                        domain: z.ZodString;
                        own: z.ZodBoolean;
                        mentioned: z.ZodBoolean;
                        cited: z.ZodBoolean;
                        firstMention: z.ZodNullable<z.ZodNumber>;
                    }, z.core.$loose>>;
                    answerStatus: z.ZodNullable<z.ZodEnum<{
                        answered: "answered";
                        no_answer: "no_answer";
                    }>>;
                    citationCount: z.ZodNumber;
                    collectedAt: z.ZodNullable<z.ZodString>;
                    error: z.ZodNullable<z.ZodString>;
                }, z.core.$loose>>;
                totalCount: z.ZodNumber;
                nextCursor: z.ZodNullable<z.ZodString>;
                summaries: z.ZodArray<z.ZodObject<{
                    name: z.ZodString;
                    domain: z.ZodString;
                    own: z.ZodBoolean;
                    answers: z.ZodNumber;
                    mentions: z.ZodNumber;
                    citations: z.ZodNumber;
                    positionTotal: z.ZodNumber;
                    positionCount: z.ZodNumber;
                }, z.core.$loose>>;
                coverage: z.ZodObject<{
                    expected: z.ZodNumber;
                    completed: z.ZodNumber;
                    failed: z.ZodNumber;
                    pending: z.ZodNumber;
                    noAnswer: z.ZodNumber;
                }, z.core.$loose>;
                appliedFilters: z.ZodObject<{
                    topic: z.ZodOptional<z.ZodString>;
                    engines: z.ZodOptional<z.ZodArray<z.ZodEnum<{
                        chatgpt: "chatgpt";
                        claude: "claude";
                        gemini: "gemini";
                        google_ai_mode: "google_ai_mode";
                        google_ai_overview: "google_ai_overview";
                        perplexity: "perplexity";
                    }>>>;
                    competitorGap: z.ZodBoolean;
                    branded: z.ZodString;
                }, z.core.$loose>;
                truncated: z.ZodBoolean;
            }, z.core.$loose>>;
            code: z.ZodOptional<z.ZodString>;
            message: z.ZodOptional<z.ZodString>;
            recovery: z.ZodOptional<z.ZodString>;
            runId: z.ZodOptional<z.ZodString>;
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
            runId?: string | null | undefined;
            topic?: string | null | undefined;
            engines?: ("chatgpt" | "claude" | "gemini" | "google_ai_mode" | "google_ai_overview" | "perplexity")[] | null | undefined;
            promptId?: string | null | undefined;
            includeHistory: boolean;
            competitorGap: boolean;
            branded: "all" | "branded" | "neutral";
            cursor?: string | null | undefined;
            limit: number;
        } & {
            projectId: string;
        }, toolContext: import("@/server/mcp/context").ToolContext): Promise<{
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
            structuredContent: {
                readonly status: "error";
                readonly code: string;
                readonly message: string;
                readonly recovery: string;
                readonly runId?: string | undefined;
            } & {
                meta?: Record<string, unknown>;
            };
            isError: boolean;
        } | ({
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
                readonly status: "success";
                readonly data: {
                    [x: string]: unknown;
                    runId: string | null;
                    run: {
                        [x: string]: unknown;
                        expected: number;
                        completed: number;
                        failed: number;
                        pending: number;
                        id: string;
                        failureNotice: {
                            [x: string]: unknown;
                            title: string;
                            detail: string;
                        } | null;
                        status: "completed" | "failed" | "partial" | "queued" | "running";
                        trigger: "baseline" | "manual" | "scheduled";
                        createdAt: string;
                        completedAt: string | null;
                        pollAfterSeconds: number;
                    } | null;
                    rows: {
                        [x: string]: unknown;
                        id: string;
                        runId: string;
                        promptId: string;
                        prompt: string;
                        topic: string;
                        branded: boolean;
                        engine: "chatgpt" | "claude" | "gemini" | "google_ai_mode" | "google_ai_overview" | "perplexity";
                        status: "completed" | "failed" | "pending";
                        brands: {
                            [x: string]: unknown;
                            name: string;
                            domain: string;
                            own: boolean;
                            mentioned: boolean;
                            cited: boolean;
                            firstMention: number | null;
                        }[];
                        answerStatus: "answered" | "no_answer" | null;
                        citationCount: number;
                        collectedAt: string | null;
                        error: string | null;
                    }[];
                    totalCount: number;
                    nextCursor: string | null;
                    summaries: {
                        [x: string]: unknown;
                        name: string;
                        domain: string;
                        own: boolean;
                        answers: number;
                        mentions: number;
                        citations: number;
                        positionTotal: number;
                        positionCount: number;
                    }[];
                    coverage: {
                        [x: string]: unknown;
                        expected: number;
                        completed: number;
                        failed: number;
                        pending: number;
                        noAnswer: number;
                    };
                    appliedFilters: {
                        [x: string]: unknown;
                        topic?: string | undefined;
                        engines?: ("chatgpt" | "claude" | "gemini" | "google_ai_mode" | "google_ai_overview" | "perplexity")[] | undefined;
                        competitorGap: boolean;
                        branded: string;
                    };
                    truncated: boolean;
                };
            } & {
                meta?: Record<string, unknown>;
            };
        })>;
        [projectAccess]: true;
    };
};
export declare const getAiVisibilityAnswerTool: {
    name: string;
    config: {
        title: string;
        description: string;
        inputSchema: {
            projectId: z.ZodString;
            observationId: z.ZodString;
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
                error: "error";
                success: "success";
            }>;
            data: z.ZodOptional<z.ZodObject<{
                observation: z.ZodObject<{
                    id: z.ZodString;
                    runId: z.ZodString;
                    promptId: z.ZodString;
                    prompt: z.ZodString;
                    topic: z.ZodString;
                    branded: z.ZodBoolean;
                    engine: z.ZodEnum<{
                        chatgpt: "chatgpt";
                        claude: "claude";
                        gemini: "gemini";
                        google_ai_mode: "google_ai_mode";
                        google_ai_overview: "google_ai_overview";
                        perplexity: "perplexity";
                    }>;
                    status: z.ZodEnum<{
                        completed: "completed";
                        failed: "failed";
                        pending: "pending";
                    }>;
                    brands: z.ZodArray<z.ZodObject<{
                        name: z.ZodString;
                        domain: z.ZodString;
                        own: z.ZodBoolean;
                        mentioned: z.ZodBoolean;
                        cited: z.ZodBoolean;
                        firstMention: z.ZodNullable<z.ZodNumber>;
                    }, z.core.$loose>>;
                    answerStatus: z.ZodNullable<z.ZodEnum<{
                        answered: "answered";
                        no_answer: "no_answer";
                    }>>;
                    citationCount: z.ZodNumber;
                    collectedAt: z.ZodNullable<z.ZodString>;
                    error: z.ZodNullable<z.ZodString>;
                }, z.core.$loose>;
                answerText: z.ZodNullable<z.ZodString>;
                answerMarkdown: z.ZodNullable<z.ZodString>;
                sources: z.ZodArray<z.ZodObject<{
                    url: z.ZodString;
                    domain: z.ZodString;
                    title: z.ZodNullable<z.ZodString>;
                    position: z.ZodNumber;
                }, z.core.$loose>>;
                mentions: z.ZodArray<z.ZodObject<{
                    domain: z.ZodString;
                    spans: z.ZodArray<z.ZodObject<{
                        start: z.ZodNumber;
                        end: z.ZodNumber;
                    }, z.core.$loose>>;
                }, z.core.$loose>>;
                requestedLocationCode: z.ZodNumber;
                requestedLanguageCode: z.ZodString;
                truncated: z.ZodBoolean;
            }, z.core.$loose>>;
            code: z.ZodOptional<z.ZodString>;
            message: z.ZodOptional<z.ZodString>;
            recovery: z.ZodOptional<z.ZodString>;
            runId: z.ZodOptional<z.ZodString>;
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
            observationId: string;
        } & {
            projectId: string;
        }, toolContext: import("@/server/mcp/context").ToolContext): Promise<{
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
            structuredContent: {
                readonly status: "error";
                readonly code: string;
                readonly message: string;
                readonly recovery: string;
                readonly runId?: string | undefined;
            } & {
                meta?: Record<string, unknown>;
            };
            isError: boolean;
        } | ({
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
                readonly status: "success";
                readonly data: {
                    [x: string]: unknown;
                    observation: {
                        [x: string]: unknown;
                        id: string;
                        runId: string;
                        promptId: string;
                        prompt: string;
                        topic: string;
                        branded: boolean;
                        engine: "chatgpt" | "claude" | "gemini" | "google_ai_mode" | "google_ai_overview" | "perplexity";
                        status: "completed" | "failed" | "pending";
                        brands: {
                            [x: string]: unknown;
                            name: string;
                            domain: string;
                            own: boolean;
                            mentioned: boolean;
                            cited: boolean;
                            firstMention: number | null;
                        }[];
                        answerStatus: "answered" | "no_answer" | null;
                        citationCount: number;
                        collectedAt: string | null;
                        error: string | null;
                    };
                    answerText: string | null;
                    answerMarkdown: string | null;
                    sources: {
                        [x: string]: unknown;
                        url: string;
                        domain: string;
                        title: string | null;
                        position: number;
                    }[];
                    mentions: {
                        [x: string]: unknown;
                        domain: string;
                        spans: {
                            [x: string]: unknown;
                            start: number;
                            end: number;
                        }[];
                    }[];
                    requestedLocationCode: number;
                    requestedLanguageCode: string;
                    truncated: boolean;
                };
            } & {
                meta?: Record<string, unknown>;
            };
        })>;
        [projectAccess]: true;
    };
};
export declare const getAiVisibilitySourcesTool: {
    name: string;
    config: {
        title: string;
        description: string;
        inputSchema: {
            projectId: z.ZodString;
            runId: z.ZodOptional<z.ZodNullable<z.ZodString>>;
            topic: z.ZodOptional<z.ZodNullable<z.ZodString>>;
            engines: z.ZodOptional<z.ZodNullable<z.ZodArray<z.ZodEnum<{
                chatgpt: "chatgpt";
                claude: "claude";
                gemini: "gemini";
                google_ai_mode: "google_ai_mode";
                google_ai_overview: "google_ai_overview";
                perplexity: "perplexity";
            }>>>>;
            promptId: z.ZodOptional<z.ZodNullable<z.ZodString>>;
            includeHistory: z.ZodDefault<z.ZodBoolean>;
            competitorGap: z.ZodDefault<z.ZodBoolean>;
            branded: z.ZodDefault<z.ZodEnum<{
                all: "all";
                branded: "branded";
                neutral: "neutral";
            }>>;
            cursor: z.ZodOptional<z.ZodNullable<z.ZodString>>;
            limit: z.ZodDefault<z.ZodNumber>;
            groupBy: z.ZodDefault<z.ZodEnum<{
                domain: "domain";
                url: "url";
            }>>;
            ownership: z.ZodDefault<z.ZodEnum<{
                all: "all";
                competitor: "competitor";
                other: "other";
                own: "own";
            }>>;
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
                error: "error";
                success: "success";
            }>;
            data: z.ZodOptional<z.ZodObject<{
                runId: z.ZodNullable<z.ZodString>;
                rows: z.ZodArray<z.ZodObject<{
                    key: z.ZodString;
                    url: z.ZodNullable<z.ZodString>;
                    domain: z.ZodString;
                    title: z.ZodNullable<z.ZodString>;
                    ownership: z.ZodEnum<{
                        competitor: "competitor";
                        other: "other";
                        own: "own";
                    }>;
                    answerCount: z.ZodNumber;
                    promptCount: z.ZodNumber;
                    promptIds: z.ZodArray<z.ZodString>;
                    engines: z.ZodArray<z.ZodObject<{
                        engine: z.ZodEnum<{
                            chatgpt: "chatgpt";
                            claude: "claude";
                            gemini: "gemini";
                            google_ai_mode: "google_ai_mode";
                            google_ai_overview: "google_ai_overview";
                            perplexity: "perplexity";
                        }>;
                        answerCount: z.ZodNumber;
                    }, z.core.$loose>>;
                    observationIds: z.ZodArray<z.ZodString>;
                    truncated: z.ZodBoolean;
                }, z.core.$loose>>;
                totalCount: z.ZodNumber;
                nextCursor: z.ZodNullable<z.ZodString>;
                coverage: z.ZodObject<{
                    expected: z.ZodNumber;
                    completed: z.ZodNumber;
                    failed: z.ZodNumber;
                    pending: z.ZodNumber;
                    noAnswer: z.ZodNumber;
                }, z.core.$loose>;
                appliedFilters: z.ZodObject<{
                    topic: z.ZodOptional<z.ZodString>;
                    engines: z.ZodOptional<z.ZodArray<z.ZodEnum<{
                        chatgpt: "chatgpt";
                        claude: "claude";
                        gemini: "gemini";
                        google_ai_mode: "google_ai_mode";
                        google_ai_overview: "google_ai_overview";
                        perplexity: "perplexity";
                    }>>>;
                    competitorGap: z.ZodBoolean;
                    branded: z.ZodString;
                    ownership: z.ZodEnum<{
                        all: "all";
                        competitor: "competitor";
                        other: "other";
                        own: "own";
                    }>;
                }, z.core.$loose>;
                groupBy: z.ZodEnum<{
                    domain: "domain";
                    url: "url";
                }>;
                truncated: z.ZodBoolean;
            }, z.core.$loose>>;
            code: z.ZodOptional<z.ZodString>;
            message: z.ZodOptional<z.ZodString>;
            recovery: z.ZodOptional<z.ZodString>;
            runId: z.ZodOptional<z.ZodString>;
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
            runId?: string | null | undefined;
            topic?: string | null | undefined;
            engines?: ("chatgpt" | "claude" | "gemini" | "google_ai_mode" | "google_ai_overview" | "perplexity")[] | null | undefined;
            promptId?: string | null | undefined;
            includeHistory: boolean;
            competitorGap: boolean;
            branded: "all" | "branded" | "neutral";
            cursor?: string | null | undefined;
            limit: number;
            groupBy: "domain" | "url";
            ownership: "all" | "competitor" | "other" | "own";
        } & {
            projectId: string;
        }, toolContext: import("@/server/mcp/context").ToolContext): Promise<{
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
            structuredContent: {
                readonly status: "error";
                readonly code: string;
                readonly message: string;
                readonly recovery: string;
                readonly runId?: string | undefined;
            } & {
                meta?: Record<string, unknown>;
            };
            isError: boolean;
        } | ({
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
                readonly status: "success";
                readonly data: {
                    [x: string]: unknown;
                    runId: string | null;
                    rows: {
                        [x: string]: unknown;
                        key: string;
                        url: string | null;
                        domain: string;
                        title: string | null;
                        ownership: "competitor" | "other" | "own";
                        answerCount: number;
                        promptCount: number;
                        promptIds: string[];
                        engines: {
                            [x: string]: unknown;
                            engine: "chatgpt" | "claude" | "gemini" | "google_ai_mode" | "google_ai_overview" | "perplexity";
                            answerCount: number;
                        }[];
                        observationIds: string[];
                        truncated: boolean;
                    }[];
                    totalCount: number;
                    nextCursor: string | null;
                    coverage: {
                        [x: string]: unknown;
                        expected: number;
                        completed: number;
                        failed: number;
                        pending: number;
                        noAnswer: number;
                    };
                    appliedFilters: {
                        [x: string]: unknown;
                        topic?: string | undefined;
                        engines?: ("chatgpt" | "claude" | "gemini" | "google_ai_mode" | "google_ai_overview" | "perplexity")[] | undefined;
                        competitorGap: boolean;
                        branded: string;
                        ownership: "all" | "competitor" | "other" | "own";
                    };
                    groupBy: "domain" | "url";
                    truncated: boolean;
                };
            } & {
                meta?: Record<string, unknown>;
            };
        })>;
        [projectAccess]: true;
    };
};
export declare const getAiVisibilityTrendTool: {
    name: string;
    config: {
        title: string;
        description: string;
        inputSchema: {
            projectId: z.ZodString;
            days: z.ZodDefault<z.ZodUnion<readonly [z.ZodLiteral<7>, z.ZodLiteral<28>, z.ZodLiteral<90>]>>;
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
                error: "error";
                success: "success";
            }>;
            data: z.ZodOptional<z.ZodObject<{
                days: z.ZodNumber;
                comparison: z.ZodEnum<{
                    comparable: "comparable";
                    incomplete: "incomplete";
                    no_data: "no_data";
                    no_previous: "no_previous";
                    scope_changed: "scope_changed";
                }>;
                current: z.ZodObject<{
                    start: z.ZodString;
                    end: z.ZodString;
                    coverage: z.ZodObject<{
                        runs: z.ZodNumber;
                        expected: z.ZodNumber;
                        answered: z.ZodNumber;
                        noAnswer: z.ZodNumber;
                        failed: z.ZodNumber;
                    }, z.core.$loose>;
                }, z.core.$loose>;
                previous: z.ZodObject<{
                    start: z.ZodString;
                    end: z.ZodString;
                    coverage: z.ZodObject<{
                        runs: z.ZodNumber;
                        expected: z.ZodNumber;
                        answered: z.ZodNumber;
                        noAnswer: z.ZodNumber;
                        failed: z.ZodNumber;
                    }, z.core.$loose>;
                }, z.core.$loose>;
                mentions: z.ZodObject<{
                    current: z.ZodNullable<z.ZodNumber>;
                    previous: z.ZodNullable<z.ZodNumber>;
                    change: z.ZodNullable<z.ZodNumber>;
                    matchedCells: z.ZodNumber;
                    currentCells: z.ZodNumber;
                    previousCells: z.ZodNumber;
                }, z.core.$loose>;
                citations: z.ZodObject<{
                    current: z.ZodNullable<z.ZodNumber>;
                    previous: z.ZodNullable<z.ZodNumber>;
                    change: z.ZodNullable<z.ZodNumber>;
                    matchedCells: z.ZodNumber;
                    currentCells: z.ZodNumber;
                    previousCells: z.ZodNumber;
                }, z.core.$loose>;
                engines: z.ZodArray<z.ZodObject<{
                    engine: z.ZodEnum<{
                        chatgpt: "chatgpt";
                        claude: "claude";
                        gemini: "gemini";
                        google_ai_mode: "google_ai_mode";
                        google_ai_overview: "google_ai_overview";
                        perplexity: "perplexity";
                    }>;
                    mentions: z.ZodObject<{
                        current: z.ZodNullable<z.ZodNumber>;
                        previous: z.ZodNullable<z.ZodNumber>;
                        change: z.ZodNullable<z.ZodNumber>;
                        matchedCells: z.ZodNumber;
                        currentCells: z.ZodNumber;
                        previousCells: z.ZodNumber;
                    }, z.core.$loose>;
                    citations: z.ZodObject<{
                        current: z.ZodNullable<z.ZodNumber>;
                        previous: z.ZodNullable<z.ZodNumber>;
                        change: z.ZodNullable<z.ZodNumber>;
                        matchedCells: z.ZodNumber;
                        currentCells: z.ZodNumber;
                        previousCells: z.ZodNumber;
                    }, z.core.$loose>;
                }, z.core.$loose>>;
                runs: z.ZodArray<z.ZodObject<{
                    runId: z.ZodString;
                    createdAt: z.ZodString;
                    mentionRate: z.ZodNullable<z.ZodNumber>;
                    citationRate: z.ZodNullable<z.ZodNumber>;
                    coverage: z.ZodObject<{
                        runs: z.ZodNumber;
                        expected: z.ZodNumber;
                        answered: z.ZodNumber;
                        noAnswer: z.ZodNumber;
                        failed: z.ZodNumber;
                    }, z.core.$loose>;
                }, z.core.$loose>>;
            }, z.core.$loose>>;
            code: z.ZodOptional<z.ZodString>;
            message: z.ZodOptional<z.ZodString>;
            recovery: z.ZodOptional<z.ZodString>;
            runId: z.ZodOptional<z.ZodString>;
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
            days: 7 | 28 | 90;
        } & {
            projectId: string;
        }, toolContext: import("@/server/mcp/context").ToolContext): Promise<{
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
            structuredContent: {
                readonly status: "error";
                readonly code: string;
                readonly message: string;
                readonly recovery: string;
                readonly runId?: string | undefined;
            } & {
                meta?: Record<string, unknown>;
            };
            isError: boolean;
        } | ({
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
                readonly status: "success";
                readonly data: {
                    [x: string]: unknown;
                    days: number;
                    comparison: "comparable" | "incomplete" | "no_data" | "no_previous" | "scope_changed";
                    current: {
                        [x: string]: unknown;
                        start: string;
                        end: string;
                        coverage: {
                            [x: string]: unknown;
                            runs: number;
                            expected: number;
                            answered: number;
                            noAnswer: number;
                            failed: number;
                        };
                    };
                    previous: {
                        [x: string]: unknown;
                        start: string;
                        end: string;
                        coverage: {
                            [x: string]: unknown;
                            runs: number;
                            expected: number;
                            answered: number;
                            noAnswer: number;
                            failed: number;
                        };
                    };
                    mentions: {
                        [x: string]: unknown;
                        current: number | null;
                        previous: number | null;
                        change: number | null;
                        matchedCells: number;
                        currentCells: number;
                        previousCells: number;
                    };
                    citations: {
                        [x: string]: unknown;
                        current: number | null;
                        previous: number | null;
                        change: number | null;
                        matchedCells: number;
                        currentCells: number;
                        previousCells: number;
                    };
                    engines: {
                        [x: string]: unknown;
                        engine: "chatgpt" | "claude" | "gemini" | "google_ai_mode" | "google_ai_overview" | "perplexity";
                        mentions: {
                            [x: string]: unknown;
                            current: number | null;
                            previous: number | null;
                            change: number | null;
                            matchedCells: number;
                            currentCells: number;
                            previousCells: number;
                        };
                        citations: {
                            [x: string]: unknown;
                            current: number | null;
                            previous: number | null;
                            change: number | null;
                            matchedCells: number;
                            currentCells: number;
                            previousCells: number;
                        };
                    }[];
                    runs: {
                        [x: string]: unknown;
                        runId: string;
                        createdAt: string;
                        mentionRate: number | null;
                        citationRate: number | null;
                        coverage: {
                            [x: string]: unknown;
                            runs: number;
                            expected: number;
                            answered: number;
                            noAnswer: number;
                            failed: number;
                        };
                    }[];
                };
            } & {
                meta?: Record<string, unknown>;
            };
        })>;
        [projectAccess]: true;
    };
};
export declare const exportAiVisibilityDataTool: {
    name: string;
    config: {
        title: string;
        description: string;
        inputSchema: {
            projectId: z.ZodString;
            runId: z.ZodOptional<z.ZodNullable<z.ZodString>>;
            topic: z.ZodOptional<z.ZodNullable<z.ZodString>>;
            engines: z.ZodOptional<z.ZodNullable<z.ZodArray<z.ZodEnum<{
                chatgpt: "chatgpt";
                claude: "claude";
                gemini: "gemini";
                google_ai_mode: "google_ai_mode";
                google_ai_overview: "google_ai_overview";
                perplexity: "perplexity";
            }>>>>;
            promptId: z.ZodOptional<z.ZodNullable<z.ZodString>>;
            includeHistory: z.ZodDefault<z.ZodBoolean>;
            competitorGap: z.ZodDefault<z.ZodBoolean>;
            branded: z.ZodDefault<z.ZodEnum<{
                all: "all";
                branded: "branded";
                neutral: "neutral";
            }>>;
            cursor: z.ZodOptional<z.ZodNullable<z.ZodString>>;
            limit: z.ZodDefault<z.ZodNumber>;
            format: z.ZodDefault<z.ZodEnum<{
                csv: "csv";
                json: "json";
            }>>;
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
                error: "error";
                success: "success";
            }>;
            data: z.ZodOptional<z.ZodObject<{
                url: z.ZodString;
                expiresAt: z.ZodString;
                format: z.ZodEnum<{
                    csv: "csv";
                    json: "json";
                }>;
            }, z.core.$loose>>;
            code: z.ZodOptional<z.ZodString>;
            message: z.ZodOptional<z.ZodString>;
            recovery: z.ZodOptional<z.ZodString>;
            runId: z.ZodOptional<z.ZodString>;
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
            runId?: string | null | undefined;
            topic?: string | null | undefined;
            engines?: ("chatgpt" | "claude" | "gemini" | "google_ai_mode" | "google_ai_overview" | "perplexity")[] | null | undefined;
            promptId?: string | null | undefined;
            includeHistory: boolean;
            competitorGap: boolean;
            branded: "all" | "branded" | "neutral";
            cursor?: string | null | undefined;
            limit: number;
            format: "csv" | "json";
        } & {
            projectId: string;
        }, toolContext: import("@/server/mcp/context").ToolContext): Promise<{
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
            structuredContent: {
                readonly status: "error";
                readonly code: string;
                readonly message: string;
                readonly recovery: string;
                readonly runId?: string | undefined;
            } & {
                meta?: Record<string, unknown>;
            };
            isError: boolean;
        } | ({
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
                readonly status: "success";
                readonly data: {
                    [x: string]: unknown;
                    url: string;
                    expiresAt: string;
                    format: "csv" | "json";
                };
            } & {
                meta?: Record<string, unknown>;
            };
        })>;
        [projectAccess]: true;
    };
};
