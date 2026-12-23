export declare const getSearchPerformanceReport: import("@tanstack/react-start").RequiredFetcher<readonly [import("@tanstack/react-start").FunctionMiddlewareAfterServer<{}, unknown, undefined, {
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
    through: import("zod").ZodOptional<import("zod").ZodISODate>;
    pageFilter: import("zod").ZodOptional<import("zod").ZodObject<{
        operator: import("zod").ZodEnum<{
            contains: "contains";
            equals: "equals";
        }>;
        expression: import("zod").ZodString;
    }, import("zod/v4/core").$strip>>;
    queryFilter: import("zod").ZodOptional<import("zod").ZodObject<{
        operator: import("zod").ZodEnum<{
            contains: "contains";
            equals: "equals";
        }>;
        expression: import("zod").ZodString;
    }, import("zod/v4/core").$strip>>;
    projectId: import("zod").ZodString;
    searchType: import("zod").ZodDefault<import("zod").ZodEnum<{
        discover: "discover";
        googleNews: "googleNews";
        web: "web";
        webMultimodal: "webMultimodal";
    }>>;
    searchScope: import("zod").ZodDefault<import("zod").ZodEnum<{
        generativeAi: "generativeAi";
        overall: "overall";
    }>>;
    dateRange: import("zod").ZodDefault<import("zod").ZodEnum<{
        last_28_days: "last_28_days";
        last_3_months: "last_3_months";
        last_7_days: "last_7_days";
    }>>;
    device: import("zod").ZodOptional<import("zod").ZodEnum<{
        DESKTOP: "DESKTOP";
        MOBILE: "MOBILE";
        TABLET: "TABLET";
    }>>;
    brand: import("zod").ZodOptional<import("zod").ZodEnum<{
        BRANDED: "BRANDED";
        NON_BRANDED: "NON_BRANDED";
    }>>;
    country: import("zod").ZodOptional<import("zod").ZodPipe<import("zod").ZodString, import("zod").ZodTransform<string, string>>>;
}, import("zod/v4/core").$strip>, Promise<{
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
})>>;
/**
 * Opportunities (queries whose best-ranking page falls in the requested
 * position band, default 5–20), filtered server-side over GSC's top 25,000
 * query+page rows before capping at 100 by impressions. Separate from the
 * overview report so changing the position band only re-runs this single
 * Search Console call.
 */
export declare const getSearchPerformanceOpportunities: import("@tanstack/react-start").RequiredFetcher<readonly [import("@tanstack/react-start").FunctionMiddlewareAfterServer<{}, unknown, undefined, {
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
    through: import("zod").ZodOptional<import("zod").ZodISODate>;
    pageFilter: import("zod").ZodOptional<import("zod").ZodObject<{
        operator: import("zod").ZodEnum<{
            contains: "contains";
            equals: "equals";
        }>;
        expression: import("zod").ZodString;
    }, import("zod/v4/core").$strip>>;
    queryFilter: import("zod").ZodOptional<import("zod").ZodObject<{
        operator: import("zod").ZodEnum<{
            contains: "contains";
            equals: "equals";
        }>;
        expression: import("zod").ZodString;
    }, import("zod/v4/core").$strip>>;
    projectId: import("zod").ZodString;
    searchType: import("zod").ZodDefault<import("zod").ZodEnum<{
        discover: "discover";
        googleNews: "googleNews";
        web: "web";
        webMultimodal: "webMultimodal";
    }>>;
    searchScope: import("zod").ZodDefault<import("zod").ZodEnum<{
        generativeAi: "generativeAi";
        overall: "overall";
    }>>;
    dateRange: import("zod").ZodDefault<import("zod").ZodEnum<{
        last_28_days: "last_28_days";
        last_3_months: "last_3_months";
        last_7_days: "last_7_days";
    }>>;
    device: import("zod").ZodOptional<import("zod").ZodEnum<{
        DESKTOP: "DESKTOP";
        MOBILE: "MOBILE";
        TABLET: "TABLET";
    }>>;
    brand: import("zod").ZodOptional<import("zod").ZodEnum<{
        BRANDED: "BRANDED";
        NON_BRANDED: "NON_BRANDED";
    }>>;
    country: import("zod").ZodOptional<import("zod").ZodPipe<import("zod").ZodString, import("zod").ZodTransform<string, string>>>;
    minPosition: import("zod").ZodOptional<import("zod").ZodNumber>;
    maxPosition: import("zod").ZodOptional<import("zod").ZodNumber>;
}, import("zod/v4/core").$strip>, Promise<{
    connected: false;
} | ({
    connected: true;
} & {
    rows: {
        query: string;
        page: string;
        clicks: number;
        impressions: number;
        position: number;
    }[];
    hasMore: boolean;
})>>;
export declare const getSearchPerformanceTable: import("@tanstack/react-start").RequiredFetcher<readonly [import("@tanstack/react-start").FunctionMiddlewareAfterServer<{}, unknown, undefined, {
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
    through: import("zod").ZodOptional<import("zod").ZodISODate>;
    pageFilter: import("zod").ZodOptional<import("zod").ZodObject<{
        operator: import("zod").ZodEnum<{
            contains: "contains";
            equals: "equals";
        }>;
        expression: import("zod").ZodString;
    }, import("zod/v4/core").$strip>>;
    queryFilter: import("zod").ZodOptional<import("zod").ZodObject<{
        operator: import("zod").ZodEnum<{
            contains: "contains";
            equals: "equals";
        }>;
        expression: import("zod").ZodString;
    }, import("zod/v4/core").$strip>>;
    projectId: import("zod").ZodString;
    searchType: import("zod").ZodDefault<import("zod").ZodEnum<{
        discover: "discover";
        googleNews: "googleNews";
        web: "web";
        webMultimodal: "webMultimodal";
    }>>;
    searchScope: import("zod").ZodDefault<import("zod").ZodEnum<{
        generativeAi: "generativeAi";
        overall: "overall";
    }>>;
    dateRange: import("zod").ZodDefault<import("zod").ZodEnum<{
        last_28_days: "last_28_days";
        last_3_months: "last_3_months";
        last_7_days: "last_7_days";
    }>>;
    device: import("zod").ZodOptional<import("zod").ZodEnum<{
        DESKTOP: "DESKTOP";
        MOBILE: "MOBILE";
        TABLET: "TABLET";
    }>>;
    brand: import("zod").ZodOptional<import("zod").ZodEnum<{
        BRANDED: "BRANDED";
        NON_BRANDED: "NON_BRANDED";
    }>>;
    country: import("zod").ZodOptional<import("zod").ZodPipe<import("zod").ZodString, import("zod").ZodTransform<string, string>>>;
    dimension: import("zod").ZodEnum<{
        page: "page";
        query: "query";
    }>;
    page: import("zod").ZodDefault<import("zod").ZodNumber>;
    pageSize: import("zod").ZodDefault<import("zod").ZodNumber>;
}, import("zod/v4/core").$strip>, Promise<{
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
})>>;
/**
 * The full queries/pages dataset for CSV/Sheets export (capped at
 * EXPORT_ROW_LIMIT), rather than only the visible page.
 */
export declare const exportSearchPerformanceTable: import("@tanstack/react-start").RequiredFetcher<readonly [import("@tanstack/react-start").FunctionMiddlewareAfterServer<{}, unknown, undefined, {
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
    through: import("zod").ZodOptional<import("zod").ZodISODate>;
    pageFilter: import("zod").ZodOptional<import("zod").ZodObject<{
        operator: import("zod").ZodEnum<{
            contains: "contains";
            equals: "equals";
        }>;
        expression: import("zod").ZodString;
    }, import("zod/v4/core").$strip>>;
    queryFilter: import("zod").ZodOptional<import("zod").ZodObject<{
        operator: import("zod").ZodEnum<{
            contains: "contains";
            equals: "equals";
        }>;
        expression: import("zod").ZodString;
    }, import("zod/v4/core").$strip>>;
    projectId: import("zod").ZodString;
    searchType: import("zod").ZodDefault<import("zod").ZodEnum<{
        discover: "discover";
        googleNews: "googleNews";
        web: "web";
        webMultimodal: "webMultimodal";
    }>>;
    searchScope: import("zod").ZodDefault<import("zod").ZodEnum<{
        generativeAi: "generativeAi";
        overall: "overall";
    }>>;
    dateRange: import("zod").ZodDefault<import("zod").ZodEnum<{
        last_28_days: "last_28_days";
        last_3_months: "last_3_months";
        last_7_days: "last_7_days";
    }>>;
    device: import("zod").ZodOptional<import("zod").ZodEnum<{
        DESKTOP: "DESKTOP";
        MOBILE: "MOBILE";
        TABLET: "TABLET";
    }>>;
    brand: import("zod").ZodOptional<import("zod").ZodEnum<{
        BRANDED: "BRANDED";
        NON_BRANDED: "NON_BRANDED";
    }>>;
    country: import("zod").ZodOptional<import("zod").ZodPipe<import("zod").ZodString, import("zod").ZodTransform<string, string>>>;
    dimension: import("zod").ZodEnum<{
        page: "page";
        query: "query";
    }>;
}, import("zod/v4/core").$strip>, Promise<{
    dimension: "page" | "query";
    rows: {
        key: string;
        clicks: number;
        impressions: number;
        ctr: number;
        position: number;
    }[];
}>>;
/**
 * The queries or pages that gained and lost the most clicks against the
 * previous period, under the page's filters.
 */
export declare const getSearchPerformanceChanges: import("@tanstack/react-start").RequiredFetcher<readonly [import("@tanstack/react-start").FunctionMiddlewareAfterServer<{}, unknown, undefined, {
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
    through: import("zod").ZodOptional<import("zod").ZodISODate>;
    pageFilter: import("zod").ZodOptional<import("zod").ZodObject<{
        operator: import("zod").ZodEnum<{
            contains: "contains";
            equals: "equals";
        }>;
        expression: import("zod").ZodString;
    }, import("zod/v4/core").$strip>>;
    queryFilter: import("zod").ZodOptional<import("zod").ZodObject<{
        operator: import("zod").ZodEnum<{
            contains: "contains";
            equals: "equals";
        }>;
        expression: import("zod").ZodString;
    }, import("zod/v4/core").$strip>>;
    projectId: import("zod").ZodString;
    searchType: import("zod").ZodDefault<import("zod").ZodEnum<{
        discover: "discover";
        googleNews: "googleNews";
        web: "web";
        webMultimodal: "webMultimodal";
    }>>;
    searchScope: import("zod").ZodDefault<import("zod").ZodEnum<{
        generativeAi: "generativeAi";
        overall: "overall";
    }>>;
    dateRange: import("zod").ZodDefault<import("zod").ZodEnum<{
        last_28_days: "last_28_days";
        last_3_months: "last_3_months";
        last_7_days: "last_7_days";
    }>>;
    device: import("zod").ZodOptional<import("zod").ZodEnum<{
        DESKTOP: "DESKTOP";
        MOBILE: "MOBILE";
        TABLET: "TABLET";
    }>>;
    brand: import("zod").ZodOptional<import("zod").ZodEnum<{
        BRANDED: "BRANDED";
        NON_BRANDED: "NON_BRANDED";
    }>>;
    country: import("zod").ZodOptional<import("zod").ZodPipe<import("zod").ZodString, import("zod").ZodTransform<string, string>>>;
    dimension: import("zod").ZodEnum<{
        page: "page";
        query: "query";
    }>;
}, import("zod/v4/core").$strip>, Promise<{
    connected: false;
} | ({
    connected: true;
} & {
    gained: {
        key: string;
        clicks: number;
        prevClicks: number;
        position: number | null;
        prevPosition: number | null;
    }[];
    lost: {
        key: string;
        clicks: number;
        prevClicks: number;
        position: number | null;
        prevPosition: number | null;
    }[];
})>>;
/**
 * One query or page under the page's filters: its totals and daily trend for
 * both periods, and the pages that rank for the query (or the queries the page
 * ranks for). Views without queries skip the related list.
 */
export declare const getSearchPerformanceDetail: import("@tanstack/react-start").RequiredFetcher<readonly [import("@tanstack/react-start").FunctionMiddlewareAfterServer<{}, unknown, undefined, {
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
    through: import("zod").ZodOptional<import("zod").ZodISODate>;
    pageFilter: import("zod").ZodOptional<import("zod").ZodObject<{
        operator: import("zod").ZodEnum<{
            contains: "contains";
            equals: "equals";
        }>;
        expression: import("zod").ZodString;
    }, import("zod/v4/core").$strip>>;
    queryFilter: import("zod").ZodOptional<import("zod").ZodObject<{
        operator: import("zod").ZodEnum<{
            contains: "contains";
            equals: "equals";
        }>;
        expression: import("zod").ZodString;
    }, import("zod/v4/core").$strip>>;
    projectId: import("zod").ZodString;
    searchType: import("zod").ZodDefault<import("zod").ZodEnum<{
        discover: "discover";
        googleNews: "googleNews";
        web: "web";
        webMultimodal: "webMultimodal";
    }>>;
    searchScope: import("zod").ZodDefault<import("zod").ZodEnum<{
        generativeAi: "generativeAi";
        overall: "overall";
    }>>;
    dateRange: import("zod").ZodDefault<import("zod").ZodEnum<{
        last_28_days: "last_28_days";
        last_3_months: "last_3_months";
        last_7_days: "last_7_days";
    }>>;
    device: import("zod").ZodOptional<import("zod").ZodEnum<{
        DESKTOP: "DESKTOP";
        MOBILE: "MOBILE";
        TABLET: "TABLET";
    }>>;
    brand: import("zod").ZodOptional<import("zod").ZodEnum<{
        BRANDED: "BRANDED";
        NON_BRANDED: "NON_BRANDED";
    }>>;
    country: import("zod").ZodOptional<import("zod").ZodPipe<import("zod").ZodString, import("zod").ZodTransform<string, string>>>;
    dimension: import("zod").ZodEnum<{
        page: "page";
        query: "query";
    }>;
    key: import("zod").ZodString;
}, import("zod/v4/core").$strip>, Promise<{
    connected: false;
} | ({
    connected: true;
} & {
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
    related: {
        key: string;
        clicks: number;
        impressions: number;
        ctr: number;
        position: number;
    }[];
})>>;
