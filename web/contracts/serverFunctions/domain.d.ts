export declare const getDomainOverview: import("@tanstack/react-start").RequiredFetcher<readonly [import("@tanstack/react-start").FunctionMiddlewareAfterServer<{}, unknown, undefined, {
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
    domain: import("zod").ZodString;
    scope: import("zod").ZodOptional<import("zod").ZodEnum<{
        domain: "domain";
        exact_url: "exact_url";
        subdomains: "subdomains";
        subfolder: "subfolder";
    }>>;
    locationCode: import("zod").ZodOptional<import("zod").ZodNumber>;
    languageCode: import("zod").ZodOptional<import("zod").ZodString>;
}, import("zod/v4/core").$strip>, Promise<{
    domain: string;
    organicTraffic: number | null;
    organicKeywords: number | null;
    hasData: boolean;
    fetchedAt: string;
} & {
    scope: import("@/shared/researchScope").ResearchScope;
    displayTarget: string;
}>>;
export declare const getDomainKeywordSuggestions: import("@tanstack/react-start").RequiredFetcher<readonly [import("@tanstack/react-start").FunctionMiddlewareAfterServer<{}, unknown, undefined, {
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
    domain: import("zod").ZodString;
    scope: import("zod").ZodOptional<import("zod").ZodEnum<{
        domain: "domain";
        exact_url: "exact_url";
        subdomains: "subdomains";
        subfolder: "subfolder";
    }>>;
    locationCode: import("zod").ZodOptional<import("zod").ZodNumber>;
    languageCode: import("zod").ZodOptional<import("zod").ZodString>;
}, import("zod/v4/core").$strip>, Promise<{
    keyword: string;
    position: number | null;
    searchVolume: number | null;
    traffic: number | null;
    cpc: number | null;
    keywordDifficulty: number | null;
}[]>>;
export declare const getDomainKeywordsPage: import("@tanstack/react-start").RequiredFetcher<readonly [import("@tanstack/react-start").FunctionMiddlewareAfterServer<{}, unknown, undefined, {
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
    domain: import("zod").ZodString;
    scope: import("zod").ZodOptional<import("zod").ZodEnum<{
        domain: "domain";
        exact_url: "exact_url";
        subdomains: "subdomains";
        subfolder: "subfolder";
    }>>;
    locationCode: import("zod").ZodOptional<import("zod").ZodNumber>;
    languageCode: import("zod").ZodOptional<import("zod").ZodString>;
    page: import("zod").ZodDefault<import("zod").ZodNumber>;
    pageSize: import("zod").ZodDefault<import("zod").ZodNumber>;
    sortMode: import("zod").ZodDefault<import("zod").ZodEnum<{
        cpc: "cpc";
        rank: "rank";
        score: "score";
        traffic: "traffic";
        volume: "volume";
    }>>;
    sortOrder: import("zod").ZodDefault<import("zod").ZodEnum<{
        asc: "asc";
        desc: "desc";
    }>>;
    filters: import("zod").ZodDefault<import("zod").ZodObject<{
        include: import("zod").ZodOptional<import("zod").ZodString>;
        exclude: import("zod").ZodOptional<import("zod").ZodString>;
        minTraffic: import("zod").ZodOptional<import("zod").ZodUnion<readonly [import("zod").ZodNumber, import("zod").ZodPipe<import("zod").ZodString, import("zod").ZodTransform<number | undefined, string>>]>>;
        maxTraffic: import("zod").ZodOptional<import("zod").ZodUnion<readonly [import("zod").ZodNumber, import("zod").ZodPipe<import("zod").ZodString, import("zod").ZodTransform<number | undefined, string>>]>>;
        minVol: import("zod").ZodOptional<import("zod").ZodUnion<readonly [import("zod").ZodNumber, import("zod").ZodPipe<import("zod").ZodString, import("zod").ZodTransform<number | undefined, string>>]>>;
        maxVol: import("zod").ZodOptional<import("zod").ZodUnion<readonly [import("zod").ZodNumber, import("zod").ZodPipe<import("zod").ZodString, import("zod").ZodTransform<number | undefined, string>>]>>;
        minCpc: import("zod").ZodOptional<import("zod").ZodUnion<readonly [import("zod").ZodNumber, import("zod").ZodPipe<import("zod").ZodString, import("zod").ZodTransform<number | undefined, string>>]>>;
        maxCpc: import("zod").ZodOptional<import("zod").ZodUnion<readonly [import("zod").ZodNumber, import("zod").ZodPipe<import("zod").ZodString, import("zod").ZodTransform<number | undefined, string>>]>>;
        minKd: import("zod").ZodOptional<import("zod").ZodUnion<readonly [import("zod").ZodNumber, import("zod").ZodPipe<import("zod").ZodString, import("zod").ZodTransform<number | undefined, string>>]>>;
        maxKd: import("zod").ZodOptional<import("zod").ZodUnion<readonly [import("zod").ZodNumber, import("zod").ZodPipe<import("zod").ZodString, import("zod").ZodTransform<number | undefined, string>>]>>;
        minRank: import("zod").ZodOptional<import("zod").ZodUnion<readonly [import("zod").ZodNumber, import("zod").ZodPipe<import("zod").ZodString, import("zod").ZodTransform<number | undefined, string>>]>>;
        maxRank: import("zod").ZodOptional<import("zod").ZodUnion<readonly [import("zod").ZodNumber, import("zod").ZodPipe<import("zod").ZodString, import("zod").ZodTransform<number | undefined, string>>]>>;
    }, import("zod/v4/core").$strip>>;
    search: import("zod").ZodOptional<import("zod").ZodString>;
}, import("zod/v4/core").$strip>, Promise<{
    domain: string;
    page: number;
    pageSize: number;
    totalCount: number | null;
    hasMore: boolean;
    keywords: {
        keyword: string;
        position: number | null;
        searchVolume: number | null;
        traffic: number | null;
        cpc: number | null;
        url: string | null;
        relativeUrl: string | null;
        keywordDifficulty: number | null;
    }[];
    fetchedAt: string;
}>>;
export declare const getDomainPagesPage: import("@tanstack/react-start").RequiredFetcher<readonly [import("@tanstack/react-start").FunctionMiddlewareAfterServer<{}, unknown, undefined, {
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
    domain: import("zod").ZodString;
    scope: import("zod").ZodOptional<import("zod").ZodEnum<{
        domain: "domain";
        exact_url: "exact_url";
        subdomains: "subdomains";
        subfolder: "subfolder";
    }>>;
    locationCode: import("zod").ZodOptional<import("zod").ZodNumber>;
    languageCode: import("zod").ZodOptional<import("zod").ZodString>;
    page: import("zod").ZodDefault<import("zod").ZodNumber>;
    pageSize: import("zod").ZodDefault<import("zod").ZodNumber>;
    sortMode: import("zod").ZodDefault<import("zod").ZodEnum<{
        keywords: "keywords";
        traffic: "traffic";
    }>>;
    sortOrder: import("zod").ZodDefault<import("zod").ZodEnum<{
        asc: "asc";
        desc: "desc";
    }>>;
    filters: import("zod").ZodDefault<import("zod").ZodObject<{
        include: import("zod").ZodOptional<import("zod").ZodString>;
        exclude: import("zod").ZodOptional<import("zod").ZodString>;
        minTraffic: import("zod").ZodOptional<import("zod").ZodUnion<readonly [import("zod").ZodNumber, import("zod").ZodPipe<import("zod").ZodString, import("zod").ZodTransform<number | undefined, string>>]>>;
        maxTraffic: import("zod").ZodOptional<import("zod").ZodUnion<readonly [import("zod").ZodNumber, import("zod").ZodPipe<import("zod").ZodString, import("zod").ZodTransform<number | undefined, string>>]>>;
        minVol: import("zod").ZodOptional<import("zod").ZodUnion<readonly [import("zod").ZodNumber, import("zod").ZodPipe<import("zod").ZodString, import("zod").ZodTransform<number | undefined, string>>]>>;
        maxVol: import("zod").ZodOptional<import("zod").ZodUnion<readonly [import("zod").ZodNumber, import("zod").ZodPipe<import("zod").ZodString, import("zod").ZodTransform<number | undefined, string>>]>>;
        minCpc: import("zod").ZodOptional<import("zod").ZodUnion<readonly [import("zod").ZodNumber, import("zod").ZodPipe<import("zod").ZodString, import("zod").ZodTransform<number | undefined, string>>]>>;
        maxCpc: import("zod").ZodOptional<import("zod").ZodUnion<readonly [import("zod").ZodNumber, import("zod").ZodPipe<import("zod").ZodString, import("zod").ZodTransform<number | undefined, string>>]>>;
        minKd: import("zod").ZodOptional<import("zod").ZodUnion<readonly [import("zod").ZodNumber, import("zod").ZodPipe<import("zod").ZodString, import("zod").ZodTransform<number | undefined, string>>]>>;
        maxKd: import("zod").ZodOptional<import("zod").ZodUnion<readonly [import("zod").ZodNumber, import("zod").ZodPipe<import("zod").ZodString, import("zod").ZodTransform<number | undefined, string>>]>>;
        minRank: import("zod").ZodOptional<import("zod").ZodUnion<readonly [import("zod").ZodNumber, import("zod").ZodPipe<import("zod").ZodString, import("zod").ZodTransform<number | undefined, string>>]>>;
        maxRank: import("zod").ZodOptional<import("zod").ZodUnion<readonly [import("zod").ZodNumber, import("zod").ZodPipe<import("zod").ZodString, import("zod").ZodTransform<number | undefined, string>>]>>;
    }, import("zod/v4/core").$strip>>;
    search: import("zod").ZodOptional<import("zod").ZodString>;
}, import("zod/v4/core").$strip>, Promise<{
    domain: string;
    page: number;
    pageSize: number;
    totalCount: number | null;
    hasMore: boolean;
    pages: {
        page: string;
        relativePath: string | null;
        organicTraffic: number | null;
        keywords: number | null;
    }[];
    fetchedAt: string;
}>>;
