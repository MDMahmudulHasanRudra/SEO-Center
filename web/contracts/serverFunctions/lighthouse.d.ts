export declare const getAuditLighthouseIssues: import("@tanstack/react-start").RequiredFetcher<readonly [import("@tanstack/react-start").FunctionMiddlewareAfterServer<{}, unknown, undefined, {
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
    resultId: import("zod").ZodString;
}, import("zod/v4/core").$strip>, Promise<{
    id: string;
    finalUrl: string;
    strategy: "desktop" | "mobile";
    createdAt: string;
    hasIssueDetails: boolean;
    scores: {
        performance: number | null;
        accessibility: number | null;
        "best-practices": number | null;
        seo: number | null;
    } | null;
    metrics: {
        firstContentfulPaint: {
            score: number | null;
            displayValue: string | null;
            numericValue: number | null;
        };
        largestContentfulPaint: {
            score: number | null;
            displayValue: string | null;
            numericValue: number | null;
        };
        totalBlockingTime: {
            score: number | null;
            displayValue: string | null;
            numericValue: number | null;
        };
        cumulativeLayoutShift: {
            score: number | null;
            displayValue: string | null;
            numericValue: number | null;
        };
        speedIndex: {
            score: number | null;
            displayValue: string | null;
            numericValue: number | null;
        };
        timeToInteractive: {
            score: number | null;
            displayValue: string | null;
            numericValue: number | null;
        };
        interactionToNextPaint: {
            score: number | null;
            displayValue: string | null;
            numericValue: number | null;
        };
        serverResponseTime: {
            score: number | null;
            displayValue: string | null;
            numericValue: number | null;
        };
    } | null;
    issues: {
        category: "accessibility" | "best-practices" | "performance" | "seo";
        auditKey: string;
        title: string;
        description: string;
        score: number | null;
        scoreDisplayMode: string | null;
        displayValue: string | null;
        impactMs: number | null;
        impactBytes: number | null;
        severity: "critical" | "info" | "warning";
        items: string[];
    }[];
}>>;
export declare const exportAuditLighthouseIssues: import("@tanstack/react-start").RequiredFetcher<readonly [import("@tanstack/react-start").FunctionMiddlewareAfterServer<{}, unknown, undefined, {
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
    resultId: import("zod").ZodString;
    mode: import("zod").ZodEnum<{
        category: "category";
        full: "full";
        issues: "issues";
    }>;
    category: import("zod").ZodOptional<import("zod").ZodEnum<{
        accessibility: "accessibility";
        "best-practices": "best-practices";
        performance: "performance";
        seo: "seo";
    }>>;
}, import("zod/v4/core").$strip>, Promise<{
    filename: string;
    content: string;
}>>;
