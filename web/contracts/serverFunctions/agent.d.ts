import { z } from "zod";
export declare const getAgentAccess: import("@tanstack/react-start").RequiredFetcher<readonly [import("@tanstack/react-start").FunctionMiddlewareAfterServer<{}, unknown, undefined, {
    userId: string;
    userEmail: string;
    emailVerified: boolean;
    organizationId: string;
    role: string;
    project: {
        id: string;
        organizationId: string;
        name: string;
        brandName: string | null;
        domain: string | null;
        locationCode: number;
        languageCode: string;
        createdAt: string;
        archivedAt: string | null;
        aiResearchKeywords: string | null;
        indexnowKey: string | null;
        analyticsProvider: import("@/shared/analytics").AnalyticsProvider | null;
    };
    projectId: string;
}, undefined, undefined, undefined>], z.ZodObject<{
    projectId: z.ZodString;
}, z.core.$strip>, Promise<boolean>>;
export declare const rateAgentReply: import("@tanstack/react-start").RequiredFetcher<readonly [import("@tanstack/react-start").FunctionMiddlewareAfterServer<{}, unknown, undefined, {
    userId: string;
    userEmail: string;
    emailVerified: boolean;
    organizationId: string;
    role: string;
    project: {
        id: string;
        organizationId: string;
        name: string;
        brandName: string | null;
        domain: string | null;
        locationCode: number;
        languageCode: string;
        createdAt: string;
        archivedAt: string | null;
        aiResearchKeywords: string | null;
        indexnowKey: string | null;
        analyticsProvider: import("@/shared/analytics").AnalyticsProvider | null;
    };
    projectId: string;
}, undefined, undefined, undefined>], z.ZodObject<{
    projectId: z.ZodString;
    id: z.ZodUUID;
    rating: z.ZodNullable<z.ZodEnum<typeof import("@/types/schemas/agent").AgentRating>>;
}, z.core.$strip>, Promise<void>>;
export declare const getChatHistory: import("@tanstack/react-start").RequiredFetcher<readonly [import("@tanstack/react-start").FunctionMiddlewareAfterServer<{}, unknown, undefined, {
    userId: string;
    userEmail: string;
    emailVerified: boolean;
    organizationId: string;
    role: string;
    project: {
        id: string;
        organizationId: string;
        name: string;
        brandName: string | null;
        domain: string | null;
        locationCode: number;
        languageCode: string;
        createdAt: string;
        archivedAt: string | null;
        aiResearchKeywords: string | null;
        indexnowKey: string | null;
        analyticsProvider: import("@/shared/analytics").AnalyticsProvider | null;
    };
    projectId: string;
}, undefined, undefined, undefined>], z.ZodObject<{
    projectId: z.ZodString;
    query: z.ZodOptional<z.ZodString>;
    page: z.ZodOptional<z.ZodUnion<readonly [z.ZodObject<{
        before: z.ZodObject<{
            updatedAt: z.ZodString;
            position: z.ZodInt;
            id: z.ZodUUID;
        }, z.core.$strip>;
    }, z.core.$strip>, z.ZodObject<{
        after: z.ZodObject<{
            updatedAt: z.ZodString;
            position: z.ZodInt;
            id: z.ZodUUID;
        }, z.core.$strip>;
    }, z.core.$strip>, z.ZodObject<{
        from: z.ZodObject<{
            updatedAt: z.ZodString;
            position: z.ZodInt;
            id: z.ZodUUID;
        }, z.core.$strip>;
    }, z.core.$strip>]>>;
}, z.core.$strip>, Promise<{
    turns: {
        updatedAt: string;
        position: number;
        id: string;
        startedAt: string | null;
        rating: import("@/types/schemas/agent").AgentRating | null;
        question: string;
        answer: string;
        status: import("@/types/schemas/agent").TurnStatus;
        activity: {
            title: string;
            detail?: string | undefined;
            report?: {
                title: string;
                savedAt: number;
            } | undefined;
            quote?: boolean | undefined;
            changesProject?: boolean | undefined;
            changedGoogleConnection?: "ga4" | "gsc" | undefined;
            starter?: import("@/types/schemas/agent").StarterSkill | undefined;
            recommendedSkill?: import("@/types/schemas/agent").StarterSkill | undefined;
            loadedSkill?: import("@/types/schemas/agent").StarterSkill | undefined;
            url?: string | undefined;
            failed?: boolean | undefined;
            startedAt?: number | undefined;
        }[];
        error: string | null;
    }[];
    older: {
        id: string;
        position: number;
        updatedAt: string;
    } | null;
    newer: {
        id: string;
        position: number;
        updatedAt: string;
    } | null;
}>>;
export declare const getChatUpdates: import("@tanstack/react-start").RequiredFetcher<readonly [import("@tanstack/react-start").FunctionMiddlewareAfterServer<{}, unknown, undefined, {
    userId: string;
    userEmail: string;
    emailVerified: boolean;
    organizationId: string;
    role: string;
    project: {
        id: string;
        organizationId: string;
        name: string;
        brandName: string | null;
        domain: string | null;
        locationCode: number;
        languageCode: string;
        createdAt: string;
        archivedAt: string | null;
        aiResearchKeywords: string | null;
        indexnowKey: string | null;
        analyticsProvider: import("@/shared/analytics").AnalyticsProvider | null;
    };
    projectId: string;
}, undefined, undefined, undefined>], z.ZodObject<{
    projectId: z.ZodString;
    ids: z.ZodArray<z.ZodUUID>;
}, z.core.$strip>, Promise<{
    updatedAt: string;
    position: number;
    id: string;
    startedAt: string | null;
    rating: import("@/types/schemas/agent").AgentRating | null;
    question: string;
    answer: string;
    status: import("@/types/schemas/agent").TurnStatus;
    activity: {
        title: string;
        detail?: string | undefined;
        report?: {
            title: string;
            savedAt: number;
        } | undefined;
        quote?: boolean | undefined;
        changesProject?: boolean | undefined;
        changedGoogleConnection?: "ga4" | "gsc" | undefined;
        starter?: import("@/types/schemas/agent").StarterSkill | undefined;
        recommendedSkill?: import("@/types/schemas/agent").StarterSkill | undefined;
        loadedSkill?: import("@/types/schemas/agent").StarterSkill | undefined;
        url?: string | undefined;
        failed?: boolean | undefined;
        startedAt?: number | undefined;
    }[];
    error: string | null;
}[]>>;
export declare const getSuggestedQuestion: import("@tanstack/react-start").RequiredFetcher<readonly [import("@tanstack/react-start").FunctionMiddlewareAfterServer<{}, unknown, undefined, {
    userId: string;
    userEmail: string;
    emailVerified: boolean;
    organizationId: string;
    role: string;
    project: {
        id: string;
        organizationId: string;
        name: string;
        brandName: string | null;
        domain: string | null;
        locationCode: number;
        languageCode: string;
        createdAt: string;
        archivedAt: string | null;
        aiResearchKeywords: string | null;
        indexnowKey: string | null;
        analyticsProvider: import("@/shared/analytics").AnalyticsProvider | null;
    };
    projectId: string;
}, undefined, undefined, undefined>], z.ZodObject<{
    projectId: z.ZodString;
    parentId: z.ZodNullable<z.ZodUUID>;
}, z.core.$strip>, Promise<string | null>>;
export declare const sendMessage: import("@tanstack/react-start").RequiredFetcher<readonly [import("@tanstack/react-start").FunctionMiddlewareAfterServer<{}, unknown, undefined, {
    userId: string;
    userEmail: string;
    emailVerified: boolean;
    organizationId: string;
    role: string;
    project: {
        id: string;
        organizationId: string;
        name: string;
        brandName: string | null;
        domain: string | null;
        locationCode: number;
        languageCode: string;
        createdAt: string;
        archivedAt: string | null;
        aiResearchKeywords: string | null;
        indexnowKey: string | null;
        analyticsProvider: import("@/shared/analytics").AnalyticsProvider | null;
    };
    projectId: string;
}, undefined, undefined, undefined>], z.ZodObject<{
    projectId: z.ZodString;
    parentId: z.ZodNullable<z.ZodUUID>;
    id: z.ZodUUID;
    text: z.ZodString;
    replyToId: z.ZodOptional<z.ZodUUID>;
    skill: z.ZodOptional<z.ZodEnum<typeof import("@/types/schemas/agent").StarterSkill>>;
}, z.core.$strip>, Promise<Response>>;
export declare const stopReply: import("@tanstack/react-start").RequiredFetcher<readonly [import("@tanstack/react-start").FunctionMiddlewareAfterServer<{}, unknown, undefined, {
    userId: string;
    userEmail: string;
    emailVerified: boolean;
    organizationId: string;
    role: string;
    project: {
        id: string;
        organizationId: string;
        name: string;
        brandName: string | null;
        domain: string | null;
        locationCode: number;
        languageCode: string;
        createdAt: string;
        archivedAt: string | null;
        aiResearchKeywords: string | null;
        indexnowKey: string | null;
        analyticsProvider: import("@/shared/analytics").AnalyticsProvider | null;
    };
    projectId: string;
}, undefined, undefined, undefined>], z.ZodObject<{
    projectId: z.ZodString;
    id: z.ZodUUID;
}, z.core.$strip>, Promise<void>>;
