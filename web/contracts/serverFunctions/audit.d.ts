export declare const startAudit: import("@tanstack/react-start").RequiredFetcher<readonly [import("@tanstack/react-start").FunctionMiddlewareAfterServer<{}, unknown, undefined, {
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
    renderJavaScript: import("zod").ZodDefault<import("zod").ZodOptional<import("zod").ZodBoolean>>;
    startUrl: import("zod").ZodString;
    scope: import("zod").ZodOptional<import("zod").ZodEnum<{
        domain: "domain";
        subfolder: "subfolder";
    }>>;
    maxPages: import("zod").ZodDefault<import("zod").ZodOptional<import("zod").ZodNumber>>;
    lighthouseStrategy: import("zod").ZodDefault<import("zod").ZodOptional<import("zod").ZodEnum<{
        auto: "auto";
        none: "none";
    }>>>;
    excludePaths: import("zod").ZodOptional<import("zod").ZodArray<import("zod").ZodString>>;
}, import("zod/v4/core").$strip>, Promise<{
    auditId: string;
    alreadyRunning: true;
} | {
    auditId: string;
    pathPrefix: string | null;
    alreadyRunning: false;
}>>;
export declare const getAuditStatus: import("@tanstack/react-start").RequiredFetcher<readonly [import("@tanstack/react-start").FunctionMiddlewareAfterServer<{}, unknown, undefined, {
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
    auditId: import("zod").ZodString;
}, import("zod/v4/core").$strip>, Promise<{
    id: string;
    trigger: import("@/shared/audit-schedule").AuditTrigger;
    scheduledFor: string | null;
    startUrl: string;
    status: import("@/shared/audit-status").AuditStatus;
    pagesCrawled: number;
    pagesTotal: number;
    lighthouseTotal: number;
    lighthouseCompleted: number;
    lighthouseFailed: number;
    currentPhase: string | null;
    excludePaths: string[];
    pathPrefix: string | null;
    errorCode: string | null;
    startedAt: string;
    completedAt: string | null;
}>>;
export declare const getAuditSummary: import("@tanstack/react-start").RequiredFetcher<readonly [import("@tanstack/react-start").FunctionMiddlewareAfterServer<{}, unknown, undefined, {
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
    auditId: import("zod").ZodString;
}, import("zod/v4/core").$strip>, Promise<{
    audit: {
        id: string;
        trigger: import("@/shared/audit-schedule").AuditTrigger;
        scheduledFor: string | null;
        startUrl: string;
        status: import("@/shared/audit-status").AuditStatus;
        pagesCrawled: number;
        pagesTotal: number;
        startedAt: string;
        completedAt: string | null;
        config: import("../server/lib/audit/types").AuditConfig;
    };
    pageCount: number;
    issueCount: number;
    issueGroups: {
        issueType: string;
        severity: string;
        count: number;
    }[];
    fetchClassCounts: Record<"blocked" | "error" | "ok" | "rate_limited", number>;
    averageResponseMs: number;
    canonicalHost: string;
    lighthouse: {
        id: string;
        auditId: string;
        pageId: string;
        strategy: "desktop" | "mobile";
        performanceScore: number | null;
        accessibilityScore: number | null;
        bestPracticesScore: number | null;
        seoScore: number | null;
        lcpMs: number | null;
        cls: number | null;
        inpMs: number | null;
        ttfbMs: number | null;
        errorMessage: string | null;
        r2Key: string | null;
        payloadSizeBytes: number | null;
        pageUrl: string | null;
    }[];
}>>;
export declare const getAuditPages: import("@tanstack/react-start").RequiredFetcher<readonly [import("@tanstack/react-start").FunctionMiddlewareAfterServer<{}, unknown, undefined, {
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
    auditId: import("zod").ZodString;
    page: import("zod").ZodDefault<import("zod").ZodNumber>;
    pageSize: import("zod").ZodNumber;
    sort: import("zod").ZodDefault<import("zod").ZodEnum<{
        h1Count: "h1Count";
        images: "images";
        responseTimeMs: "responseTimeMs";
        statusCode: "statusCode";
        title: "title";
        url: "url";
        wordCount: "wordCount";
    }>>;
    order: import("zod").ZodDefault<import("zod").ZodEnum<{
        asc: "asc";
        desc: "desc";
    }>>;
    query: import("zod").ZodOptional<import("zod").ZodString>;
    status: import("zod").ZodDefault<import("zod").ZodEnum<{
        all: "all";
        error: "error";
        missing: "missing";
        ok: "ok";
        redirect: "redirect";
    }>>;
    fetchClass: import("zod").ZodDefault<import("zod").ZodEnum<{
        all: "all";
        blocked: "blocked";
        error: "error";
        ok: "ok";
        rate_limited: "rate_limited";
    }>>;
    minWords: import("zod").ZodOptional<import("zod").ZodNullable<import("zod").ZodNumber>>;
    maxWords: import("zod").ZodOptional<import("zod").ZodNullable<import("zod").ZodNumber>>;
    minResponseMs: import("zod").ZodOptional<import("zod").ZodNullable<import("zod").ZodNumber>>;
    maxResponseMs: import("zod").ZodOptional<import("zod").ZodNullable<import("zod").ZodNumber>>;
    missingAlt: import("zod").ZodDefault<import("zod").ZodEnum<{
        all: "all";
        no: "no";
        yes: "yes";
    }>>;
}, import("zod/v4/core").$strip>, Promise<{
    rows: {
        id: string;
        url: string;
        statusCode: number | null;
        redirectUrl: string | null;
        title: string | null;
        metaDescription: string | null;
        h1Count: number;
        wordCount: number;
        imagesTotal: number;
        imagesMissingAlt: number;
        fetchClass: "blocked" | "error" | "ok" | "rate_limited";
        responseTimeMs: number | null;
        isIndexable: boolean;
        crawlDepth: number | null;
        inSitemap: boolean;
        internalLinkCount: number;
        missingTitle: boolean;
    }[];
    totalCount: number;
}>>;
export declare const getAuditIssues: import("@tanstack/react-start").RequiredFetcher<readonly [import("@tanstack/react-start").FunctionMiddlewareAfterServer<{}, unknown, undefined, {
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
    auditId: import("zod").ZodString;
    issueType: import("zod").ZodOptional<import("zod").ZodString>;
    page: import("zod").ZodDefault<import("zod").ZodNumber>;
    pageSize: import("zod").ZodNumber;
}, import("zod/v4/core").$strip>, Promise<{
    id: string;
    pageUrl: string;
    issueType: string;
    severity: "critical" | "info" | "warning";
    detailsJson: string | null;
}[]>>;
export declare const getAuditHistory: import("@tanstack/react-start").RequiredFetcher<readonly [import("@tanstack/react-start").FunctionMiddlewareAfterServer<{}, unknown, undefined, {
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
    trigger: import("@/shared/audit-schedule").AuditTrigger;
    scheduledFor: string | null;
    startUrl: string;
    status: import("@/shared/audit-status").AuditStatus;
    pagesCrawled: number;
    pagesTotal: number;
    ranLighthouse: boolean;
    renderedJavaScript: boolean;
    startedAt: string;
    completedAt: string | null;
}[]>>;
export declare const getCrawlProgress: import("@tanstack/react-start").RequiredFetcher<readonly [import("@tanstack/react-start").FunctionMiddlewareAfterServer<{}, unknown, undefined, {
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
    auditId: import("zod").ZodString;
}, import("zod/v4/core").$strip>, Promise<{
    url: string;
    statusCode: number;
    title: string;
    crawledAt: number;
}[]>>;
export declare const deleteAudit: import("@tanstack/react-start").RequiredFetcher<readonly [import("@tanstack/react-start").FunctionMiddlewareAfterServer<{}, unknown, undefined, {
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
    auditId: import("zod").ZodString;
}, import("zod/v4/core").$strip>, Promise<{
    success: true;
}>>;
export declare const getAuditCapabilities: import("@tanstack/react-start").RequiredFetcher<readonly [import("@tanstack/react-start").FunctionMiddlewareAfterServer<{}, unknown, undefined, {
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
    canRenderJavaScript: boolean;
    canStoreCrawlerAccess: boolean;
}>>;
export declare const getAuditSchedule: import("@tanstack/react-start").RequiredFetcher<readonly [import("@tanstack/react-start").FunctionMiddlewareAfterServer<{}, unknown, undefined, {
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
    schedule: {
        projectId: string;
        scheduleInterval: "manual" | "monthly" | "weekly";
        nextRunAt: string | null;
        startUrl: string;
        scope: "domain" | "subfolder";
        maxPages: number;
        renderJavaScript: boolean;
        lighthouseStrategy: "auto" | "none";
        lastScheduledRunAt: string | null;
        lastSkipReason: import("@/shared/audit-schedule").AuditSkipReason | null;
        retryAfter: string | null;
        revision: number;
        createdAt: string;
        updatedAt: string;
        excludePaths: string[];
    } | null;
    domain: string | null;
    paused: boolean;
    canRunLighthouse: boolean;
    tier: import("../server/features/audit/services/audit-capacity").AuditLimitTier;
    capacity: {
        used: number;
        limit: number;
    } | null;
}>>;
export declare const saveAuditSchedule: import("@tanstack/react-start").RequiredFetcher<readonly [import("@tanstack/react-start").FunctionMiddlewareAfterServer<{}, unknown, undefined, {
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
}, undefined, undefined, undefined>], import("zod").ZodDiscriminatedUnion<[import("zod").ZodObject<{
    projectId: import("zod").ZodString;
    revision: import("zod").ZodNumber;
    scheduleInterval: import("zod").ZodLiteral<"manual">;
}, import("zod/v4/core").$strip>, import("zod").ZodObject<{
    renderJavaScript: import("zod").ZodDefault<import("zod").ZodOptional<import("zod").ZodBoolean>>;
    startUrl: import("zod").ZodString;
    scope: import("zod").ZodOptional<import("zod").ZodEnum<{
        domain: "domain";
        subfolder: "subfolder";
    }>>;
    maxPages: import("zod").ZodDefault<import("zod").ZodOptional<import("zod").ZodNumber>>;
    excludePaths: import("zod").ZodOptional<import("zod").ZodArray<import("zod").ZodString>>;
    projectId: import("zod").ZodString;
    revision: import("zod").ZodNumber;
    scheduleInterval: import("zod").ZodEnum<{
        monthly: "monthly";
        weekly: "weekly";
    }>;
    scheduleTime: import("zod").ZodOptional<import("zod").ZodObject<{
        weekday: import("zod").ZodOptional<import("zod").ZodNumber>;
        hour: import("zod").ZodNumber;
        minute: import("zod").ZodNumber;
        timeZone: import("zod").ZodOptional<import("zod").ZodString>;
    }, import("zod/v4/core").$strip>>;
    lighthouseStrategy: import("zod").ZodDefault<import("zod").ZodEnum<{
        auto: "auto";
        none: "none";
    }>>;
}, import("zod/v4/core").$strip>], "scheduleInterval">, Promise<{
    success: true;
}>>;
