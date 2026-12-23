export declare const saveProjectWebsiteSetup: import("@tanstack/react-start").RequiredFetcher<readonly [import("@tanstack/react-start").FunctionMiddlewareAfterServer<{}, unknown, undefined, {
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
    name: import("zod").ZodString;
    domain: import("zod").ZodString;
    overview: import("zod").ZodString;
    projectId: import("zod").ZodString;
    suggestedTopics: import("zod").ZodOptional<import("zod").ZodArray<import("zod").ZodObject<{
        name: import("zod").ZodString;
        prompts: import("zod").ZodArray<import("zod").ZodString>;
    }, import("zod/v4/core").$strip>>>;
    suggestedKeywords: import("zod").ZodOptional<import("zod").ZodArray<import("zod").ZodString>>;
    competitors: import("zod").ZodArray<import("zod").ZodObject<{
        domain: import("zod").ZodString;
        name: import("zod").ZodOptional<import("zod").ZodString>;
        notes: import("zod").ZodDefault<import("zod").ZodString>;
    }, import("zod/v4/core").$strip>>;
}, import("zod/v4/core").$strip>, Promise<{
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
}>>;
