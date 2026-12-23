import { z } from "zod";
export declare const getDomainOverviewTool: {
    name: string;
    config: {
        title: string;
        description: string;
        inputSchema: {
            readonly projectId: z.ZodString;
            readonly domain: z.ZodString;
            readonly scope: z.ZodOptional<z.ZodEnum<{
                domain: "domain";
                exact_url: "exact_url";
                subdomains: "subdomains";
                subfolder: "subfolder";
            }>>;
            readonly includeSubdomains: z.ZodOptional<z.ZodBoolean>;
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
            domain: z.ZodOptional<z.ZodString>;
            scope: z.ZodOptional<z.ZodEnum<{
                domain: "domain";
                exact_url: "exact_url";
                subdomains: "subdomains";
                subfolder: "subfolder";
            }>>;
            displayTarget: z.ZodOptional<z.ZodString>;
            organicTraffic: z.ZodOptional<z.ZodNullable<z.ZodNumber>>;
            organicKeywords: z.ZodOptional<z.ZodNullable<z.ZodNumber>>;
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
            domain: string;
            scope?: "domain" | "exact_url" | "subdomains" | "subfolder" | undefined;
            includeSubdomains?: boolean | undefined;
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
                domain: string;
                organicTraffic: number | null;
                organicKeywords: number | null;
                hasData: boolean;
                fetchedAt: string;
            } & {
                scope: import("@/shared/researchScope").ResearchScope;
                displayTarget: string;
            } & {
                meta?: Record<string, unknown>;
            };
        }>;
        [projectAccess]: true;
    };
};
