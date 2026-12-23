export interface RankKeywordHistoryPoint {
    device: "desktop" | "mobile";
    checkedAt: string;
    position: number | null;
}
export interface RankPositionMatrixCell {
    runId: string;
    checkedAt: string;
    trackingKeywordId: string;
    position: number | null;
    /** False when the keyword was tracked but this run got no result for it. */
    checked: boolean;
}
export declare const getRankTrackingConfigs: import("@tanstack/react-start").RequiredFetcher<readonly [import("@tanstack/react-start").FunctionMiddlewareAfterServer<{}, unknown, undefined, {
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
    id: string;
    projectId: string;
    domain: string;
    locationCode: number;
    languageCode: string;
    devices: "both" | "desktop" | "mobile";
    scheduleInterval: "daily" | "manual" | "monthly" | "weekly";
    locationName: string | null;
    isActive: boolean;
    lastCheckedAt: string | null;
    nextCheckAt: string | null;
    lastSkipReason: string | null;
    createdAt: string;
    serpDepth: number;
}[]>>;
export declare const getRankTrackingConfigSummaries: import("@tanstack/react-start").RequiredFetcher<readonly [import("@tanstack/react-start").FunctionMiddlewareAfterServer<{}, unknown, undefined, {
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
    id: string;
    projectId: string;
    domain: string;
    locationCode: number;
    languageCode: string;
    devices: "both" | "desktop" | "mobile";
    scheduleInterval: "daily" | "manual" | "monthly" | "weekly";
    locationName: string | null;
    isActive: boolean;
    lastCheckedAt: string | null;
    nextCheckAt: string | null;
    lastSkipReason: string | null;
    createdAt: string;
    serpDepth: number;
    keywordCount: number;
    lastRunCompletedAt: string | null;
    lastRunIncomplete: boolean;
    checkRunning: boolean;
}[]>>;
export declare const getScheduledRankChecksPaused: import("@tanstack/react-start").OptionalFetcher<readonly [import("@tanstack/react-start").FunctionMiddlewareAfterServer<{}, unknown, undefined, import("../middleware/ensure-user/types").EnsuredUserContext, undefined, undefined, undefined>], undefined, Promise<boolean>>;
export declare const createRankTrackingConfig: import("@tanstack/react-start").RequiredFetcher<readonly [import("@tanstack/react-start").FunctionMiddlewareAfterServer<{}, unknown, undefined, {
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
    domain: import("zod").ZodPipe<import("zod").ZodString, import("zod").ZodTransform<string, string>>;
    locationCode: import("zod").ZodOptional<import("zod").ZodNumber>;
    languageCode: import("zod").ZodOptional<import("zod").ZodString>;
    locationName: import("zod").ZodOptional<import("zod").ZodString>;
    devices: import("zod").ZodOptional<import("zod").ZodEnum<{
        both: "both";
        desktop: "desktop";
        mobile: "mobile";
    }>>;
    serpDepth: import("zod").ZodNumber;
    scheduleInterval: import("zod").ZodOptional<import("zod").ZodEnum<{
        daily: "daily";
        manual: "manual";
        monthly: "monthly";
        weekly: "weekly";
    }>>;
    scheduleTime: import("zod").ZodOptional<import("zod").ZodObject<{
        weekday: import("zod").ZodOptional<import("zod").ZodNumber>;
        hour: import("zod").ZodNumber;
        minute: import("zod").ZodNumber;
        timeZone: import("zod").ZodOptional<import("zod").ZodString>;
    }, import("zod/v4/core").$strip>>;
    copyKeywordsFromConfigId: import("zod").ZodOptional<import("zod").ZodString>;
}, import("zod/v4/core").$strip>, Promise<{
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
    copiedKeywords: number;
    overLimit: {
        limit: number;
        notAdded: number;
    } | undefined;
    checkScheduledSoon: boolean;
}>>;
export declare const updateRankTrackingConfig: import("@tanstack/react-start").RequiredFetcher<readonly [import("@tanstack/react-start").FunctionMiddlewareAfterServer<{}, unknown, undefined, {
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
    configId: import("zod").ZodString;
    domain: import("zod").ZodOptional<import("zod").ZodPipe<import("zod").ZodString, import("zod").ZodTransform<string, string>>>;
    locationCode: import("zod").ZodOptional<import("zod").ZodNumber>;
    languageCode: import("zod").ZodOptional<import("zod").ZodString>;
    locationName: import("zod").ZodOptional<import("zod").ZodNullable<import("zod").ZodString>>;
    devices: import("zod").ZodOptional<import("zod").ZodEnum<{
        both: "both";
        desktop: "desktop";
        mobile: "mobile";
    }>>;
    serpDepth: import("zod").ZodOptional<import("zod").ZodNumber>;
    scheduleInterval: import("zod").ZodOptional<import("zod").ZodEnum<{
        daily: "daily";
        manual: "manual";
        monthly: "monthly";
        weekly: "weekly";
    }>>;
    scheduleTime: import("zod").ZodOptional<import("zod").ZodObject<{
        weekday: import("zod").ZodOptional<import("zod").ZodNumber>;
        hour: import("zod").ZodNumber;
        minute: import("zod").ZodNumber;
        timeZone: import("zod").ZodOptional<import("zod").ZodString>;
    }, import("zod/v4/core").$strip>>;
    isActive: import("zod").ZodOptional<import("zod").ZodBoolean>;
}, import("zod/v4/core").$strip>, Promise<{
    success: true;
}>>;
export declare const triggerRankCheck: import("@tanstack/react-start").RequiredFetcher<readonly [import("@tanstack/react-start").FunctionMiddlewareAfterServer<{}, unknown, undefined, {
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
    configId: import("zod").ZodString;
    maxCostCredits: import("zod").ZodOptional<import("zod").ZodNumber>;
    keywordIds: import("zod").ZodOptional<import("zod").ZodArray<import("zod").ZodString>>;
}, import("zod/v4/core").$strip>, Promise<import("@/types/schemas/rank-tracking").RankCheckTriggerResult>>;
export declare const getLatestRankResults: import("@tanstack/react-start").RequiredFetcher<readonly [import("@tanstack/react-start").FunctionMiddlewareAfterServer<{}, unknown, undefined, {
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
    configId: import("zod").ZodString;
    comparePeriod: import("zod").ZodOptional<import("zod").ZodEnum<{
        "1d": "1d";
        "30d": "30d";
        "7d": "7d";
        "90d": "90d";
    }>>;
}, import("zod/v4/core").$strip>, Promise<{
    rows: import("@/types/schemas/rank-tracking").RankTrackingRow[];
    run: {
        id: string;
        lastCheckedAt: string | null;
        completedAt: string | null;
        status: "pending" | "running" | "completed" | "failed";
        errorMessage: string | null;
    } | null;
}>>;
export declare const getLatestRankRun: import("@tanstack/react-start").RequiredFetcher<readonly [import("@tanstack/react-start").FunctionMiddlewareAfterServer<{}, unknown, undefined, {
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
    configId: import("zod").ZodString;
}, import("zod/v4/core").$strip>, Promise<{
    id: string;
    status: "completed" | "failed" | "pending" | "running";
    keywordsTotal: number;
    keywordsChecked: number;
    isSubsetRun: boolean;
    errorMessage: string | null;
    startedAt: string;
    completedAt: string | null;
    isDelayed: boolean;
    maybeStale: boolean;
    staleReason: string | null;
} | null>>;
export declare const previewRankCheckCost: import("@tanstack/react-start").RequiredFetcher<readonly [import("@tanstack/react-start").FunctionMiddlewareAfterServer<{}, unknown, undefined, {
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
    projectId: import("zod").ZodNonOptional<import("zod").ZodString>;
    configId: import("zod").ZodOptional<import("zod").ZodNonOptional<import("zod").ZodString>>;
    locationCode: import("zod").ZodNonOptional<import("zod").ZodOptional<import("zod").ZodNumber>>;
    devices: import("zod").ZodNonOptional<import("zod").ZodOptional<import("zod").ZodEnum<{
        both: "both";
        desktop: "desktop";
        mobile: "mobile";
    }>>>;
    serpDepth: import("zod").ZodNonOptional<import("zod").ZodOptional<import("zod").ZodNumber>>;
}, import("zod/v4/core").$strip>, Promise<{
    keywordCount: number;
    perCheck: number;
    perScheduledCheck: number;
}>>;
export declare const estimateRankCheckCost: import("@tanstack/react-start").RequiredFetcher<readonly [import("@tanstack/react-start").FunctionMiddlewareAfterServer<{}, unknown, undefined, {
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
    configId: import("zod").ZodString;
}, import("zod/v4/core").$strip>, Promise<{
    costUsd: number;
    costCredits: number;
    keywordCount: number;
    devicesCount: number;
    totalChecks: number;
    existingKeywordCount: number;
    additionalKeywordCount: number;
    scheduledEstimate: {
        scheduleInterval: "daily" | "monthly" | "weekly";
        costUsd: number;
        costCredits: number;
        checksPerMonth: number;
        monthlyCostUsd: number;
        monthlyCostCredits: number;
    } | undefined;
}>>;
export declare const addTrackingKeywords: import("@tanstack/react-start").RequiredFetcher<readonly [import("@tanstack/react-start").FunctionMiddlewareAfterServer<{}, unknown, undefined, {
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
    configId: import("zod").ZodString;
    keywords: import("zod").ZodArray<import("zod").ZodString>;
    matchCase: import("zod").ZodOptional<import("zod").ZodBoolean>;
}, import("zod/v4/core").$strip>, Promise<{
    added: number;
    addedIds: string[];
    scheduledEstimate: {
        scheduleInterval: "daily" | "monthly" | "weekly";
        costUsd: number;
        costCredits: number;
        checksPerMonth: number;
        monthlyCostUsd: number;
        monthlyCostCredits: number;
    } | undefined;
    overLimit: {
        limit: number;
        notAdded: number;
    } | undefined;
    checkTriggered: boolean;
    checkScheduledSoon: boolean;
}>>;
export declare const removeTrackingKeywords: import("@tanstack/react-start").RequiredFetcher<readonly [import("@tanstack/react-start").FunctionMiddlewareAfterServer<{}, unknown, undefined, {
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
    configId: import("zod").ZodString;
    keywordIds: import("zod").ZodArray<import("zod").ZodString>;
}, import("zod/v4/core").$strip>, Promise<{
    removed: number;
    removedIds: string[];
}>>;
export declare const setTrackingKeywordsPinned: import("@tanstack/react-start").RequiredFetcher<readonly [import("@tanstack/react-start").FunctionMiddlewareAfterServer<{}, unknown, undefined, {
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
    configId: import("zod").ZodString;
    keywordIds: import("zod").ZodArray<import("zod").ZodString>;
    pinned: import("zod").ZodBoolean;
}, import("zod/v4/core").$strip>, Promise<{
    updated: number;
    updatedIds: string[];
}>>;
export declare const refreshTrackingKeywordMetrics: import("@tanstack/react-start").RequiredFetcher<readonly [import("@tanstack/react-start").FunctionMiddlewareAfterServer<{}, unknown, undefined, {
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
    configId: import("zod").ZodString;
}, import("zod/v4/core").$strip>, Promise<{
    updated: number;
}>>;
export declare const getRankKeywordHistory: import("@tanstack/react-start").RequiredFetcher<readonly [import("@tanstack/react-start").FunctionMiddlewareAfterServer<{}, unknown, undefined, {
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
    configId: import("zod").ZodString;
    trackingKeywordId: import("zod").ZodString;
    sinceDays: import("zod").ZodDefault<import("zod").ZodNumber>;
}, import("zod/v4/core").$strip>, Promise<RankKeywordHistoryPoint[]>>;
export declare const getRankConfigTrend: import("@tanstack/react-start").RequiredFetcher<readonly [import("@tanstack/react-start").FunctionMiddlewareAfterServer<{}, unknown, undefined, {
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
    configId: import("zod").ZodString;
    device: import("zod").ZodEnum<{
        desktop: "desktop";
        mobile: "mobile";
    }>;
    sinceDays: import("zod").ZodDefault<import("zod").ZodNumber>;
}, import("zod/v4/core").$strip>, Promise<{
    runId: string;
    checkedAt: string;
    top3: number;
    top4to10: number;
    top11to20: number;
    notRanking: number;
    notChecked: number;
}[]>>;
export declare const getRankPositionMatrix: import("@tanstack/react-start").RequiredFetcher<readonly [import("@tanstack/react-start").FunctionMiddlewareAfterServer<{}, unknown, undefined, {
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
    configId: import("zod").ZodString;
    device: import("zod").ZodEnum<{
        desktop: "desktop";
        mobile: "mobile";
    }>;
    runLimit: import("zod").ZodDefault<import("zod").ZodNumber>;
}, import("zod/v4/core").$strip>, Promise<RankPositionMatrixCell[]>>;
