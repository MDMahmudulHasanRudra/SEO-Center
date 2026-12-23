export declare const getDashboardActivation: import("@tanstack/react-start").RequiredFetcher<readonly [import("@tanstack/react-start").FunctionMiddlewareAfterServer<{}, unknown, undefined, {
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
}, import("zod/v4/core").$strip>, Promise<import("@/server/features/dashboard/services/DashboardService").DashboardActivation>>;
export declare const getDashboardOverview: import("@tanstack/react-start").RequiredFetcher<readonly [import("@tanstack/react-start").FunctionMiddlewareAfterServer<{}, unknown, undefined, {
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
    audit: import("@/server/features/dashboard/services/DashboardService").DashboardAuditSummary | null;
}>>;
export declare const dismissDashboardAnalyticsCard: import("@tanstack/react-start").RequiredFetcher<readonly [import("@tanstack/react-start").FunctionMiddlewareAfterServer<{}, unknown, undefined, {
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
    ok: true;
}>>;
export declare const dismissDashboardAgentCard: import("@tanstack/react-start").RequiredFetcher<readonly [import("@tanstack/react-start").FunctionMiddlewareAfterServer<{}, unknown, undefined, {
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
    ok: true;
}>>;
export declare const setDashboardStepDismissed: import("@tanstack/react-start").RequiredFetcher<readonly [import("@tanstack/react-start").FunctionMiddlewareAfterServer<{}, unknown, undefined, {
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
    step: import("zod").ZodEnum<{
        audit: "audit";
        competitor: "competitor";
        getting_started: "getting_started";
        keywords: "keywords";
        mcp: "mcp";
        project: "project";
        skills: "skills";
        team: "team";
    }>;
    dismissed: import("zod").ZodBoolean;
}, import("zod/v4/core").$strip>, Promise<{
    ok: true;
}>>;
export declare const getDashboardKeywords: import("@tanstack/react-start").RequiredFetcher<readonly [import("@tanstack/react-start").FunctionMiddlewareAfterServer<{}, unknown, undefined, {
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
    value: {
        connected: boolean;
        rows: {
            query: string;
            clicks: number;
            impressions: number;
            position: number;
        }[];
        startDate: string;
        endDate: string;
    };
    fetchedAt: string;
    stale: boolean;
    refreshError: null;
} | {
    value: {
        connected: boolean;
        rows: {
            query: string;
            clicks: number;
            impressions: number;
            position: number;
        }[];
        startDate: string;
        endDate: string;
    };
    fetchedAt: string;
    stale: boolean;
    refreshError: string;
}>>;
export declare const getDashboardBacklinks: import("@tanstack/react-start").RequiredFetcher<readonly [import("@tanstack/react-start").FunctionMiddlewareAfterServer<{}, unknown, undefined, {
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
    kind: import("zod").ZodDefault<import("zod").ZodEnum<{
        all: "all";
        lost: "lost";
        new: "new";
    }>>;
}, import("zod/v4/core").$strip>, Promise<{
    fetchedAt: string;
    stale: boolean;
    refreshError: null;
    value: {
        domainFrom: string | null;
        urlFrom: string | null;
        urlTo: string | null;
        anchor: string | null;
        itemType: string | null;
        isDofollow: boolean | null;
        relAttributes: string[];
        rank: number | null;
        domainFromRank: number | null;
        pageFromRank: number | null;
        spamScore: number | null;
        firstSeen: string | null;
        lastSeen: string | null;
        isLost: boolean;
        isBroken: boolean;
        linksCount: number | null;
    }[];
} | {
    fetchedAt: string;
    stale: boolean;
    refreshError: string;
    value: {
        domainFrom: string | null;
        urlFrom: string | null;
        urlTo: string | null;
        anchor: string | null;
        itemType: string | null;
        isDofollow: boolean | null;
        relAttributes: string[];
        rank: number | null;
        domainFromRank: number | null;
        pageFromRank: number | null;
        spamScore: number | null;
        firstSeen: string | null;
        lastSeen: string | null;
        isLost: boolean;
        isBroken: boolean;
        linksCount: number | null;
    }[];
}>>;
export declare const getDashboardEmergingQueries: import("@tanstack/react-start").RequiredFetcher<readonly [import("@tanstack/react-start").FunctionMiddlewareAfterServer<{}, unknown, undefined, {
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
    value: {
        connected: boolean;
        hasSearchData: boolean;
        rows: {
            query: string;
            clicks: number;
            impressions: number;
            position: number;
        }[];
        startDate: string;
        endDate: string;
        baselineStartDate: string;
    };
    fetchedAt: string;
    stale: boolean;
    refreshError: null;
} | {
    value: {
        connected: boolean;
        hasSearchData: boolean;
        rows: {
            query: string;
            clicks: number;
            impressions: number;
            position: number;
        }[];
        startDate: string;
        endDate: string;
        baselineStartDate: string;
    };
    fetchedAt: string;
    stale: boolean;
    refreshError: string;
}>>;
export declare const getDashboardLinkActivity: import("@tanstack/react-start").RequiredFetcher<readonly [import("@tanstack/react-start").FunctionMiddlewareAfterServer<{}, unknown, undefined, {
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
    fetchedAt: string;
    stale: boolean;
    refreshError: null;
    value: {
        domain: string | null;
        backlinks: number | null;
        firstSeen: string | null;
    }[];
    kind: "domains";
    links: never[];
} | {
    fetchedAt: string;
    stale: boolean;
    refreshError: string;
    value: {
        domain: string | null;
        backlinks: number | null;
        firstSeen: string | null;
    }[];
    kind: "domains";
    links: never[];
} | {
    fetchedAt: string;
    stale: boolean;
    refreshError: null;
    value: never[];
    kind: "links";
    links: {
        domainFrom: string | null;
        urlFrom: string | null;
        urlTo: string | null;
        anchor: string | null;
        itemType: string | null;
        isDofollow: boolean | null;
        relAttributes: string[];
        rank: number | null;
        domainFromRank: number | null;
        pageFromRank: number | null;
        spamScore: number | null;
        firstSeen: string | null;
        lastSeen: string | null;
        isLost: boolean;
        isBroken: boolean;
        linksCount: number | null;
    }[];
} | {
    fetchedAt: string;
    stale: boolean;
    refreshError: string;
    value: never[];
    kind: "links";
    links: {
        domainFrom: string | null;
        urlFrom: string | null;
        urlTo: string | null;
        anchor: string | null;
        itemType: string | null;
        isDofollow: boolean | null;
        relAttributes: string[];
        rank: number | null;
        domainFromRank: number | null;
        pageFromRank: number | null;
        spamScore: number | null;
        firstSeen: string | null;
        lastSeen: string | null;
        isLost: boolean;
        isBroken: boolean;
        linksCount: number | null;
    }[];
}>>;
