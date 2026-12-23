export declare const generateAiVisibilityPrompts: import("@tanstack/react-start").RequiredFetcher<readonly [import("@tanstack/react-start").FunctionMiddlewareAfterServer<{}, unknown, undefined, {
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
}, undefined, undefined, undefined>], import("zod").ZodObject<{
    projectId: import("zod").ZodString;
    topic: import("zod").ZodOptional<import("zod").ZodString>;
    excludePrompts: import("zod").ZodDefault<import("zod").ZodArray<import("zod").ZodString>>;
    locationCode: import("zod").ZodNumber;
    languageCode: import("zod").ZodString;
}, import("zod/v4/core").$strip>, Promise<{
    topic: string;
    prompts: string[];
}>>;
export declare const researchAiVisibilityPrompts: import("@tanstack/react-start").RequiredFetcher<readonly [import("@tanstack/react-start").FunctionMiddlewareAfterServer<{}, unknown, undefined, {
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
}, undefined, undefined, undefined>], import("zod").ZodObject<{
    projectId: import("zod").ZodString;
    poll: import("zod").ZodOptional<import("zod").ZodBoolean>;
    keyword: import("zod").ZodString;
}, import("zod/v4/core").$strip>, Promise<import("@/shared/ai-visibility").AiPromptResearchResult>>;
export declare const getAiResearchSetup: import("@tanstack/react-start").RequiredFetcher<readonly [import("@tanstack/react-start").FunctionMiddlewareAfterServer<{}, unknown, undefined, {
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
}, undefined, undefined, undefined>], import("zod").ZodObject<{
    projectId: import("zod").ZodString;
}, import("zod/v4/core").$strip>, Promise<{
    missingOverview: boolean;
    missingCompetitors: boolean;
    keywords: string[];
    status: "failed" | "none" | "ready" | "review" | "running";
    review: {
        name: string;
        domain: string;
        overview: string;
        competitors: {
            name: string;
            domain: string;
            notes: string;
            sourceUrl: string;
        }[];
        preserveCompetitors: boolean;
        suggestedTopics: {
            name: string;
            prompts: string[];
        }[];
        suggestedKeywords: string[];
    } | null | undefined;
    failure: "subrequest_limit" | "website_unreadable" | null | undefined;
} | {
    missingOverview: boolean;
    missingCompetitors: boolean;
    keywords: string[];
    review: {
        name: string;
        domain: string;
        overview: string;
        competitors: {
            name: string;
            domain: string;
            notes: string;
            sourceUrl: string;
        }[];
        preserveCompetitors: boolean;
        suggestedTopics: {
            name: string;
            prompts: string[];
        }[];
        suggestedKeywords: string[];
    } | null | undefined;
    failure: "subrequest_limit" | "website_unreadable" | null | undefined;
    status: "needs_openrouter_key";
}>>;
export declare const startAiResearchSetup: import("@tanstack/react-start").RequiredFetcher<readonly [import("@tanstack/react-start").FunctionMiddlewareAfterServer<{}, unknown, undefined, {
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
}, undefined, undefined, undefined>], import("zod").ZodObject<{
    projectId: import("zod").ZodString;
    website: import("zod").ZodOptional<import("zod").ZodString>;
}, import("zod/v4/core").$strip>, Promise<{
    missingOverview: boolean;
    missingCompetitors: boolean;
    keywords: string[];
    status: "failed" | "none" | "ready" | "review" | "running";
    review: {
        name: string;
        domain: string;
        overview: string;
        competitors: {
            name: string;
            domain: string;
            notes: string;
            sourceUrl: string;
        }[];
        preserveCompetitors: boolean;
        suggestedTopics: {
            name: string;
            prompts: string[];
        }[];
        suggestedKeywords: string[];
    } | null | undefined;
    failure: "subrequest_limit" | "website_unreadable" | null | undefined;
    started: boolean;
}>>;
export declare const listAiResearchKeywords: import("@tanstack/react-start").RequiredFetcher<readonly [import("@tanstack/react-start").FunctionMiddlewareAfterServer<{}, unknown, undefined, {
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
}, undefined, undefined, undefined>], import("zod").ZodObject<{
    projectId: import("zod").ZodString;
}, import("zod/v4/core").$strip>, Promise<{
    keywords: string[];
    trackedTopics: string[];
}>>;
export declare const updateAiResearchKeywords: import("@tanstack/react-start").RequiredFetcher<readonly [import("@tanstack/react-start").FunctionMiddlewareAfterServer<{}, unknown, undefined, {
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
}, undefined, undefined, undefined>], import("zod").ZodObject<{
    projectId: import("zod").ZodString;
    remove: import("zod").ZodDefault<import("zod").ZodArray<import("zod").ZodString>>;
    add: import("zod").ZodDefault<import("zod").ZodArray<import("zod").ZodString>>;
}, import("zod/v4/core").$strip>, Promise<{
    keywords: string[];
    trackedTopics: string[];
}>>;
export declare const getAiVisibilityTracker: import("@tanstack/react-start").RequiredFetcher<readonly [import("@tanstack/react-start").FunctionMiddlewareAfterServer<{}, unknown, undefined, {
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
}, undefined, undefined, undefined>], import("zod").ZodObject<{
    projectId: import("zod").ZodString;
}, import("zod/v4/core").$strip>, Promise<import("@/shared/ai-visibility").AiTrackerState>>;
export declare const saveAiVisibilityTracker: import("@tanstack/react-start").RequiredFetcher<readonly [import("@tanstack/react-start").FunctionMiddlewareAfterServer<{}, unknown, undefined, {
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
}, undefined, undefined, undefined>], import("zod").ZodObject<{
    projectId: import("zod").ZodString;
    engines: import("zod").ZodOptional<import("zod").ZodArray<import("zod").ZodEnum<{
        chatgpt: "chatgpt";
        claude: "claude";
        gemini: "gemini";
        google_ai_mode: "google_ai_mode";
        google_ai_overview: "google_ai_overview";
        perplexity: "perplexity";
    }>>>;
    locationCode: import("zod").ZodOptional<import("zod").ZodNumber>;
    languageCode: import("zod").ZodOptional<import("zod").ZodString>;
    prompts: import("zod").ZodOptional<import("zod").ZodArray<import("zod").ZodObject<{
        id: import("zod").ZodOptional<import("zod").ZodString>;
        text: import("zod").ZodString;
        topic: import("zod").ZodOptional<import("zod").ZodString>;
        paused: import("zod").ZodOptional<import("zod").ZodBoolean>;
    }, import("zod/v4/core").$strip>>>;
    archivePromptIds: import("zod").ZodOptional<import("zod").ZodArray<import("zod").ZodString>>;
}, import("zod/v4/core").$strip>, Promise<{
    state: import("@/shared/ai-visibility").AiTrackerState;
    created: number;
    updated: number;
    skipped: number;
}>>;
export declare const estimateAiVisibilityCost: import("@tanstack/react-start").RequiredFetcher<readonly [import("@tanstack/react-start").FunctionMiddlewareAfterServer<{}, unknown, undefined, {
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
}, undefined, undefined, undefined>], import("zod").ZodObject<{
    projectId: import("zod").ZodString;
    scheduleInterval: import("zod").ZodOptional<import("zod").ZodEnum<{
        daily: "daily";
        monthly: "monthly";
        weekly: "weekly";
    }>>;
    patch: import("zod").ZodOptional<import("zod").ZodObject<{
        engines: import("zod").ZodOptional<import("zod").ZodArray<import("zod").ZodEnum<{
            chatgpt: "chatgpt";
            claude: "claude";
            gemini: "gemini";
            google_ai_mode: "google_ai_mode";
            google_ai_overview: "google_ai_overview";
            perplexity: "perplexity";
        }>>>;
        locationCode: import("zod").ZodOptional<import("zod").ZodNumber>;
        languageCode: import("zod").ZodOptional<import("zod").ZodString>;
        prompts: import("zod").ZodOptional<import("zod").ZodArray<import("zod").ZodObject<{
            id: import("zod").ZodOptional<import("zod").ZodString>;
            text: import("zod").ZodString;
            topic: import("zod").ZodOptional<import("zod").ZodString>;
            paused: import("zod").ZodOptional<import("zod").ZodBoolean>;
        }, import("zod/v4/core").$strip>>>;
        archivePromptIds: import("zod").ZodOptional<import("zod").ZodArray<import("zod").ZodString>>;
    }, import("zod/v4/core").$strip>>;
    promptIds: import("zod").ZodOptional<import("zod").ZodArray<import("zod").ZodString>>;
}, import("zod/v4/core").$strip>, Promise<import("@/shared/ai-visibility").AiCostEstimate>>;
export declare const setAiVisibilitySchedule: import("@tanstack/react-start").RequiredFetcher<readonly [import("@tanstack/react-start").FunctionMiddlewareAfterServer<{}, unknown, undefined, {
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
}, undefined, undefined, undefined>], import("zod").ZodObject<{
    projectId: import("zod").ZodString;
    enabled: import("zod").ZodBoolean;
    maxBaselineCostUsd: import("zod").ZodOptional<import("zod").ZodNumber>;
    scheduleInterval: import("zod").ZodOptional<import("zod").ZodEnum<{
        daily: "daily";
        monthly: "monthly";
        weekly: "weekly";
    }>>;
    scheduleTime: import("zod").ZodOptional<import("zod").ZodObject<{
        weekday: import("zod").ZodOptional<import("zod").ZodNumber>;
        hour: import("zod").ZodNumber;
        minute: import("zod").ZodNumber;
        timeZone: import("zod").ZodOptional<import("zod").ZodString>;
    }, import("zod/v4/core").$strip>>;
}, import("zod/v4/core").$strip>, Promise<{
    state: Awaited<ReturnType<typeof import("../server/features/ai-visibility/services/aiVisibilityState").getTracker>>;
    run: import("@/shared/ai-visibility").AiRun | null;
}>>;
export declare const runAiVisibilityCheck: import("@tanstack/react-start").RequiredFetcher<readonly [import("@tanstack/react-start").FunctionMiddlewareAfterServer<{}, unknown, undefined, {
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
}, undefined, undefined, undefined>], import("zod").ZodObject<{
    projectId: import("zod").ZodString;
    maxCostUsd: import("zod").ZodNumber;
    promptIds: import("zod").ZodOptional<import("zod").ZodArray<import("zod").ZodString>>;
}, import("zod/v4/core").$strip>, Promise<import("@/shared/ai-visibility").AiRun>>;
export declare const getAiVisibilityRun: import("@tanstack/react-start").RequiredFetcher<readonly [import("@tanstack/react-start").FunctionMiddlewareAfterServer<{}, unknown, undefined, {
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
}, undefined, undefined, undefined>], import("zod").ZodObject<{
    projectId: import("zod").ZodString;
    runId: import("zod").ZodString;
}, import("zod/v4/core").$strip>, Promise<import("@/shared/ai-visibility").AiRun>>;
export declare const getAiVisibilityResults: import("@tanstack/react-start").RequiredFetcher<readonly [import("@tanstack/react-start").FunctionMiddlewareAfterServer<{}, unknown, undefined, {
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
}, undefined, undefined, undefined>], import("zod").ZodObject<{
    projectId: import("zod").ZodString;
    runId: import("zod").ZodOptional<import("zod").ZodNullable<import("zod").ZodString>>;
    topic: import("zod").ZodOptional<import("zod").ZodNullable<import("zod").ZodString>>;
    engines: import("zod").ZodOptional<import("zod").ZodNullable<import("zod").ZodArray<import("zod").ZodEnum<{
        chatgpt: "chatgpt";
        claude: "claude";
        gemini: "gemini";
        google_ai_mode: "google_ai_mode";
        google_ai_overview: "google_ai_overview";
        perplexity: "perplexity";
    }>>>>;
    promptId: import("zod").ZodOptional<import("zod").ZodNullable<import("zod").ZodString>>;
    includeHistory: import("zod").ZodDefault<import("zod").ZodBoolean>;
    competitorGap: import("zod").ZodDefault<import("zod").ZodBoolean>;
    branded: import("zod").ZodDefault<import("zod").ZodEnum<{
        all: "all";
        branded: "branded";
        neutral: "neutral";
    }>>;
    limit: import("zod").ZodOptional<import("zod").ZodNumber>;
}, import("zod/v4/core").$strip>, Promise<{
    runId: string;
    run: import("@/shared/ai-visibility").AiRun | null;
    totalCount: number;
    summaries: import("@/shared/ai-visibility").AiBrandSummary[];
    coverage: {
        expected: number;
        completed: number;
        noAnswer: number;
        failed: number;
        pending: number;
    };
    appliedFilters: {
        topic: string | undefined;
        engines: ("chatgpt" | "claude" | "gemini" | "google_ai_mode" | "google_ai_overview" | "perplexity")[] | undefined;
        competitorGap: boolean;
        branded: "all" | "branded" | "neutral";
    };
    truncated: boolean;
    rows: import("@/shared/ai-visibility").AiObservationRow[];
    historyRuns: {
        id: string;
        createdAt: string;
        trigger: "baseline" | "manual" | "scheduled";
    }[];
}>>;
export declare const getAiVisibilitySources: import("@tanstack/react-start").RequiredFetcher<readonly [import("@tanstack/react-start").FunctionMiddlewareAfterServer<{}, unknown, undefined, {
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
}, undefined, undefined, undefined>], import("zod").ZodObject<{
    projectId: import("zod").ZodString;
    runId: import("zod").ZodOptional<import("zod").ZodNullable<import("zod").ZodString>>;
    topic: import("zod").ZodOptional<import("zod").ZodNullable<import("zod").ZodString>>;
    engines: import("zod").ZodOptional<import("zod").ZodNullable<import("zod").ZodArray<import("zod").ZodEnum<{
        chatgpt: "chatgpt";
        claude: "claude";
        gemini: "gemini";
        google_ai_mode: "google_ai_mode";
        google_ai_overview: "google_ai_overview";
        perplexity: "perplexity";
    }>>>>;
    promptId: import("zod").ZodOptional<import("zod").ZodNullable<import("zod").ZodString>>;
    includeHistory: import("zod").ZodDefault<import("zod").ZodBoolean>;
    competitorGap: import("zod").ZodDefault<import("zod").ZodBoolean>;
    branded: import("zod").ZodDefault<import("zod").ZodEnum<{
        all: "all";
        branded: "branded";
        neutral: "neutral";
    }>>;
    cursor: import("zod").ZodOptional<import("zod").ZodNullable<import("zod").ZodString>>;
    limit: import("zod").ZodDefault<import("zod").ZodNumber>;
    groupBy: import("zod").ZodDefault<import("zod").ZodEnum<{
        domain: "domain";
        url: "url";
    }>>;
    ownership: import("zod").ZodDefault<import("zod").ZodEnum<{
        all: "all";
        competitor: "competitor";
        other: "other";
        own: "own";
    }>>;
}, import("zod/v4/core").$strip>, Promise<import("@/shared/ai-visibility").AiSources>>;
export declare const getAiVisibilityTrend: import("@tanstack/react-start").RequiredFetcher<readonly [import("@tanstack/react-start").FunctionMiddlewareAfterServer<{}, unknown, undefined, {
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
}, undefined, undefined, undefined>], import("zod").ZodObject<{
    projectId: import("zod").ZodString;
    days: import("zod").ZodDefault<import("zod").ZodUnion<readonly [import("zod").ZodLiteral<7>, import("zod").ZodLiteral<28>, import("zod").ZodLiteral<90>]>>;
}, import("zod/v4/core").$strip>, Promise<import("@/shared/ai-visibility").AiTrend>>;
export declare const getAiVisibilityTrendBreakdown: import("@tanstack/react-start").RequiredFetcher<readonly [import("@tanstack/react-start").FunctionMiddlewareAfterServer<{}, unknown, undefined, {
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
}, undefined, undefined, undefined>], import("zod").ZodObject<{
    projectId: import("zod").ZodString;
    days: import("zod").ZodDefault<import("zod").ZodUnion<readonly [import("zod").ZodLiteral<7>, import("zod").ZodLiteral<28>, import("zod").ZodLiteral<90>]>>;
    end: import("zod").ZodISODateTime;
}, import("zod/v4/core").$strip>, Promise<{
    brands: {
        domain: string;
        own: boolean;
        answers: number;
        mentions: number;
        citations: number;
        share: number | null;
    }[];
    pages: {
        url: string;
        answers: number;
        prompts: number;
    }[];
}>>;
export declare const getAiVisibilityAnswer: import("@tanstack/react-start").RequiredFetcher<readonly [import("@tanstack/react-start").FunctionMiddlewareAfterServer<{}, unknown, undefined, {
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
}, undefined, undefined, undefined>], import("zod").ZodObject<{
    projectId: import("zod").ZodString;
    observationId: import("zod").ZodString;
}, import("zod/v4/core").$strip>, Promise<import("@/shared/ai-visibility").AiAnswer>>;
export declare const exportAiVisibilityData: import("@tanstack/react-start").RequiredFetcher<readonly [import("@tanstack/react-start").FunctionMiddlewareAfterServer<{}, unknown, undefined, {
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
}, undefined, undefined, undefined>], import("zod").ZodObject<{
    projectId: import("zod").ZodString;
    runId: import("zod").ZodOptional<import("zod").ZodNullable<import("zod").ZodString>>;
    topic: import("zod").ZodOptional<import("zod").ZodNullable<import("zod").ZodString>>;
    engines: import("zod").ZodOptional<import("zod").ZodNullable<import("zod").ZodArray<import("zod").ZodEnum<{
        chatgpt: "chatgpt";
        claude: "claude";
        gemini: "gemini";
        google_ai_mode: "google_ai_mode";
        google_ai_overview: "google_ai_overview";
        perplexity: "perplexity";
    }>>>>;
    promptId: import("zod").ZodOptional<import("zod").ZodNullable<import("zod").ZodString>>;
    includeHistory: import("zod").ZodDefault<import("zod").ZodBoolean>;
    competitorGap: import("zod").ZodDefault<import("zod").ZodBoolean>;
    branded: import("zod").ZodDefault<import("zod").ZodEnum<{
        all: "all";
        branded: "branded";
        neutral: "neutral";
    }>>;
    cursor: import("zod").ZodOptional<import("zod").ZodNullable<import("zod").ZodString>>;
    limit: import("zod").ZodDefault<import("zod").ZodNumber>;
    format: import("zod").ZodDefault<import("zod").ZodEnum<{
        csv: "csv";
        json: "json";
    }>>;
}, import("zod/v4/core").$strip>, Promise<{
    url: string;
    expiresAt: string;
    format: "csv" | "json";
}>>;
