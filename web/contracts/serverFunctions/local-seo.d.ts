export declare const listLocalTrackers: import("@tanstack/react-start").RequiredFetcher<readonly [import("@tanstack/react-start").FunctionMiddlewareAfterServer<{}, unknown, undefined, {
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
    title: string;
    address: string | null;
    cid: string | null;
    placeId: string | null;
    latitude: number;
    longitude: number;
    gridSize: number;
    spacingKm: number;
    languageCode: string;
    scheduleInterval: "daily" | "manual" | "monthly" | "weekly";
    nextCheckAt: string | null;
    lastSkipReason: string | null;
    createdAt: string;
}[]>>;
export declare const lookupLocalBusiness: import("@tanstack/react-start").RequiredFetcher<readonly [import("@tanstack/react-start").FunctionMiddlewareAfterServer<{}, unknown, undefined, {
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
    query: import("zod").ZodString;
    locationName: import("zod").ZodString;
}, import("zod/v4/core").$strip>, Promise<{
    business: {
        title: string;
        cid: string | null;
        placeId: string | null;
        address: string | null;
        latitude: number;
        longitude: number;
    };
    category: string | null;
    rating: number | null;
    reviews: number | null;
    suggestedKeywords: string[];
}[]>>;
export declare const createLocalTracker: import("@tanstack/react-start").RequiredFetcher<readonly [import("@tanstack/react-start").FunctionMiddlewareAfterServer<{}, unknown, undefined, {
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
    gridSize: import("zod").ZodUnion<readonly [import("zod").ZodLiteral<3>, import("zod").ZodLiteral<5>]>;
    spacingKm: import("zod").ZodNumber;
    business: import("zod").ZodObject<{
        title: import("zod").ZodString;
        cid: import("zod").ZodNullable<import("zod").ZodString>;
        placeId: import("zod").ZodNullable<import("zod").ZodString>;
        address: import("zod").ZodNullable<import("zod").ZodString>;
        latitude: import("zod").ZodNumber;
        longitude: import("zod").ZodNumber;
    }, import("zod/v4/core").$strip>;
    keywords: import("zod").ZodArray<import("zod").ZodString>;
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
}, import("zod/v4/core").$strip>, Promise<{
    title: string;
    cid: string | null;
    placeId: string | null;
    address: string | null;
    latitude: number;
    longitude: number;
    id: `${string}-${string}-${string}-${string}-${string}`;
    projectId: string;
    gridSize: 3 | 5;
    spacingKm: number;
    languageCode: string;
    scheduleInterval: "daily" | "manual" | "monthly" | "weekly";
    nextCheckAt: string | null;
    lastSkipReason: null;
    createdAt: string;
}>>;
export declare const getLocalTracker: import("@tanstack/react-start").RequiredFetcher<readonly [import("@tanstack/react-start").FunctionMiddlewareAfterServer<{}, unknown, undefined, {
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
    trackerId: import("zod").ZodUUID;
}, import("zod/v4/core").$strip>, Promise<{
    tracker: {
        id: string;
        projectId: string;
        title: string;
        address: string | null;
        cid: string | null;
        placeId: string | null;
        latitude: number;
        longitude: number;
        gridSize: number;
        spacingKm: number;
        languageCode: string;
        scheduleInterval: "daily" | "manual" | "monthly" | "weekly";
        nextCheckAt: string | null;
        lastSkipReason: string | null;
        createdAt: string;
    };
    keywords: {
        id: string;
        trackerId: string;
        keyword: string;
        archivedAt: string | null;
    }[];
    checks: {
        completedAt: string | null;
        createdAt: string;
        error: string | null;
        id: string;
        projectId: string;
        status: import("@/shared/local-seo").LocalScanStatus;
        trackerId: string;
        trigger: import("@/shared/local-seo").LocalCheckTrigger;
    }[];
    scans: {
        id: string;
        checkId: string;
        projectId: string;
        trackerId: string;
        keywordId: string;
        status: import("@/shared/local-seo").LocalScanStatus;
        error: string | null;
        createdAt: string;
        completedAt: string | null;
        summary: {
            total: number;
            completed: number;
            found: number;
            top3: number;
            top3Percent: number | null;
            averageRank: number | null;
        } | undefined;
    }[];
    estimate: {
        costCredits: number;
        costUsd: number;
        keywords: number;
        points: number;
        searches: number;
    };
}>>;
export declare const updateLocalKeywords: import("@tanstack/react-start").RequiredFetcher<readonly [import("@tanstack/react-start").FunctionMiddlewareAfterServer<{}, unknown, undefined, {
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
    trackerId: import("zod").ZodUUID;
    keywords: import("zod").ZodArray<import("zod").ZodString>;
}, import("zod/v4/core").$strip>, Promise<void>>;
export declare const updateLocalSettings: import("@tanstack/react-start").RequiredFetcher<readonly [import("@tanstack/react-start").FunctionMiddlewareAfterServer<{}, unknown, undefined, {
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
    trackerId: import("zod").ZodUUID;
    area: import("zod").ZodOptional<import("zod").ZodObject<{
        gridSize: import("zod").ZodUnion<readonly [import("zod").ZodLiteral<3>, import("zod").ZodLiteral<5>]>;
        spacingKm: import("zod").ZodNumber;
        latitude: import("zod").ZodNumber;
        longitude: import("zod").ZodNumber;
    }, import("zod/v4/core").$strip>>;
    schedule: import("zod").ZodOptional<import("zod").ZodObject<{
        interval: import("zod").ZodEnum<{
            daily: "daily";
            manual: "manual";
            monthly: "monthly";
            weekly: "weekly";
        }>;
        time: import("zod").ZodOptional<import("zod").ZodObject<{
            weekday: import("zod").ZodOptional<import("zod").ZodNumber>;
            hour: import("zod").ZodNumber;
            minute: import("zod").ZodNumber;
            timeZone: import("zod").ZodOptional<import("zod").ZodString>;
        }, import("zod/v4/core").$strip>>;
    }, import("zod/v4/core").$strip>>;
}, import("zod/v4/core").$strip>, Promise<void>>;
export declare const getScheduledLocalChecksPaused: import("@tanstack/react-start").OptionalFetcher<readonly [import("@tanstack/react-start").FunctionMiddlewareAfterServer<{}, unknown, undefined, import("../middleware/ensure-user/types").EnsuredUserContext, undefined, undefined, undefined>], undefined, Promise<boolean>>;
export declare const deleteLocalTracker: import("@tanstack/react-start").RequiredFetcher<readonly [import("@tanstack/react-start").FunctionMiddlewareAfterServer<{}, unknown, undefined, {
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
    trackerId: import("zod").ZodUUID;
}, import("zod/v4/core").$strip>, Promise<{
    deleted: boolean;
}>>;
export declare const startLocalCheck: import("@tanstack/react-start").RequiredFetcher<readonly [import("@tanstack/react-start").FunctionMiddlewareAfterServer<{}, unknown, undefined, {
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
    trackerId: import("zod").ZodUUID;
    requestId: import("zod").ZodUUID;
    maxCostCredits: import("zod").ZodNumber;
}, import("zod/v4/core").$strip>, Promise<{
    completedAt: string | null;
    createdAt: string;
    error: string | null;
    id: string;
    projectId: string;
    status: import("@/shared/local-seo").LocalScanStatus;
    trackerId: string;
    trigger: import("@/shared/local-seo").LocalCheckTrigger;
}>>;
export declare const getLocalScan: import("@tanstack/react-start").RequiredFetcher<readonly [import("@tanstack/react-start").FunctionMiddlewareAfterServer<{}, unknown, undefined, {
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
    scanId: import("zod").ZodUUID;
}, import("zod/v4/core").$strip>, Promise<{
    scan: {
        id: string;
        checkId: string;
        projectId: string;
        trackerId: string;
        keywordId: string;
        status: import("@/shared/local-seo").LocalScanStatus;
        error: string | null;
        createdAt: string;
        completedAt: string | null;
    };
    points: {
        id: string;
        scanId: string;
        row: number;
        col: number;
        latitude: number;
        longitude: number;
        status: import("@/shared/local-seo").LocalPointStatus;
        rank: number | null;
        resultsCount: number | null;
        error: string | null;
        collectedAt: string | null;
    }[];
    results: {
        pointId: string;
        id: string;
        title: string;
        cid: string | null;
        placeId: string | null;
        address: string | null;
        rating: number | null;
        reviews: number | null;
        rank: number;
    }[];
}>>;
