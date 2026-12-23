import { z } from "zod";
import { AnalyticsProvider } from "@/shared/analytics";
export declare const getUmamiConnection: import("@tanstack/react-start").RequiredFetcher<readonly [import("@tanstack/react-start").FunctionMiddlewareAfterServer<{}, unknown, undefined, {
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
        analyticsProvider: AnalyticsProvider | null;
    };
    projectId: string;
}, undefined, undefined, undefined>], z.ZodObject<{
    projectId: z.ZodString;
}, z.core.$strip>, Promise<{
    connected: boolean;
    canManage: boolean;
    keyOnGateway: boolean;
    ready: boolean;
    host: string | null;
    siteName: string | null;
    apiKeyHint: string | null;
}>>;
/** The Umami websites an entered address and key can view. Saves nothing. */
export declare const listUmamiWebsites: import("@tanstack/react-start").RequiredFetcher<readonly [import("@tanstack/react-start").FunctionMiddlewareAfterServer<{}, unknown, undefined, {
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
        analyticsProvider: AnalyticsProvider | null;
    };
    projectId: string;
}, undefined, undefined, undefined>], z.ZodObject<{
    projectId: z.ZodString;
    host: z.ZodString;
    apiKey: z.ZodNullable<z.ZodString>;
}, z.core.$strip>, Promise<{
    ok: true;
    host: string;
    websites: import("../server/lib/umamiClient").UmamiWebsite[];
} | {
    ok: false;
    problem: import("@/shared/analytics").AnalyticsSetupProblem;
}>>;
export declare const connectUmami: import("@tanstack/react-start").RequiredFetcher<readonly [import("@tanstack/react-start").FunctionMiddlewareAfterServer<{}, unknown, undefined, {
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
        analyticsProvider: AnalyticsProvider | null;
    };
    projectId: string;
}, undefined, undefined, undefined>], z.ZodObject<{
    projectId: z.ZodString;
    host: z.ZodString;
    apiKey: z.ZodNullable<z.ZodString>;
    websiteId: z.ZodString;
    timeZone: z.ZodString;
}, z.core.$strip>, Promise<{
    ok: false;
    problem: import("@/shared/analytics").AnalyticsSetupProblem;
} | {
    problem?: undefined;
    ok: true;
}>>;
export declare const disconnectUmami: import("@tanstack/react-start").RequiredFetcher<readonly [import("@tanstack/react-start").FunctionMiddlewareAfterServer<{}, unknown, undefined, {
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
        analyticsProvider: AnalyticsProvider | null;
    };
    projectId: string;
}, undefined, undefined, undefined>], z.ZodObject<{
    projectId: z.ZodString;
}, z.core.$strip>, Promise<{
    connected: false;
}>>;
