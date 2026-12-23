import { z } from "zod";
export declare const createRankTrackerTool: {
    name: string;
    config: {
        title: string;
        description: string;
        inputSchema: {
            readonly projectId: z.ZodString;
            readonly domain: z.ZodOptional<z.ZodPipe<z.ZodString, z.ZodTransform<string, string>>>;
            readonly locationCode: z.ZodOptional<z.ZodNumber>;
            readonly languageCode: z.ZodOptional<z.ZodString>;
            readonly locationName: z.ZodOptional<z.ZodString>;
            readonly devices: z.ZodOptional<z.ZodEnum<{
                both: "both";
                desktop: "desktop";
                mobile: "mobile";
            }>>;
            readonly serpDepth: z.ZodOptional<z.ZodNumber>;
            readonly scheduleInterval: z.ZodOptional<z.ZodEnum<{
                daily: "daily";
                manual: "manual";
                monthly: "monthly";
                weekly: "weekly";
            }>>;
            readonly scheduleTime: z.ZodOptional<z.ZodObject<{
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
            trackerId: z.ZodString;
            config: z.ZodObject<{}, z.core.$loose>;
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
            domain?: string | undefined;
            locationCode?: number | undefined;
            languageCode?: string | undefined;
            locationName?: string | undefined;
            devices?: "both" | "desktop" | "mobile" | undefined;
            serpDepth?: number | undefined;
            scheduleInterval?: "daily" | "manual" | "monthly" | "weekly" | undefined;
            scheduleTime?: {
                weekday?: number | undefined;
                hour: number;
                minute: number;
                timeZone?: string | undefined;
            } | undefined;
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
                readonly trackerId: string;
                readonly config: {
                    id: string;
                    projectId: string;
                    domain: string;
                    locationCode: number;
                    languageCode: string;
                    devices: "both" | "desktop" | "mobile";
                    serpDepth: number;
                    scheduleInterval: "daily" | "manual" | "monthly" | "weekly";
                    locationName: string | null;
                    isActive: boolean;
                    lastCheckedAt: string | null;
                    nextCheckAt: string | null;
                    lastSkipReason: string | null;
                    createdAt: string;
                };
            } & {
                meta?: Record<string, unknown>;
            };
        }>;
        [projectAccess]: true;
    };
};
