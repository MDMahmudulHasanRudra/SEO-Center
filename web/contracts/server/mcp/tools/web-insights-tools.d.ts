import { z } from "zod";
export declare const searchCompaniesTool: {
    name: string;
    config: {
        title: string;
        description: string;
        inputSchema: {
            readonly projectId: z.ZodString;
            readonly query: z.ZodString;
            readonly mode: z.ZodOptional<z.ZodEnum<{
                fast: "fast";
                ultra: "ultra";
            }>>;
            readonly countries: z.ZodOptional<z.ZodArray<z.ZodString>>;
            readonly employeesMin: z.ZodOptional<z.ZodNumber>;
            readonly employeesMax: z.ZodOptional<z.ZodNumber>;
            readonly cursor: z.ZodOptional<z.ZodString>;
        };
        outputSchema: z.ZodObject<{
            meta: z.ZodOptional<z.ZodObject<{
                url: z.ZodOptional<z.ZodString>;
                projectId: z.ZodOptional<z.ZodString>;
                runId: z.ZodOptional<z.ZodString>;
                creditsCharged: z.ZodOptional<z.ZodNumber>;
                creditsRemaining: z.ZodOptional<z.ZodNumber>;
            }, z.core.$loose>>;
            companies: z.ZodArray<z.ZodObject<{
                name: z.ZodString;
                domain: z.ZodString;
                description: z.ZodNullable<z.ZodString>;
                industries: z.ZodArray<z.ZodString>;
                headquarters: z.ZodNullable<z.ZodString>;
                employees: z.ZodNullable<z.ZodString>;
                foundedYear: z.ZodNullable<z.ZodNumber>;
                organizationType: z.ZodNullable<z.ZodString>;
                operatingStatus: z.ZodNullable<z.ZodString>;
                revenueMinUsd: z.ZodNullable<z.ZodNumber>;
                revenueMaxUsd: z.ZodNullable<z.ZodNumber>;
                fundingTotalUsd: z.ZodNullable<z.ZodNumber>;
                latestRound: z.ZodNullable<z.ZodString>;
                stockSymbols: z.ZodArray<z.ZodString>;
                socials: z.ZodObject<{}, z.core.$loose>;
            }, z.core.$loose>>;
            nextCursor: z.ZodNullable<z.ZodString>;
        }, z.core.$loose>;
        annotations: {
            readonly readOnlyHint: false;
            readonly openWorldHint: true;
            readonly destructiveHint: false;
        };
    };
    handler: {
        (args: {
            projectId: string;
            query: string;
            mode?: "fast" | "ultra" | undefined;
            countries?: string[] | undefined;
            employeesMin?: number | undefined;
            employeesMax?: number | undefined;
            cursor?: string | undefined;
        }, toolContext: import("../context").ToolContext): Promise<{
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
                companies: {
                    name: string;
                    domain: string;
                    description: string | null;
                    industries: string[];
                    headquarters: string | null;
                    employees: string | null;
                    foundedYear: number | null;
                    organizationType: string | null;
                    operatingStatus: string | null;
                    revenueMinUsd: number | null;
                    revenueMaxUsd: number | null;
                    fundingTotalUsd: number | null;
                    latestRound: string | null;
                    stockSymbols: string[];
                    socials: {
                        [k: string]: string;
                    };
                }[];
                nextCursor: string | null;
            } & {
                meta?: Record<string, unknown>;
            };
        }>;
        [projectAccess]: true;
    };
};
export declare const getWebsiteStyleguideTool: {
    name: string;
    config: {
        title: string;
        description: string;
        inputSchema: {
            readonly projectId: z.ZodString;
            readonly domain: z.ZodOptional<z.ZodString>;
            readonly directUrl: z.ZodOptional<z.ZodString>;
            readonly colorScheme: z.ZodOptional<z.ZodEnum<{
                dark: "dark";
                light: "light";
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
            domain: z.ZodNullable<z.ZodString>;
            finalDomState: z.ZodNullable<z.ZodString>;
            mode: z.ZodNullable<z.ZodString>;
            colors: z.ZodObject<{
                accent: z.ZodNullable<z.ZodString>;
                background: z.ZodNullable<z.ZodString>;
                text: z.ZodNullable<z.ZodString>;
            }, z.core.$loose>;
            typography: z.ZodNullable<z.ZodRecord<z.ZodString, z.ZodUnknown>>;
            elementSpacing: z.ZodNullable<z.ZodRecord<z.ZodString, z.ZodUnknown>>;
            shadows: z.ZodNullable<z.ZodRecord<z.ZodString, z.ZodUnknown>>;
            fontLinks: z.ZodNullable<z.ZodRecord<z.ZodString, z.ZodUnknown>>;
            components: z.ZodNullable<z.ZodRecord<z.ZodString, z.ZodUnknown>>;
        }, z.core.$loose>;
        annotations: {
            readonly readOnlyHint: false;
            readonly openWorldHint: true;
            readonly destructiveHint: false;
        };
    };
    handler: {
        (args: {
            projectId: string;
            domain?: string | undefined;
            directUrl?: string | undefined;
            colorScheme?: "dark" | "light" | undefined;
        }, toolContext: import("../context").ToolContext): Promise<{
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
                domain: string | null;
                finalDomState: string | null;
                mode: string | null;
                colors: {
                    accent: string | null;
                    background: string | null;
                    text: string | null;
                };
                typography: Record<string, unknown> | null;
                elementSpacing: Record<string, unknown> | null;
                shadows: Record<string, unknown> | null;
                fontLinks: Record<string, unknown> | null;
                components: Record<string, unknown> | null;
            } & {
                meta?: Record<string, unknown>;
            };
        }>;
        [projectAccess]: true;
    };
};
export declare const researchWebTool: {
    name: string;
    config: {
        title: string;
        description: string;
        inputSchema: {
            readonly projectId: z.ZodString;
            readonly task: z.ZodString;
            readonly mode: z.ZodOptional<z.ZodEnum<{
                fast: "fast";
                ultra: "ultra";
            }>>;
            readonly jsonFormat: z.ZodOptional<z.ZodRecord<z.ZodString, z.ZodUnknown>>;
            readonly sources: z.ZodOptional<z.ZodArray<z.ZodString>>;
            readonly excludeSources: z.ZodOptional<z.ZodArray<z.ZodString>>;
        };
        outputSchema: z.ZodObject<{
            meta: z.ZodOptional<z.ZodObject<{
                url: z.ZodOptional<z.ZodString>;
                projectId: z.ZodOptional<z.ZodString>;
                runId: z.ZodOptional<z.ZodString>;
                creditsCharged: z.ZodOptional<z.ZodNumber>;
                creditsRemaining: z.ZodOptional<z.ZodNumber>;
            }, z.core.$loose>>;
            partial: z.ZodBoolean;
            answer: z.ZodRecord<z.ZodString, z.ZodUnknown>;
            sources: z.ZodArray<z.ZodString>;
        }, z.core.$loose>;
        annotations: {
            readonly readOnlyHint: false;
            readonly openWorldHint: true;
            readonly destructiveHint: false;
        };
    };
    handler: {
        (args: {
            projectId: string;
            task: string;
            mode?: "fast" | "ultra" | undefined;
            jsonFormat?: Record<string, unknown> | undefined;
            sources?: string[] | undefined;
            excludeSources?: string[] | undefined;
        }, toolContext: import("../context").ToolContext): Promise<{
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
                partial: boolean;
                answer: Record<string, unknown>;
                sources: string[];
            } & {
                meta?: Record<string, unknown>;
            };
        }>;
        [projectAccess]: true;
    };
};
