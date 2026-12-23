import { z } from "zod";
export declare const getBacklinksProfileTool: {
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
            readonly page: z.ZodDefault<z.ZodNumber>;
            readonly pageSize: z.ZodDefault<z.ZodNumber>;
            readonly sortField: z.ZodDefault<z.ZodEnum<{
                domainRank: "domainRank";
                firstSeen: "firstSeen";
                rank: "rank";
                spamScore: "spamScore";
            }>>;
            readonly sortOrder: z.ZodDefault<z.ZodEnum<{
                asc: "asc";
                desc: "desc";
            }>>;
            readonly filters: z.ZodDefault<z.ZodObject<{
                include: z.ZodOptional<z.ZodString>;
                exclude: z.ZodOptional<z.ZodString>;
                minDomainRank: z.ZodOptional<z.ZodUnion<readonly [z.ZodNumber, z.ZodPipe<z.ZodString, z.ZodTransform<number | undefined, string>>]>>;
                maxDomainRank: z.ZodOptional<z.ZodUnion<readonly [z.ZodNumber, z.ZodPipe<z.ZodString, z.ZodTransform<number | undefined, string>>]>>;
                minLinkAuthority: z.ZodOptional<z.ZodUnion<readonly [z.ZodNumber, z.ZodPipe<z.ZodString, z.ZodTransform<number | undefined, string>>]>>;
                maxLinkAuthority: z.ZodOptional<z.ZodUnion<readonly [z.ZodNumber, z.ZodPipe<z.ZodString, z.ZodTransform<number | undefined, string>>]>>;
                minSpamScore: z.ZodOptional<z.ZodUnion<readonly [z.ZodNumber, z.ZodPipe<z.ZodString, z.ZodTransform<number | undefined, string>>]>>;
                maxSpamScore: z.ZodOptional<z.ZodUnion<readonly [z.ZodNumber, z.ZodPipe<z.ZodString, z.ZodTransform<number | undefined, string>>]>>;
                linkType: z.ZodOptional<z.ZodEnum<{
                    dofollow: "dofollow";
                    nofollow: "nofollow";
                }>>;
                hideLost: z.ZodOptional<z.ZodBoolean>;
                hideBroken: z.ZodOptional<z.ZodBoolean>;
                domainFrom: z.ZodOptional<z.ZodString>;
            }, z.core.$strip>>;
            readonly mode: z.ZodDefault<z.ZodEnum<{
                as_is: "as_is";
                one_per_domain: "one_per_domain";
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
            backlinks: z.ZodObject<{
                rows: z.ZodArray<z.ZodObject<{}, z.core.$loose>>;
                totalCount: z.ZodNullable<z.ZodNumber>;
                hasMore: z.ZodBoolean;
                page: z.ZodNumber;
                pageSize: z.ZodNumber;
                fetchedAt: z.ZodOptional<z.ZodString>;
            }, z.core.$loose>;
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
            page: number;
            pageSize: number;
            sortField: "domainRank" | "firstSeen" | "rank" | "spamScore";
            sortOrder: "asc" | "desc";
            filters: {
                include?: string | undefined;
                exclude?: string | undefined;
                minDomainRank?: number | undefined;
                maxDomainRank?: number | undefined;
                minLinkAuthority?: number | undefined;
                maxLinkAuthority?: number | undefined;
                minSpamScore?: number | undefined;
                maxSpamScore?: number | undefined;
                linkType?: "dofollow" | "nofollow" | undefined;
                hideLost?: boolean | undefined;
                hideBroken?: boolean | undefined;
                domainFrom?: string | undefined;
            };
            mode: "as_is" | "one_per_domain";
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
                readonly backlinks: {
                    rows: {
                        domainFrom: string | null;
                        urlFrom: string | null;
                        urlTo: string | null;
                        anchor: string | null;
                        itemType: string | null;
                        isDofollow: boolean | null;
                        relAttributes: string[];
                        rank: number | null;
                        domainFromRank: number | null;
                        pageFromRank: number | null;
                        spamScore: number | null;
                        firstSeen: string | null;
                        lastSeen: string | null;
                        isLost: boolean;
                        isBroken: boolean;
                        linksCount: number | null;
                    }[];
                    totalCount: number | null;
                    hasMore: boolean;
                    page: number;
                    pageSize: number;
                    fetchedAt: string;
                };
            } & {
                meta?: Record<string, unknown>;
            };
        }>;
        [projectAccess]: true;
    };
};
