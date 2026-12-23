import { z } from "zod";
export declare const estimateRankTrackerCostTool: {
    name: string;
    config: {
        title: string;
        description: string;
        inputSchema: {
            readonly projectId: z.ZodString;
            readonly trackerId: z.ZodString;
            readonly additionalKeywordCount: z.ZodOptional<z.ZodNumber>;
            readonly additionalKeywords: z.ZodOptional<z.ZodArray<z.ZodString>>;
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
            costUsd: z.ZodNumber;
            costCredits: z.ZodNumber;
            keywordCount: z.ZodNumber;
            devicesCount: z.ZodNumber;
            totalChecks: z.ZodNumber;
            existingKeywordCount: z.ZodNumber;
            additionalKeywordCount: z.ZodNumber;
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
            additionalKeywordCount?: number | undefined;
            additionalKeywords?: string[] | undefined;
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
                readonly costUsd: number;
                readonly costCredits: number;
                readonly keywordCount: number;
                readonly devicesCount: number;
                readonly totalChecks: number;
                readonly existingKeywordCount: number;
                readonly additionalKeywordCount: number;
                readonly scheduledEstimate: {
                    scheduleInterval: "daily" | "monthly" | "weekly";
                    costUsd: number;
                    costCredits: number;
                    checksPerMonth: number;
                    monthlyCostUsd: number;
                    monthlyCostCredits: number;
                } | undefined;
                readonly trackerId: string;
            } & {
                meta?: Record<string, unknown>;
            };
        }>;
        [projectAccess]: true;
    };
};
