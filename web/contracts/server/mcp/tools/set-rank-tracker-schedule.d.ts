import { z } from "zod";
export declare const setRankTrackerScheduleTool: {
    name: string;
    config: {
        title: string;
        description: string;
        inputSchema: {
            readonly projectId: z.ZodString;
            readonly trackerId: z.ZodString;
            readonly scheduleInterval: z.ZodEnum<{
                daily: "daily";
                manual: "manual";
                monthly: "monthly";
                weekly: "weekly";
            }>;
            readonly scheduleTime: z.ZodOptional<z.ZodObject<{
                weekday: z.ZodOptional<z.ZodNumber>;
                hour: z.ZodNumber;
                minute: z.ZodNumber;
                timeZone: z.ZodOptional<z.ZodString>;
            }, z.core.$strip>>;
            readonly maxEstimatedScheduledCheckCredits: z.ZodOptional<z.ZodNumber>;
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
            scheduleInterval: z.ZodEnum<{
                daily: "daily";
                manual: "manual";
                monthly: "monthly";
                weekly: "weekly";
            }>;
            nextCheckAt: z.ZodNullable<z.ZodString>;
            scheduledEstimate: z.ZodOptional<z.ZodObject<{
                scheduleInterval: z.ZodEnum<{
                    daily: "daily";
                    monthly: "monthly";
                    weekly: "weekly";
                }>;
                keywordCount: z.ZodNumber;
                costUsd: z.ZodNumber;
                costCredits: z.ZodNumber;
                checksPerMonth: z.ZodNumber;
                monthlyCostUsd: z.ZodNumber;
                monthlyCostCredits: z.ZodNumber;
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
            trackerId: string;
            scheduleInterval: "daily" | "manual" | "monthly" | "weekly";
            scheduleTime?: {
                weekday?: number | undefined;
                hour: number;
                minute: number;
                timeZone?: string | undefined;
            } | undefined;
            maxEstimatedScheduledCheckCredits?: number | undefined;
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
                readonly scheduleInterval: "daily" | "manual" | "monthly" | "weekly";
                readonly nextCheckAt: string | null;
                readonly scheduledEstimate: {
                    scheduleInterval: "daily" | "monthly" | "weekly";
                    costUsd: number;
                    costCredits: number;
                    checksPerMonth: number;
                    monthlyCostUsd: number;
                    monthlyCostCredits: number;
                    keywordCount: number;
                } | undefined;
            } & {
                meta?: Record<string, unknown>;
            };
        }>;
        [projectAccess]: true;
    };
};
