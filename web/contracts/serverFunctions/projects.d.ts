import { z } from "zod";
export declare const getProjects: import("@tanstack/react-start").OptionalFetcher<readonly [import("@tanstack/react-start").FunctionMiddlewareAfterServer<{}, unknown, undefined, import("../middleware/ensure-user/types").EnsuredUserContext, undefined, undefined, undefined>], undefined, Promise<{
    id: string;
    name: string;
    brandName: string | null;
    domain: string | null;
    locationCode: number;
    languageCode: string;
    createdAt: string;
}[]>>;
export declare const createProject: import("@tanstack/react-start").RequiredFetcher<readonly [import("@tanstack/react-start").FunctionMiddlewareAfterServer<{}, unknown, undefined, import("../middleware/ensure-user/types").EnsuredUserContext, undefined, undefined, undefined>], z.ZodObject<{
    name: z.ZodString;
    domain: z.ZodOptional<z.ZodPipe<z.ZodString, z.ZodTransform<string | undefined, string>>>;
    locationCode: z.ZodOptional<z.ZodNumber>;
    languageCode: z.ZodOptional<z.ZodString>;
}, z.core.$strip>, Promise<{
    id: string;
    name: string;
    brandName: string | null;
    domain: string | null;
    locationCode: number;
    languageCode: string;
    createdAt: string;
    initialAudit: {
        readonly code?: undefined;
        status: "pending";
    } | {
        readonly code?: undefined;
        status: "started";
    } | {
        status: "unavailable";
        code: "AI_SEARCH_BILLING_ISSUE" | "AI_VISIBILITY_ERROR" | "AUDIT_ALREADY_RUNNING" | "AUDIT_CAPACITY_REACHED" | "AUDIT_PAGE_LIMIT_EXCEEDED" | "AUDIT_RENDERING_UNAVAILABLE" | "AUTH_CONFIG_MISSING" | "BACKLINKS_BILLING_ISSUE" | "CONFLICT" | "CRAWL_TARGET_BLOCKED" | "DATAFORSEO_AUTH_FAILED" | "FORBIDDEN" | "INSUFFICIENT_CREDITS" | "INTERNAL_ERROR" | "NOT_FOUND" | "PAYMENT_ACTION_REQUIRED" | "PAYMENT_METHOD_REQUIRED" | "PAYMENT_REQUIRED" | "RATE_LIMITED" | "SUBREQUEST_LIMIT" | "UNAUTHENTICATED" | "UNKNOWN_LOCATION" | "UPSTREAM_UNAVAILABLE" | "VALIDATION_ERROR";
    } | null;
}>>;
export declare const updateProject: import("@tanstack/react-start").RequiredFetcher<readonly [import("@tanstack/react-start").FunctionMiddlewareAfterServer<{}, unknown, undefined, {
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
}, undefined, undefined, undefined>], z.ZodObject<{
    projectId: z.ZodString;
    name: z.ZodString;
    brandName: z.ZodOptional<z.ZodString>;
    domain: z.ZodOptional<z.ZodPipe<z.ZodString, z.ZodTransform<string | undefined, string>>>;
    locationCode: z.ZodOptional<z.ZodNumber>;
    languageCode: z.ZodOptional<z.ZodString>;
}, z.core.$strip>, Promise<{
    id: string;
    name: string;
    brandName: string | null;
    domain: string | null;
    locationCode: number;
    languageCode: string;
    createdAt: string;
    initialAudit: {
        readonly code?: undefined;
        status: "pending";
    } | {
        readonly code?: undefined;
        status: "started";
    } | {
        status: "unavailable";
        code: "AI_SEARCH_BILLING_ISSUE" | "AI_VISIBILITY_ERROR" | "AUDIT_ALREADY_RUNNING" | "AUDIT_CAPACITY_REACHED" | "AUDIT_PAGE_LIMIT_EXCEEDED" | "AUDIT_RENDERING_UNAVAILABLE" | "AUTH_CONFIG_MISSING" | "BACKLINKS_BILLING_ISSUE" | "CONFLICT" | "CRAWL_TARGET_BLOCKED" | "DATAFORSEO_AUTH_FAILED" | "FORBIDDEN" | "INSUFFICIENT_CREDITS" | "INTERNAL_ERROR" | "NOT_FOUND" | "PAYMENT_ACTION_REQUIRED" | "PAYMENT_METHOD_REQUIRED" | "PAYMENT_REQUIRED" | "RATE_LIMITED" | "SUBREQUEST_LIMIT" | "UNAUTHENTICATED" | "UNKNOWN_LOCATION" | "UPSTREAM_UNAVAILABLE" | "VALIDATION_ERROR";
    } | null;
}>>;
export declare const saveOnboardingWebsite: import("@tanstack/react-start").RequiredFetcher<readonly [import("@tanstack/react-start").FunctionMiddlewareAfterServer<{}, unknown, undefined, {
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
}, undefined, undefined, undefined>], z.ZodObject<{
    projectId: z.ZodString;
    domain: z.ZodString;
    locationCode: z.ZodNumber;
    languageCode: z.ZodString;
}, z.core.$strip>, Promise<{
    id: string;
    name: string;
    brandName: string | null;
    domain: string | null;
    locationCode: number;
    languageCode: string;
    createdAt: string;
}>>;
export declare const archiveProject: import("@tanstack/react-start").RequiredFetcher<readonly [import("@tanstack/react-start").FunctionMiddlewareAfterServer<{}, unknown, undefined, {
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
}, undefined, undefined, undefined>], z.ZodObject<{
    projectId: z.ZodString;
}, z.core.$strip>, Promise<{
    success: boolean;
}>>;
export declare const getArchivedProjects: import("@tanstack/react-start").OptionalFetcher<readonly [import("@tanstack/react-start").FunctionMiddlewareAfterServer<{}, unknown, undefined, import("../middleware/ensure-user/types").EnsuredUserContext, undefined, undefined, undefined>], undefined, Promise<{
    id: string;
    name: string;
    brandName: string | null;
    domain: string | null;
    locationCode: number;
    languageCode: string;
    createdAt: string;
}[] | []>>;
export declare const restoreProject: import("@tanstack/react-start").RequiredFetcher<readonly [import("@tanstack/react-start").FunctionMiddlewareAfterServer<{}, unknown, undefined, import("../middleware/ensure-user/types").EnsuredUserContext, undefined, undefined, undefined>], z.ZodObject<{
    archivedProjectId: z.ZodString;
}, z.core.$strip>, Promise<{
    success: boolean;
}>>;
export declare const deleteArchivedProject: import("@tanstack/react-start").RequiredFetcher<readonly [import("@tanstack/react-start").FunctionMiddlewareAfterServer<{}, unknown, undefined, import("../middleware/ensure-user/types").EnsuredUserContext, undefined, undefined, undefined>], z.ZodObject<{
    archivedProjectId: z.ZodString;
}, z.core.$strip>, Promise<{
    success: boolean;
}>>;
export declare const getProjectAccess: import("@tanstack/react-start").RequiredFetcher<readonly [import("@tanstack/react-start").FunctionMiddlewareAfterServer<{}, unknown, undefined, import("../middleware/ensure-user/types").EnsuredUserContext, undefined, undefined, undefined>], z.ZodObject<{
    projectId: z.ZodString;
}, z.core.$strip>, Promise<{
    id: string;
    name: string;
    brandName: string | null;
    domain: string | null;
    locationCode: number;
    languageCode: string;
    createdAt: string;
}>>;
export declare const rememberLastProject: import("@tanstack/react-start").RequiredFetcher<readonly [import("@tanstack/react-start").FunctionMiddlewareAfterServer<{}, unknown, undefined, {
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
}, undefined, undefined, undefined>], z.ZodObject<{
    projectId: z.ZodString;
}, z.core.$strip>, Promise<void>>;
