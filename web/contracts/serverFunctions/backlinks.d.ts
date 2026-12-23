export declare const getBacklinksOverview: import("@tanstack/react-start").RequiredFetcher<readonly [import("@tanstack/react-start").FunctionMiddlewareAfterServer<{}, unknown, undefined, {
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
    target: import("zod").ZodString;
    scope: import("zod").ZodOptional<import("zod").ZodPipe<import("zod").ZodEnum<{
        domain: "domain";
        exact_url: "exact_url";
        page: "page";
        subdomains: "subdomains";
        subfolder: "subfolder";
    }>, import("zod").ZodTransform<"domain" | "exact_url" | "subdomains" | "subfolder", "domain" | "exact_url" | "page" | "subdomains" | "subfolder">>>;
    projectId: import("zod").ZodString;
}, import("zod/v4/core").$strip>, Promise<{
    target: string;
    displayTarget: string;
    scope: "domain" | "exact_url" | "subdomains" | "subfolder";
    summary: {
        rank: number | null;
        backlinks: number | null;
        referringPages: number | null;
        referringDomains: number | null;
        brokenBacklinks: number | null;
        brokenPages: number | null;
        backlinksSpamScore: number | null;
        targetSpamScore: number | null;
        newBacklinks: number | null;
        lostBacklinks: number | null;
        newReferringDomains: number | null;
        lostReferringDomains: number | null;
    };
    trends: {
        date: string;
        backlinks: number | null;
        referringDomains: number | null;
        rank: number | null;
    }[];
    newLostTrends: {
        date: string;
        newBacklinks: number | null;
        lostBacklinks: number | null;
        newReferringDomains: number | null;
        lostReferringDomains: number | null;
    }[];
    fetchedAt: string;
}>>;
export declare const getBacklinksRows: import("@tanstack/react-start").RequiredFetcher<readonly [import("@tanstack/react-start").FunctionMiddlewareAfterServer<{}, unknown, undefined, {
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
    target: import("zod").ZodString;
    scope: import("zod").ZodOptional<import("zod").ZodPipe<import("zod").ZodEnum<{
        domain: "domain";
        exact_url: "exact_url";
        page: "page";
        subdomains: "subdomains";
        subfolder: "subfolder";
    }>, import("zod").ZodTransform<"domain" | "exact_url" | "subdomains" | "subfolder", "domain" | "exact_url" | "page" | "subdomains" | "subfolder">>>;
    projectId: import("zod").ZodString;
    page: import("zod").ZodDefault<import("zod").ZodNumber>;
    pageSize: import("zod").ZodDefault<import("zod").ZodNumber>;
    sortOrder: import("zod").ZodDefault<import("zod").ZodEnum<{
        asc: "asc";
        desc: "desc";
    }>>;
    hideSpam: import("zod").ZodOptional<import("zod").ZodBoolean>;
    sortField: import("zod").ZodDefault<import("zod").ZodEnum<{
        domainRank: "domainRank";
        firstSeen: "firstSeen";
        rank: "rank";
        spamScore: "spamScore";
    }>>;
    filters: import("zod").ZodDefault<import("zod").ZodObject<{
        include: import("zod").ZodOptional<import("zod").ZodString>;
        exclude: import("zod").ZodOptional<import("zod").ZodString>;
        minDomainRank: import("zod").ZodOptional<import("zod").ZodUnion<readonly [import("zod").ZodNumber, import("zod").ZodPipe<import("zod").ZodString, import("zod").ZodTransform<number | undefined, string>>]>>;
        maxDomainRank: import("zod").ZodOptional<import("zod").ZodUnion<readonly [import("zod").ZodNumber, import("zod").ZodPipe<import("zod").ZodString, import("zod").ZodTransform<number | undefined, string>>]>>;
        minLinkAuthority: import("zod").ZodOptional<import("zod").ZodUnion<readonly [import("zod").ZodNumber, import("zod").ZodPipe<import("zod").ZodString, import("zod").ZodTransform<number | undefined, string>>]>>;
        maxLinkAuthority: import("zod").ZodOptional<import("zod").ZodUnion<readonly [import("zod").ZodNumber, import("zod").ZodPipe<import("zod").ZodString, import("zod").ZodTransform<number | undefined, string>>]>>;
        minSpamScore: import("zod").ZodOptional<import("zod").ZodUnion<readonly [import("zod").ZodNumber, import("zod").ZodPipe<import("zod").ZodString, import("zod").ZodTransform<number | undefined, string>>]>>;
        maxSpamScore: import("zod").ZodOptional<import("zod").ZodUnion<readonly [import("zod").ZodNumber, import("zod").ZodPipe<import("zod").ZodString, import("zod").ZodTransform<number | undefined, string>>]>>;
        linkType: import("zod").ZodOptional<import("zod").ZodEnum<{
            dofollow: "dofollow";
            nofollow: "nofollow";
        }>>;
        hideLost: import("zod").ZodOptional<import("zod").ZodBoolean>;
        hideBroken: import("zod").ZodOptional<import("zod").ZodBoolean>;
        domainFrom: import("zod").ZodOptional<import("zod").ZodString>;
    }, import("zod/v4/core").$strip>>;
    mode: import("zod").ZodDefault<import("zod").ZodEnum<{
        as_is: "as_is";
        one_per_domain: "one_per_domain";
    }>>;
}, import("zod/v4/core").$strip>, Promise<{
    rows: {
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
    totalCount: number | null;
    hasMore: boolean;
    page: number;
    pageSize: number;
    fetchedAt: string;
}>>;
export declare const getBacklinksReferringDomains: import("@tanstack/react-start").RequiredFetcher<readonly [import("@tanstack/react-start").FunctionMiddlewareAfterServer<{}, unknown, undefined, {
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
    target: import("zod").ZodString;
    scope: import("zod").ZodOptional<import("zod").ZodPipe<import("zod").ZodEnum<{
        domain: "domain";
        exact_url: "exact_url";
        page: "page";
        subdomains: "subdomains";
        subfolder: "subfolder";
    }>, import("zod").ZodTransform<"domain" | "exact_url" | "subdomains" | "subfolder", "domain" | "exact_url" | "page" | "subdomains" | "subfolder">>>;
    projectId: import("zod").ZodString;
    page: import("zod").ZodDefault<import("zod").ZodNumber>;
    pageSize: import("zod").ZodDefault<import("zod").ZodNumber>;
    sortOrder: import("zod").ZodDefault<import("zod").ZodEnum<{
        asc: "asc";
        desc: "desc";
    }>>;
    sortField: import("zod").ZodDefault<import("zod").ZodEnum<{
        backlinks: "backlinks";
        brokenBacklinks: "brokenBacklinks";
        domain: "domain";
        firstSeen: "firstSeen";
        rank: "rank";
        referringPages: "referringPages";
        spamScore: "spamScore";
    }>>;
    filters: import("zod").ZodDefault<import("zod").ZodObject<{
        include: import("zod").ZodOptional<import("zod").ZodString>;
        exclude: import("zod").ZodOptional<import("zod").ZodString>;
        minBacklinks: import("zod").ZodOptional<import("zod").ZodUnion<readonly [import("zod").ZodNumber, import("zod").ZodPipe<import("zod").ZodString, import("zod").ZodTransform<number | undefined, string>>]>>;
        maxBacklinks: import("zod").ZodOptional<import("zod").ZodUnion<readonly [import("zod").ZodNumber, import("zod").ZodPipe<import("zod").ZodString, import("zod").ZodTransform<number | undefined, string>>]>>;
        minRank: import("zod").ZodOptional<import("zod").ZodUnion<readonly [import("zod").ZodNumber, import("zod").ZodPipe<import("zod").ZodString, import("zod").ZodTransform<number | undefined, string>>]>>;
        maxRank: import("zod").ZodOptional<import("zod").ZodUnion<readonly [import("zod").ZodNumber, import("zod").ZodPipe<import("zod").ZodString, import("zod").ZodTransform<number | undefined, string>>]>>;
        minSpamScore: import("zod").ZodOptional<import("zod").ZodUnion<readonly [import("zod").ZodNumber, import("zod").ZodPipe<import("zod").ZodString, import("zod").ZodTransform<number | undefined, string>>]>>;
        maxSpamScore: import("zod").ZodOptional<import("zod").ZodUnion<readonly [import("zod").ZodNumber, import("zod").ZodPipe<import("zod").ZodString, import("zod").ZodTransform<number | undefined, string>>]>>;
    }, import("zod/v4/core").$strip>>;
}, import("zod/v4/core").$strip>, Promise<{
    rows: {
        domain: string | null;
        backlinks: number | null;
        referringPages: number | null;
        rank: number | null;
        spamScore: number | null;
        firstSeen: string | null;
        brokenBacklinks: number | null;
        brokenPages: number | null;
    }[];
    totalCount: number | null;
    hasMore: boolean;
    page: number;
    pageSize: number;
    fetchedAt: string;
}>>;
export declare const getBacklinksTopPages: import("@tanstack/react-start").RequiredFetcher<readonly [import("@tanstack/react-start").FunctionMiddlewareAfterServer<{}, unknown, undefined, {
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
    target: import("zod").ZodString;
    scope: import("zod").ZodOptional<import("zod").ZodPipe<import("zod").ZodEnum<{
        domain: "domain";
        exact_url: "exact_url";
        page: "page";
        subdomains: "subdomains";
        subfolder: "subfolder";
    }>, import("zod").ZodTransform<"domain" | "exact_url" | "subdomains" | "subfolder", "domain" | "exact_url" | "page" | "subdomains" | "subfolder">>>;
    projectId: import("zod").ZodString;
    page: import("zod").ZodDefault<import("zod").ZodNumber>;
    pageSize: import("zod").ZodDefault<import("zod").ZodNumber>;
    sortOrder: import("zod").ZodDefault<import("zod").ZodEnum<{
        asc: "asc";
        desc: "desc";
    }>>;
    sortField: import("zod").ZodDefault<import("zod").ZodEnum<{
        backlinks: "backlinks";
        brokenBacklinks: "brokenBacklinks";
        rank: "rank";
        referringDomains: "referringDomains";
    }>>;
    filters: import("zod").ZodDefault<import("zod").ZodObject<{
        include: import("zod").ZodOptional<import("zod").ZodString>;
        exclude: import("zod").ZodOptional<import("zod").ZodString>;
        minBacklinks: import("zod").ZodOptional<import("zod").ZodUnion<readonly [import("zod").ZodNumber, import("zod").ZodPipe<import("zod").ZodString, import("zod").ZodTransform<number | undefined, string>>]>>;
        maxBacklinks: import("zod").ZodOptional<import("zod").ZodUnion<readonly [import("zod").ZodNumber, import("zod").ZodPipe<import("zod").ZodString, import("zod").ZodTransform<number | undefined, string>>]>>;
        minReferringDomains: import("zod").ZodOptional<import("zod").ZodUnion<readonly [import("zod").ZodNumber, import("zod").ZodPipe<import("zod").ZodString, import("zod").ZodTransform<number | undefined, string>>]>>;
        maxReferringDomains: import("zod").ZodOptional<import("zod").ZodUnion<readonly [import("zod").ZodNumber, import("zod").ZodPipe<import("zod").ZodString, import("zod").ZodTransform<number | undefined, string>>]>>;
        minRank: import("zod").ZodOptional<import("zod").ZodUnion<readonly [import("zod").ZodNumber, import("zod").ZodPipe<import("zod").ZodString, import("zod").ZodTransform<number | undefined, string>>]>>;
        maxRank: import("zod").ZodOptional<import("zod").ZodUnion<readonly [import("zod").ZodNumber, import("zod").ZodPipe<import("zod").ZodString, import("zod").ZodTransform<number | undefined, string>>]>>;
    }, import("zod/v4/core").$strip>>;
}, import("zod/v4/core").$strip>, Promise<{
    rows: {
        page: string | null;
        backlinks: number | null;
        referringDomains: number | null;
        rank: number | null;
        brokenBacklinks: number | null;
    }[];
    totalCount: number | null;
    hasMore: boolean;
    page: number;
    pageSize: number;
    fetchedAt: string;
}>>;
