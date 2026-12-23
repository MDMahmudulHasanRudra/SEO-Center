import { z } from "zod";
export declare const getBillingAccount: import("@tanstack/react-start").OptionalFetcher<readonly [import("@tanstack/react-start").FunctionMiddlewareAfterServer<{}, unknown, undefined, import("../middleware/ensure-user/types").EnsuredUserContext, undefined, undefined, undefined>], undefined, Promise<{
    planStatus: import("@/shared/billing").PlanStatus;
    paidPlanId: string | null;
    paidPlanName: string | null;
    monthlyCreditsUsd: number;
    monthlyRemainingUsd: number;
    topUpRemainingUsd: number;
    hasManagedAccess: boolean;
    isPastDue: boolean;
    monthlyRefillsAt: number | null;
    invoiceEmailsEnabled: boolean;
    autoReload: import("../server/billing/auto-reload-status").AutoReloadStatus | null;
    autoReloadPrimesOnEnable: boolean;
}>>;
export declare const createPlanCheckout: import("@tanstack/react-start").RequiredFetcher<readonly [import("@tanstack/react-start").FunctionMiddlewareAfterServer<{}, unknown, undefined, import("../middleware/ensure-user/types").EnsuredUserContext, undefined, undefined, undefined>], z.ZodObject<{
    planId: z.ZodEnum<{
        "agency-plan": "agency-plan";
        "agency-plan-annual": "agency-plan-annual";
        "base-plan": "base-plan";
        "base-plan-annual": "base-plan-annual";
        "pro-plan": "pro-plan";
        "pro-plan-annual": "pro-plan-annual";
    }>;
    redirectTo: z.ZodString;
}, z.core.$strip>, Promise<string>>;
export declare const reportCheckoutStart: import("@tanstack/react-start").RequiredFetcher<readonly [import("@tanstack/react-start").FunctionMiddlewareAfterServer<{}, unknown, undefined, import("../middleware/ensure-user/types").EnsuredUserContext, undefined, undefined, undefined>], z.ZodObject<{
    planId: z.ZodEnum<{
        "agency-plan": "agency-plan";
        "agency-plan-annual": "agency-plan-annual";
        "base-plan": "base-plan";
        "base-plan-annual": "base-plan-annual";
        "pro-plan": "pro-plan";
        "pro-plan-annual": "pro-plan-annual";
    }>;
}, z.core.$strip>, Promise<void>>;
export declare const previewPlanUpgrade: import("@tanstack/react-start").RequiredFetcher<readonly [import("@tanstack/react-start").FunctionMiddlewareAfterServer<{}, unknown, undefined, import("../middleware/ensure-user/types").EnsuredUserContext, undefined, undefined, undefined>], z.ZodObject<{
    planId: z.ZodEnum<{
        "agency-plan": "agency-plan";
        "agency-plan-annual": "agency-plan-annual";
        "base-plan": "base-plan";
        "base-plan-annual": "base-plan-annual";
        "pro-plan": "pro-plan";
        "pro-plan-annual": "pro-plan-annual";
    }>;
}, z.core.$strip>, Promise<{
    chargeUsd: number;
    carriedUsd: number;
    renewsAt: number;
    renewalUsd: number;
}>>;
export declare const upgradePlan: import("@tanstack/react-start").RequiredFetcher<readonly [import("@tanstack/react-start").FunctionMiddlewareAfterServer<{}, unknown, undefined, import("../middleware/ensure-user/types").EnsuredUserContext, undefined, undefined, undefined>], z.ZodObject<{
    planId: z.ZodEnum<{
        "agency-plan": "agency-plan";
        "agency-plan-annual": "agency-plan-annual";
        "base-plan": "base-plan";
        "base-plan-annual": "base-plan-annual";
        "pro-plan": "pro-plan";
        "pro-plan-annual": "pro-plan-annual";
    }>;
}, z.core.$strip>, Promise<{
    paymentUrl: string | null;
}>>;
export declare const createTopUpCheckout: import("@tanstack/react-start").RequiredFetcher<readonly [import("@tanstack/react-start").FunctionMiddlewareAfterServer<{}, unknown, undefined, import("../middleware/ensure-user/types").EnsuredUserContext, undefined, undefined, undefined>], z.ZodObject<{
    amountUsd: z.ZodNumber;
}, z.core.$strip>, Promise<string>>;
export declare const setAutoReload: import("@tanstack/react-start").RequiredFetcher<readonly [import("@tanstack/react-start").FunctionMiddlewareAfterServer<{}, unknown, undefined, import("../middleware/ensure-user/types").EnsuredUserContext, undefined, undefined, undefined>], z.ZodUnion<readonly [z.ZodObject<{
    enabled: z.ZodLiteral<false>;
}, z.core.$strip>, z.ZodIntersection<z.ZodObject<{
    enabled: z.ZodLiteral<true>;
}, z.core.$strip>, z.ZodObject<{
    amountUsd: z.ZodNumber;
    monthlyLimitUsd: z.ZodNumber;
}, z.core.$strip>>]>, Promise<void>>;
export declare const createBillingPortalSession: import("@tanstack/react-start").RequiredFetcher<readonly [import("@tanstack/react-start").FunctionMiddlewareAfterServer<{}, unknown, undefined, import("../middleware/ensure-user/types").EnsuredUserContext, undefined, undefined, undefined>], z.ZodObject<{
    returnTo: z.ZodString;
}, z.core.$strip>, Promise<string>>;
export declare const listBillingInvoices: import("@tanstack/react-start").OptionalFetcher<readonly [import("@tanstack/react-start").FunctionMiddlewareAfterServer<{}, unknown, undefined, import("../middleware/ensure-user/types").EnsuredUserContext, undefined, undefined, undefined>], undefined, Promise<{
    invoices: {
        id: string;
        number: string | null;
        createdAt: number;
        periodStart: number | null;
        periodEnd: number | null;
        total: number;
        currency: string;
        status: string;
        pdfUrl: string | null;
    }[];
    hasMore: boolean;
}>>;
export declare const setInvoiceEmails: import("@tanstack/react-start").RequiredFetcher<readonly [import("@tanstack/react-start").FunctionMiddlewareAfterServer<{}, unknown, undefined, import("../middleware/ensure-user/types").EnsuredUserContext, undefined, undefined, undefined>], z.ZodObject<{
    enabled: z.ZodBoolean;
}, z.core.$strip>, Promise<void>>;
export declare const getBillingUsage: import("@tanstack/react-start").RequiredFetcher<readonly [import("@tanstack/react-start").FunctionMiddlewareAfterServer<{}, unknown, undefined, import("../middleware/ensure-user/types").EnsuredUserContext, undefined, undefined, undefined>], z.ZodObject<{
    timezone: z.ZodString;
}, z.core.$strip>, Promise<{
    days: {
        date: number;
        usd: number;
    }[];
    features: {
        label: string;
        usd: number;
    }[];
    projects: {
        label: string;
        usd: number;
    }[];
}>>;
