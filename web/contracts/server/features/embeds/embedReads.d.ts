import { z } from "zod";
import { EmbedWidget } from "@/shared/embeds";
export declare const embedReads: {
    trackers: {
        widget: EmbedWidget;
        schema: z.ZodObject<{
            projectId: z.ZodString;
        }, z.core.$strip>;
        run({ projectId, domain }: {
            projectId: string;
            domain: string | null;
        }, input: Record<string, unknown>): Promise<{
            id: string;
            domain: string;
            locationCode: number;
            languageCode: string;
            devices: "both" | "desktop" | "mobile";
            scheduleInterval: "daily" | "manual" | "monthly" | "weekly";
            locationName: string | null;
            nextCheckAt: string | null;
            serpDepth: number;
            scheduledCheckQueued: boolean;
        }[]> | null;
    };
    positions: {
        widget: EmbedWidget;
        schema: z.ZodObject<{
            projectId: z.ZodString;
            configId: z.ZodString;
            comparePeriod: z.ZodOptional<z.ZodEnum<{
                "1d": "1d";
                "30d": "30d";
                "7d": "7d";
                "90d": "90d";
            }>>;
        }, z.core.$strip>;
        run({ projectId, domain }: {
            projectId: string;
            domain: string | null;
        }, input: Record<string, unknown>): Promise<import("@/types/schemas/rank-tracking").RankTrackingRow[]> | null;
    };
    distribution: {
        widget: EmbedWidget;
        schema: z.ZodObject<{
            projectId: z.ZodString;
            configId: z.ZodString;
            device: z.ZodEnum<{
                desktop: "desktop";
                mobile: "mobile";
            }>;
            sinceDays: z.ZodDefault<z.ZodNumber>;
        }, z.core.$strip>;
        run({ projectId, domain }: {
            projectId: string;
            domain: string | null;
        }, input: Record<string, unknown>): Promise<{
            runId: string;
            checkedAt: string;
            top3: number;
            top4to10: number;
            top11to20: number;
            notRanking: number;
            notChecked: number;
        }[]> | null;
    };
    performance: {
        widget: EmbedWidget;
        schema: z.ZodObject<{
            through: z.ZodOptional<z.ZodISODate>;
            pageFilter: z.ZodOptional<z.ZodObject<{
                operator: z.ZodEnum<{
                    contains: "contains";
                    equals: "equals";
                }>;
                expression: z.ZodString;
            }, z.core.$strip>>;
            queryFilter: z.ZodOptional<z.ZodObject<{
                operator: z.ZodEnum<{
                    contains: "contains";
                    equals: "equals";
                }>;
                expression: z.ZodString;
            }, z.core.$strip>>;
            projectId: z.ZodString;
            searchType: z.ZodDefault<z.ZodEnum<{
                discover: "discover";
                googleNews: "googleNews";
                web: "web";
                webMultimodal: "webMultimodal";
            }>>;
            searchScope: z.ZodDefault<z.ZodEnum<{
                generativeAi: "generativeAi";
                overall: "overall";
            }>>;
            dateRange: z.ZodDefault<z.ZodEnum<{
                last_28_days: "last_28_days";
                last_3_months: "last_3_months";
                last_7_days: "last_7_days";
            }>>;
            device: z.ZodOptional<z.ZodEnum<{
                DESKTOP: "DESKTOP";
                MOBILE: "MOBILE";
                TABLET: "TABLET";
            }>>;
            brand: z.ZodOptional<z.ZodEnum<{
                BRANDED: "BRANDED";
                NON_BRANDED: "NON_BRANDED";
            }>>;
            country: z.ZodOptional<z.ZodPipe<z.ZodString, z.ZodTransform<string, string>>>;
        }, z.core.$strip>;
        run({ projectId, domain }: {
            projectId: string;
            domain: string | null;
        }, input: Record<string, unknown>): Promise<{
            connected: false;
        } | ({
            connected: true;
        } & {
            range: {
                startDate: string;
                endDate: string;
                prevStartDate: string;
                prevEndDate: string;
            };
            totals: {
                clicks: number;
                impressions: number;
                ctr: number;
                position: number;
            };
            prevTotals: {
                clicks: number;
                impressions: number;
                ctr: number;
                position: number;
            };
            trend: {
                date: string;
                clicks: number;
                impressions: number;
                ctr: number;
                position: number | null;
            }[];
            prevTrend: {
                date: string;
                clicks: number;
                impressions: number;
                ctr: number;
                position: number | null;
            }[];
            countries: {
                key: string;
                clicks: number;
                impressions: number;
                ctr: number;
                position: number;
            }[];
            brandClassified: boolean | null;
        })> | null;
    };
    breakdown: {
        widget: EmbedWidget;
        schema: z.ZodObject<{
            through: z.ZodOptional<z.ZodISODate>;
            pageFilter: z.ZodOptional<z.ZodObject<{
                operator: z.ZodEnum<{
                    contains: "contains";
                    equals: "equals";
                }>;
                expression: z.ZodString;
            }, z.core.$strip>>;
            queryFilter: z.ZodOptional<z.ZodObject<{
                operator: z.ZodEnum<{
                    contains: "contains";
                    equals: "equals";
                }>;
                expression: z.ZodString;
            }, z.core.$strip>>;
            projectId: z.ZodString;
            searchType: z.ZodDefault<z.ZodEnum<{
                discover: "discover";
                googleNews: "googleNews";
                web: "web";
                webMultimodal: "webMultimodal";
            }>>;
            searchScope: z.ZodDefault<z.ZodEnum<{
                generativeAi: "generativeAi";
                overall: "overall";
            }>>;
            dateRange: z.ZodDefault<z.ZodEnum<{
                last_28_days: "last_28_days";
                last_3_months: "last_3_months";
                last_7_days: "last_7_days";
            }>>;
            device: z.ZodOptional<z.ZodEnum<{
                DESKTOP: "DESKTOP";
                MOBILE: "MOBILE";
                TABLET: "TABLET";
            }>>;
            brand: z.ZodOptional<z.ZodEnum<{
                BRANDED: "BRANDED";
                NON_BRANDED: "NON_BRANDED";
            }>>;
            country: z.ZodOptional<z.ZodPipe<z.ZodString, z.ZodTransform<string, string>>>;
            dimension: z.ZodEnum<{
                page: "page";
                query: "query";
            }>;
            page: z.ZodDefault<z.ZodNumber>;
            pageSize: z.ZodDefault<z.ZodNumber>;
        }, z.core.$strip>;
        run({ projectId, domain }: {
            projectId: string;
            domain: string | null;
        }, input: Record<string, unknown>): Promise<{
            connected: false;
        } | ({
            connected: true;
        } & {
            dimension: "page" | "query";
            page: number;
            pageSize: number;
            hasNextPage: boolean;
            totalCount: number | null;
            rows: {
                key: string;
                clicks: number;
                impressions: number;
                ctr: number;
                position: number;
                prevClicks: number | null;
            }[];
        })> | null;
    };
    keywords: {
        widget: EmbedWidget;
        schema: z.ZodObject<{
            projectId: z.ZodString;
            search: z.ZodOptional<z.ZodString>;
            includeTerms: z.ZodOptional<z.ZodArray<z.ZodString>>;
            excludeTerms: z.ZodOptional<z.ZodArray<z.ZodString>>;
            minVolume: z.ZodOptional<z.ZodNullable<z.ZodNumber>>;
            maxVolume: z.ZodOptional<z.ZodNullable<z.ZodNumber>>;
            minCpc: z.ZodOptional<z.ZodNullable<z.ZodNumber>>;
            maxCpc: z.ZodOptional<z.ZodNullable<z.ZodNumber>>;
            minDifficulty: z.ZodOptional<z.ZodNullable<z.ZodNumber>>;
            maxDifficulty: z.ZodOptional<z.ZodNullable<z.ZodNumber>>;
            tagIds: z.ZodOptional<z.ZodArray<z.ZodString>>;
            tagNames: z.ZodOptional<z.ZodArray<z.ZodString>>;
            page: z.ZodDefault<z.ZodNumber>;
            pageSize: z.ZodDefault<z.ZodUnion<readonly [z.ZodLiteral<50>, z.ZodLiteral<100>, z.ZodLiteral<250>]>>;
            sort: z.ZodDefault<z.ZodEnum<{
                competition: "competition";
                cpc: "cpc";
                createdAt: "createdAt";
                fetchedAt: "fetchedAt";
                keyword: "keyword";
                keywordDifficulty: "keywordDifficulty";
                searchVolume: "searchVolume";
            }>>;
            order: z.ZodDefault<z.ZodEnum<{
                asc: "asc";
                desc: "desc";
            }>>;
        }, z.core.$strip>;
        run({ projectId, domain }: {
            projectId: string;
            domain: string | null;
        }, input: Record<string, unknown>): Promise<{
            rows: import("@/types/keywords").SavedKeywordRow[];
            totalCount: number;
            tags: import("@/types/keywords").SavedKeywordTagSummary[];
        }> | null;
    };
    prompts: {
        widget: EmbedWidget;
        schema: z.ZodObject<{
            projectId: z.ZodString;
        }, z.core.$strip>;
        run({ projectId, domain }: {
            projectId: string;
            domain: string | null;
        }, input: Record<string, unknown>): Promise<{
            share: {
                share: number;
                rank: number;
                brands: number;
            } | null;
            brand: string | null;
            topics: string[];
            engines: import("@/shared/ai-visibility").AiEngine[];
            prompts: import("@/shared/ai-visibility").AiPrompt[];
            lastRun: string;
            collecting: boolean;
            rows: {
                id: string;
                runId: string;
                promptId: string;
                prompt: string;
                topic: string;
                branded: boolean;
                engine: import("@/shared/ai-visibility").AiEngine;
                status: import("@/shared/ai-visibility").AiObservationStatus;
                answerStatus: "answered" | "no_answer" | null;
                brands: import("@/shared/ai-visibility").AiBrandResult[];
                citationCount: number;
                collectedAt: string | null;
                error: null;
            }[];
        }> | null;
    };
    visibility: {
        widget: EmbedWidget;
        schema: z.ZodObject<{
            projectId: z.ZodString;
            days: z.ZodDefault<z.ZodUnion<readonly [z.ZodLiteral<7>, z.ZodLiteral<28>, z.ZodLiteral<90>]>>;
        }, z.core.$strip>;
        run({ projectId, domain }: {
            projectId: string;
            domain: string | null;
        }, input: Record<string, unknown>): Promise<import("@/shared/ai-visibility").AiTrend> | null;
    };
};
export type EmbedReads = typeof embedReads;
