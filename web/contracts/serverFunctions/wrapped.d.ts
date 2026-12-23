export declare const getSeoWrapped: import("@tanstack/react-start").RequiredFetcher<readonly [import("@tanstack/react-start").FunctionMiddlewareAfterServer<{}, unknown, undefined, {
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
    period: import("../server/features/wrapped/wrappedPerformance").WrappedPeriod;
    wins: import("@/shared/seo-wrapped").WrappedWin[];
    project: {
        name: string;
        domain: string;
    };
    search: {
        clicks: number;
        impressions: number;
        position: number | null;
        prevClicks: number;
        prevImpressions: number;
        prevPosition: number | null;
        weeklyClicks: number[];
        prevWeeklyClicks: number[];
        weeklyImpressions: number[];
        topQuery: {
            key: string;
            clicks: number;
            prevClicks: number;
            weeklyClicks: number[];
            prevWeeklyClicks: number[];
        } | null;
        topPage: {
            key: string;
            clicks: number;
            prevClicks: number;
            weeklyClicks: number[];
            prevWeeklyClicks: number[];
        } | null;
    } | null;
    rankings: {
        compared: number;
        top10Before: number;
        top10Now: number;
        improved: number;
        declined: number;
        climbers: import("../server/features/wrapped/wrappedPerformance").WrappedClimber[];
        weeklyTop10: (number | null)[];
    } | null;
    activity: {
        audits: number;
        pagesCrawled: number;
        rankChecks: number;
        aiChecks: number;
        reports: number;
        savedKeywords: number;
        days: {
            [k: string]: number;
        };
    } | null;
} | null>>;
export declare const getSeoWrappedPopup: import("@tanstack/react-start").RequiredFetcher<readonly [import("@tanstack/react-start").FunctionMiddlewareAfterServer<{}, unknown, undefined, {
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
    period: import("../server/features/wrapped/wrappedPerformance").WrappedPeriod;
    wins: import("@/shared/seo-wrapped").WrappedWin[];
    project: {
        name: string;
        domain: string;
    };
    search: {
        clicks: number;
        impressions: number;
        position: number | null;
        prevClicks: number;
        prevImpressions: number;
        prevPosition: number | null;
        weeklyClicks: number[];
        prevWeeklyClicks: number[];
        weeklyImpressions: number[];
        topQuery: {
            key: string;
            clicks: number;
            prevClicks: number;
            weeklyClicks: number[];
            prevWeeklyClicks: number[];
        } | null;
        topPage: {
            key: string;
            clicks: number;
            prevClicks: number;
            weeklyClicks: number[];
            prevWeeklyClicks: number[];
        } | null;
    } | null;
    rankings: {
        compared: number;
        top10Before: number;
        top10Now: number;
        improved: number;
        declined: number;
        climbers: import("../server/features/wrapped/wrappedPerformance").WrappedClimber[];
        weeklyTop10: (number | null)[];
    } | null;
    activity: {
        audits: number;
        pagesCrawled: number;
        rankChecks: number;
        aiChecks: number;
        reports: number;
        savedKeywords: number;
        days: {
            [k: string]: number;
        };
    } | null;
} | null>>;
export declare const markSeoWrappedSeen: import("@tanstack/react-start").RequiredFetcher<readonly [import("@tanstack/react-start").FunctionMiddlewareAfterServer<{}, unknown, undefined, {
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
