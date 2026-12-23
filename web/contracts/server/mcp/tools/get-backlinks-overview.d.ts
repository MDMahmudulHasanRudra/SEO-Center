import { z } from "zod";
export declare const getBacklinksOverviewTool: {
    name: string;
    config: {
        title: string;
        description: string;
        inputSchema: {
            readonly projectId: z.ZodString;
            readonly target: z.ZodString;
            readonly scope: z.ZodOptional<z.ZodEnum<{
                domain: "domain";
                exact_url: "exact_url";
                page: "page";
                subdomains: "subdomains";
                subfolder: "subfolder";
            }>>;
            readonly hideSpam: z.ZodOptional<z.ZodBoolean>;
        };
        outputSchema: z.ZodObject<{
            meta: z.ZodOptional<z.ZodObject<{
                url: z.ZodOptional<z.ZodString>;
                projectId: z.ZodOptional<z.ZodString>;
                runId: z.ZodOptional<z.ZodString>;
                creditsCharged: z.ZodOptional<z.ZodNumber>;
                creditsRemaining: z.ZodOptional<z.ZodNumber>;
            }, z.core.$loose>>;
            target: z.ZodString;
            scope: z.ZodEnum<{
                domain: "domain";
                exact_url: "exact_url";
                subdomains: "subdomains";
                subfolder: "subfolder";
            }>;
            scopeNote: z.ZodOptional<z.ZodString>;
            overview: z.ZodObject<{}, z.core.$loose>;
            referringDomains: z.ZodOptional<z.ZodObject<{}, z.core.$loose>>;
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
            target: string;
            scope?: "domain" | "exact_url" | "page" | "subdomains" | "subfolder" | undefined;
            hideSpam?: boolean | undefined;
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
                readonly target: string;
                readonly scope: "domain" | "exact_url" | "subdomains" | "subfolder";
                readonly scopeNote: "Counts are computed from filtered backlink totals; rank, trends, and the referring-domains breakdown aren't available for subfolders." | "Summary excludes subdomains; trend data includes subdomains (provider limitation)." | undefined;
                readonly overview: {
                    overview: import("../../features/backlinks/services/backlinksOverviewSchema").BacklinksOverviewResult;
                };
                readonly referringDomains: {
                    rows: {
                        domain: string | null;
                        backlinks: number | null;
                        referringPages: number | null;
                        rank: number | null;
                        spamScore: number | null;
                        firstSeen: string | null;
                        brokenBacklinks: number | null;
                        brokenPages: number | null;
                    }[];
                    totalCount: number | null;
                    hasMore: boolean;
                    page: number;
                    pageSize: number;
                    fetchedAt: string;
                } | undefined;
            } & {
                meta?: Record<string, unknown>;
            };
        }>;
        [projectAccess]: true;
    };
};
