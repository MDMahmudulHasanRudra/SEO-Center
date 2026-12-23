import { z } from "zod";
export declare const addRankTrackingKeywordsTool: {
    name: string;
    config: {
        title: string;
        description: string;
        inputSchema: {
            readonly projectId: z.ZodString;
            readonly trackerId: z.ZodString;
            readonly keywords: z.ZodArray<z.ZodString>;
            readonly matchCase: z.ZodOptional<z.ZodBoolean>;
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
            requested: z.ZodNumber;
            added: z.ZodNumber;
            addedIds: z.ZodArray<z.ZodString>;
            scheduledEstimate: z.ZodOptional<z.ZodObject<{
                scheduleInterval: z.ZodEnum<{
                    daily: "daily";
                    monthly: "monthly";
                    weekly: "weekly";
                }>;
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
            keywords: string[];
            matchCase?: boolean | undefined;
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
                readonly added: number;
                readonly addedIds: string[];
                readonly scheduledEstimate: {
                    scheduleInterval: "daily" | "monthly" | "weekly";
                    costUsd: number;
                    costCredits: number;
                    checksPerMonth: number;
                    monthlyCostUsd: number;
                    monthlyCostCredits: number;
                } | undefined;
                readonly overLimit: {
                    limit: number;
                    notAdded: number;
                } | undefined;
                readonly trackerId: string;
                readonly requested: number;
            } & {
                meta?: Record<string, unknown>;
            };
        }>;
        [projectAccess]: true;
    };
};
