import { z } from "zod";
export declare const getSerpResultsTool: {
    name: string;
    config: {
        title: string;
        description: string;
        inputSchema: {
            readonly projectId: z.ZodString;
            readonly queries: z.ZodArray<z.ZodUnion<readonly [z.ZodString, z.ZodObject<{
                keyword: z.ZodString;
                locationCode: z.ZodOptional<z.ZodNumber>;
                languageCode: z.ZodOptional<z.ZodString>;
                locationName: z.ZodOptional<z.ZodString>;
                device: z.ZodOptional<z.ZodEnum<{
                    desktop: "desktop";
                    mobile: "mobile";
                }>>;
            }, z.core.$strip>]>>;
            readonly depth: z.ZodOptional<z.ZodNumber>;
            readonly finalUrls: z.ZodOptional<z.ZodBoolean>;
        };
        outputSchema: z.ZodObject<{
            resultId: z.ZodOptional<z.ZodString>;
            results: z.ZodArray<z.ZodDiscriminatedUnion<[z.ZodObject<{
                keyword: z.ZodString;
                ok: z.ZodLiteral<true>;
                locationCode: z.ZodOptional<z.ZodNumber>;
                languageCode: z.ZodOptional<z.ZodString>;
                locationName: z.ZodOptional<z.ZodString>;
                device: z.ZodOptional<z.ZodString>;
                items: z.ZodArray<z.ZodObject<{
                    type: z.ZodOptional<z.ZodNullable<z.ZodString>>;
                    position: z.ZodNullable<z.ZodNumber>;
                    title: z.ZodNullable<z.ZodString>;
                    url: z.ZodNullable<z.ZodString>;
                    domain: z.ZodNullable<z.ZodString>;
                    description: z.ZodNullable<z.ZodString>;
                }, z.core.$loose>>;
            }, z.core.$loose>, z.ZodObject<{
                keyword: z.ZodString;
                ok: z.ZodLiteral<false>;
                error: z.ZodString;
            }, z.core.$loose>], "ok">>;
            meta: z.ZodOptional<z.ZodObject<{
                url: z.ZodOptional<z.ZodString>;
                projectId: z.ZodOptional<z.ZodString>;
                runId: z.ZodOptional<z.ZodString>;
                creditsCharged: z.ZodOptional<z.ZodNumber>;
                creditsRemaining: z.ZodOptional<z.ZodNumber>;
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
            queries: (string | {
                keyword: string;
                locationCode?: number | undefined;
                languageCode?: string | undefined;
                locationName?: string | undefined;
                device?: "desktop" | "mobile" | undefined;
            })[];
            depth?: number | undefined;
            finalUrls?: boolean | undefined;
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
                readonly results: ({
                    keyword: string;
                    ok: false;
                    error: string;
                } | {
                    locationCode: number;
                    languageCode: string;
                    locationName: string | undefined;
                    device: "desktop" | "mobile";
                    error?: undefined;
                    keyword: string;
                    ok: true;
                    items: {
                        [x: string]: unknown;
                        type?: string | null | undefined;
                        position: number | null;
                        title: string | null;
                        url: string | null;
                        domain: string | null;
                        description: string | null;
                    }[];
                    adjusted?: string | undefined;
                })[];
            } & {
                meta?: Record<string, unknown>;
            };
        }>;
        [projectAccess]: true;
    };
};
