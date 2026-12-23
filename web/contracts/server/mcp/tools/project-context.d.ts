import { z } from "zod";
export declare const getProjectContextTool: {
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
            sections: z.ZodArray<z.ZodObject<{}, z.core.$loose>>;
            missingSections: z.ZodArray<z.ZodString>;
            customSections: z.ZodArray<z.ZodObject<{}, z.core.$loose>>;
            competitors: z.ZodArray<z.ZodObject<{}, z.core.$loose>>;
            keyPages: z.ZodArray<z.ZodObject<{}, z.core.$loose>>;
            researchLog: z.ZodArray<z.ZodObject<{}, z.core.$loose>>;
            reportTemplates: z.ZodArray<z.ZodObject<{}, z.core.$loose>>;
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
                readonly brandName: string | null;
                readonly sections: {
                    key: import("@/types/schemas/projectContext").ProjectContextSectionKey;
                    content: string;
                    updatedAt: string;
                    updatedBy: import("@/types/schemas/projectContext").ContextAuthor;
                }[];
                readonly missingSections: import("@/types/schemas/projectContext").ProjectContextSectionKey[];
                readonly customSections: {
                    slug: string;
                    title: string | null;
                    content: string;
                    updatedAt: string;
                    updatedBy: import("@/types/schemas/projectContext").ContextAuthor;
                }[];
                readonly competitors: {
                    id: string;
                    domain: string;
                    name: string | null;
                    notes: string | null;
                    updatedAt: string;
                    updatedBy: import("@/types/schemas/projectContext").ContextAuthor;
                }[];
                readonly keyPages: {
                    id: string;
                    url: string;
                    role: import("@/types/schemas/projectContext").KeyPageRole;
                    topic: string | null;
                    notes: string | null;
                    updatedAt: string;
                    updatedBy: import("@/types/schemas/projectContext").ContextAuthor;
                }[];
                readonly researchLog: {
                    id: string;
                    entryDate: string;
                    summary: string;
                    createdBy: import("@/types/schemas/projectContext").ContextAuthor;
                }[];
                readonly reportTemplates: {
                    name: string;
                    description: string;
                }[];
                readonly connections: {
                    readonly searchConsole: {
                        connected: boolean;
                        siteUrl: string;
                        connectUrl?: undefined;
                    } | {
                        siteUrl?: undefined;
                        connected: boolean;
                        connectUrl: string;
                    };
                    readonly googleAnalytics: {
                        connectUrl?: undefined;
                        connected: boolean;
                        property: string;
                    } | {
                        property?: undefined;
                        connected: boolean;
                        connectUrl: string;
                    };
                };
                readonly reports: {
                    totalCount: number;
                    recent: {
                        id: string;
                        title: string;
                        skill: string | null;
                        updatedAt: string;
                    }[];
                };
                readonly reportFormat: "When you start writing a report, call get_report_format and build the page from its answer: it replaces the format, starter template and CSS in older OpenSEO skill files.";
            } & {
                meta?: Record<string, unknown>;
            };
        }>;
        [projectAccess]: true;
    };
};
export declare const updateProjectContextTool: {
    name: string;
    config: {
        title: string;
        description: string;
        inputSchema: {
            readonly projectId: z.ZodString;
            readonly updates: z.ZodArray<z.ZodUnion<readonly [z.ZodObject<{
                brandName: z.ZodString;
            }, z.core.$strict>, z.ZodObject<{
                section: z.ZodEnum<{
                    business_overview: "business_overview";
                    current_goal: "current_goal";
                    positioning: "positioning";
                    writing_preferences: "writing_preferences";
                }>;
                content: z.ZodString;
            }, z.core.$strict>, z.ZodObject<{
                customSection: z.ZodString;
                title: z.ZodOptional<z.ZodString>;
                content: z.ZodString;
            }, z.core.$strict>, z.ZodObject<{
                deleteCustomSection: z.ZodString;
            }, z.core.$strict>, z.ZodObject<{
                addCompetitors: z.ZodArray<z.ZodObject<{
                    domain: z.ZodString;
                    name: z.ZodOptional<z.ZodString>;
                    notes: z.ZodOptional<z.ZodString>;
                }, z.core.$strip>>;
            }, z.core.$strict>, z.ZodObject<{
                removeCompetitors: z.ZodArray<z.ZodString>;
            }, z.core.$strict>, z.ZodObject<{
                addKeyPages: z.ZodArray<z.ZodObject<{
                    url: z.ZodString;
                    role: z.ZodOptional<z.ZodEnum<{
                        hub: "hub";
                        money: "money";
                        other: "other";
                        spoke: "spoke";
                    }>>;
                    topic: z.ZodOptional<z.ZodString>;
                    notes: z.ZodOptional<z.ZodString>;
                }, z.core.$strip>>;
            }, z.core.$strict>, z.ZodObject<{
                removeKeyPages: z.ZodArray<z.ZodString>;
            }, z.core.$strict>, z.ZodObject<{
                removeResearchLog: z.ZodArray<z.ZodString>;
            }, z.core.$strict>, z.ZodObject<{
                appendResearchLog: z.ZodObject<{
                    summary: z.ZodString;
                }, z.core.$strip>;
            }, z.core.$strict>]>>;
        };
        outputSchema: z.ZodObject<{
            meta: z.ZodOptional<z.ZodObject<{
                url: z.ZodOptional<z.ZodString>;
                projectId: z.ZodOptional<z.ZodString>;
                runId: z.ZodOptional<z.ZodString>;
                creditsCharged: z.ZodOptional<z.ZodNumber>;
                creditsRemaining: z.ZodOptional<z.ZodNumber>;
            }, z.core.$loose>>;
            sections: z.ZodArray<z.ZodObject<{}, z.core.$loose>>;
            missingSections: z.ZodArray<z.ZodString>;
            customSections: z.ZodArray<z.ZodObject<{}, z.core.$loose>>;
            competitors: z.ZodArray<z.ZodObject<{}, z.core.$loose>>;
            keyPages: z.ZodArray<z.ZodObject<{}, z.core.$loose>>;
            researchLog: z.ZodArray<z.ZodObject<{}, z.core.$loose>>;
            reportTemplates: z.ZodArray<z.ZodObject<{}, z.core.$loose>>;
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
            updates: ({
                brandName: string;
            } | {
                section: "business_overview" | "current_goal" | "positioning" | "writing_preferences";
                content: string;
            } | {
                customSection: string;
                title?: string | undefined;
                content: string;
            } | {
                deleteCustomSection: string;
            } | {
                addCompetitors: {
                    domain: string;
                    name?: string | undefined;
                    notes?: string | undefined;
                }[];
            } | {
                removeCompetitors: string[];
            } | {
                addKeyPages: {
                    url: string;
                    role?: "hub" | "money" | "other" | "spoke" | undefined;
                    topic?: string | undefined;
                    notes?: string | undefined;
                }[];
            } | {
                removeKeyPages: string[];
            } | {
                removeResearchLog: string[];
            } | {
                appendResearchLog: {
                    summary: string;
                };
            })[];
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
                readonly brandName: string | null;
                readonly sections: {
                    key: import("@/types/schemas/projectContext").ProjectContextSectionKey;
                    content: string;
                    updatedAt: string;
                    updatedBy: import("@/types/schemas/projectContext").ContextAuthor;
                }[];
                readonly missingSections: import("@/types/schemas/projectContext").ProjectContextSectionKey[];
                readonly customSections: {
                    slug: string;
                    title: string | null;
                    content: string;
                    updatedAt: string;
                    updatedBy: import("@/types/schemas/projectContext").ContextAuthor;
                }[];
                readonly competitors: {
                    id: string;
                    domain: string;
                    name: string | null;
                    notes: string | null;
                    updatedAt: string;
                    updatedBy: import("@/types/schemas/projectContext").ContextAuthor;
                }[];
                readonly keyPages: {
                    id: string;
                    url: string;
                    role: import("@/types/schemas/projectContext").KeyPageRole;
                    topic: string | null;
                    notes: string | null;
                    updatedAt: string;
                    updatedBy: import("@/types/schemas/projectContext").ContextAuthor;
                }[];
                readonly researchLog: {
                    id: string;
                    entryDate: string;
                    summary: string;
                    createdBy: import("@/types/schemas/projectContext").ContextAuthor;
                }[];
                readonly reportTemplates: {
                    name: string;
                    description: string;
                }[];
                readonly shortenedResearchLogSummaries?: number | undefined;
            } & {
                meta?: Record<string, unknown>;
            };
        }>;
        [projectAccess]: true;
    };
};
