import { z } from "zod";
import { AnalyticsProvider } from "@/shared/analytics";
/** The dashboard's analytics card, from whichever provider the project uses. */
export declare const getAnalyticsDashboardReport: import("@tanstack/react-start").RequiredFetcher<readonly [import("@tanstack/react-start").FunctionMiddlewareAfterServer<{}, unknown, undefined, {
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
    provider: AnalyticsProvider;
    siteName: string;
    headline: number | null;
    metrics: {
        label: string;
        format: import("@/shared/analytics").DashboardMetricFormat;
        current: number | null;
        previous: number | null;
    }[];
    trendLabel: string;
    trend: {
        date: string;
        value: number;
    }[];
    connected: true;
} | {
    connected: false;
}>>;
/** Each connected provider and which one the dashboard and agents read. */
export declare const getProjectAnalyticsSources: import("@tanstack/react-start").RequiredFetcher<readonly [import("@tanstack/react-start").FunctionMiddlewareAfterServer<{}, unknown, undefined, {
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
    canManage: boolean;
    active: AnalyticsProvider;
    connected: {
        provider: AnalyticsProvider;
        name: string;
    }[];
}>>;
export declare const setActiveAnalyticsProvider: import("@tanstack/react-start").RequiredFetcher<readonly [import("@tanstack/react-start").FunctionMiddlewareAfterServer<{}, unknown, undefined, {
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
    provider: z.ZodEnum<typeof AnalyticsProvider>;
}, z.core.$strip>, Promise<{
    active: AnalyticsProvider;
}>>;
