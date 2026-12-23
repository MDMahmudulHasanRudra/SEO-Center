import { z } from "zod";
import type { KeywordResearchRow } from "@/types/keywords";
export declare const researchKeywords: import("@tanstack/react-start").RequiredFetcher<readonly [import("@tanstack/react-start").FunctionMiddlewareAfterServer<{}, unknown, undefined, {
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
    keywords: z.ZodArray<z.ZodString>;
    locationCode: z.ZodOptional<z.ZodNumber>;
    languageCode: z.ZodOptional<z.ZodString>;
    locationName: z.ZodOptional<z.ZodString>;
    resultLimit: z.ZodDefault<z.ZodUnion<readonly [z.ZodLiteral<150>, z.ZodLiteral<300>, z.ZodLiteral<500>]>>;
    mode: z.ZodDefault<z.ZodOptional<z.ZodEnum<{
        auto: "auto";
        ideas: "ideas";
        related: "related";
        suggestions: "suggestions";
    }>>>;
    clickstream: z.ZodDefault<z.ZodOptional<z.ZodBoolean>>;
    groupKeywords: z.ZodDefault<z.ZodOptional<z.ZodBoolean>>;
    progressive: z.ZodOptional<z.ZodBoolean>;
    cachedScope: z.ZodOptional<z.ZodString>;
}, z.core.$strip>, Promise<{
    rows: KeywordResearchRow[];
    source: import("../server/features/keywords/services/research/selection").ResearchSource;
    usedFallback: boolean;
    partial?: boolean;
} | {
    rows: KeywordResearchRow[];
    source: "blended";
    usedFallback: boolean;
} | {
    reuse: true;
    rankingMarket: {
        locationCode: number;
        languageCode: string;
        scope: string;
    };
} | {
    reuse?: undefined;
    result: ({
        rows: KeywordResearchRow[];
        source: import("../server/features/keywords/services/research/selection").ResearchSource;
        usedFallback: boolean;
        partial?: boolean;
    } | {
        rows: KeywordResearchRow[];
        source: "blended";
        usedFallback: boolean;
    }) & {
        timings: {
            server_ms: number;
        };
    };
    scope: string;
    rankingMarket: {
        locationCode: number;
        languageCode: string;
        scope: string;
    };
} | {
    reuse?: undefined;
    preview: KeywordResearchRow[];
    scope: string;
    rankingMarket: {
        locationCode: number;
        languageCode: string;
        scope: string;
    };
    result: Promise<({
        rows: KeywordResearchRow[];
        source: import("../server/features/keywords/services/research/selection").ResearchSource;
        usedFallback: boolean;
        partial?: boolean;
    } | {
        rows: KeywordResearchRow[];
        source: "blended";
        usedFallback: boolean;
    }) & {
        timings: {
            server_ms: number;
        };
    }>;
}>>;
export declare const saveKeywords: import("@tanstack/react-start").RequiredFetcher<readonly [import("@tanstack/react-start").FunctionMiddlewareAfterServer<{}, unknown, undefined, {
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
    keywords: z.ZodArray<z.ZodString>;
    locationCode: z.ZodOptional<z.ZodNumber>;
    languageCode: z.ZodOptional<z.ZodString>;
    tags: z.ZodOptional<z.ZodArray<z.ZodString>>;
    tagMode: z.ZodOptional<z.ZodEnum<{
        append: "append";
        replace: "replace";
    }>>;
    metrics: z.ZodOptional<z.ZodArray<z.ZodObject<{
        keyword: z.ZodString;
        searchVolume: z.ZodOptional<z.ZodNullable<z.ZodNumber>>;
        cpc: z.ZodOptional<z.ZodNullable<z.ZodNumber>>;
        competition: z.ZodOptional<z.ZodNullable<z.ZodNumber>>;
        keywordDifficulty: z.ZodOptional<z.ZodNullable<z.ZodNumber>>;
        intent: z.ZodOptional<z.ZodNullable<z.ZodEnum<{
            commercial: "commercial";
            informational: "informational";
            navigational: "navigational";
            transactional: "transactional";
            unknown: "unknown";
        }>>>;
        monthlySearches: z.ZodOptional<z.ZodArray<z.ZodObject<{
            year: z.ZodNumber;
            month: z.ZodNumber;
            searchVolume: z.ZodNumber;
        }, z.core.$strip>>>;
    }, z.core.$strip>>>;
}, z.core.$strip>, Promise<{
    success: boolean;
    savedKeywordIds: string[];
}>>;
export declare const getSavedKeywords: import("@tanstack/react-start").RequiredFetcher<readonly [import("@tanstack/react-start").FunctionMiddlewareAfterServer<{}, unknown, undefined, {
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
}, z.core.$strip>, Promise<{
    rows: import("@/types/keywords").SavedKeywordRow[];
    totalCount: number;
    tags: import("@/types/keywords").SavedKeywordTagSummary[];
}>>;
export declare const exportSavedKeywords: import("@tanstack/react-start").RequiredFetcher<readonly [import("@tanstack/react-start").FunctionMiddlewareAfterServer<{}, unknown, undefined, {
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
}, z.core.$strip>, Promise<{
    rows: import("@/types/keywords").SavedKeywordRow[];
}>>;
export declare const updateSavedKeywordTags: import("@tanstack/react-start").RequiredFetcher<readonly [import("@tanstack/react-start").FunctionMiddlewareAfterServer<{}, unknown, undefined, {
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
    savedKeywordIds: z.ZodArray<z.ZodString>;
    addTags: z.ZodOptional<z.ZodArray<z.ZodString>>;
    removeTagIds: z.ZodOptional<z.ZodArray<z.ZodString>>;
}, z.core.$strip>, Promise<{
    success: boolean;
    taggedCount: number;
    addedTags: {
        id: string;
        name: string;
        normalizedName: string;
        color: string | null;
    }[];
    removedTagIds: string[];
    removedAssignments: number;
}>>;
export declare const updateSavedKeywordTag: import("@tanstack/react-start").RequiredFetcher<readonly [import("@tanstack/react-start").FunctionMiddlewareAfterServer<{}, unknown, undefined, {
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
    tagId: z.ZodString;
    name: z.ZodOptional<z.ZodString>;
    color: z.ZodOptional<z.ZodNullable<z.ZodEnum<{
        amber: "amber";
        emerald: "emerald";
        fuchsia: "fuchsia";
        lime: "lime";
        rose: "rose";
        sky: "sky";
        slate: "slate";
        violet: "violet";
    }>>>;
}, z.core.$strip>, Promise<{
    success: false;
    tag?: undefined;
} | {
    success: true;
    tag: {
        id: string;
        name: string;
        normalizedName: string;
        color: string | null;
    };
}>>;
export declare const deleteSavedKeywordTag: import("@tanstack/react-start").RequiredFetcher<readonly [import("@tanstack/react-start").FunctionMiddlewareAfterServer<{}, unknown, undefined, {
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
    tagId: z.ZodString;
}, z.core.$strip>, Promise<{
    success: boolean;
}>>;
export declare const removeSavedKeywords: import("@tanstack/react-start").RequiredFetcher<readonly [import("@tanstack/react-start").FunctionMiddlewareAfterServer<{}, unknown, undefined, {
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
    savedKeywordIds: z.ZodArray<z.ZodString>;
}, z.core.$strip>, Promise<{
    success: boolean;
    deletedCount: number;
}>>;
export declare const refreshSavedKeywordMetrics: import("@tanstack/react-start").RequiredFetcher<readonly [import("@tanstack/react-start").FunctionMiddlewareAfterServer<{}, unknown, undefined, {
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
    savedKeywordIds: z.ZodOptional<z.ZodArray<z.ZodString>>;
}, z.core.$strip>, Promise<{
    updated: number;
}>>;
export declare const getSerpAnalysis: import("@tanstack/react-start").RequiredFetcher<readonly [import("@tanstack/react-start").FunctionMiddlewareAfterServer<{}, unknown, undefined, {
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
    keyword: z.ZodString;
    locationCode: z.ZodOptional<z.ZodNumber>;
    languageCode: z.ZodOptional<z.ZodString>;
    locationName: z.ZodOptional<z.ZodString>;
    depth: z.ZodDefault<z.ZodUnion<readonly [z.ZodLiteral<10>, z.ZodLiteral<100>]>>;
}, z.core.$strip>, Promise<{
    requestedKeyword: string;
    items: import("@/types/keywords").SerpResultItem[];
    depth: number;
} & {
    timings: {
        server_ms: number;
    };
}>>;
/** Searches worth running for the project: free, from saved topics and Search Console. */
export declare const getKeywordSuggestions: import("@tanstack/react-start").RequiredFetcher<readonly [import("@tanstack/react-start").FunctionMiddlewareAfterServer<{}, unknown, undefined, {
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
}, z.core.$strip>, Promise<{
    goalKeyword: {
        keyword: string;
        reason: import("@/shared/keyword-suggestions").KeywordSuggestionReason;
    } | null;
    suggestions: {
        reason: import("@/shared/keyword-suggestions").KeywordSuggestionReason;
        keyword: string;
    }[];
    canGenerate: boolean;
    searchConsoleConnected: boolean;
}>>;
/** Paid: researches the website once to save topics for a project without any. */
export declare const generateKeywordSuggestions: import("@tanstack/react-start").RequiredFetcher<readonly [import("@tanstack/react-start").FunctionMiddlewareAfterServer<{}, unknown, undefined, {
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
}, z.core.$strip>, Promise<void>>;
