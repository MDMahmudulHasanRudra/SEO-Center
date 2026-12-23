import type { BillingCustomerContext } from "@/server/billing/subscription";
declare function start(projectId: string, domain: string | null, customer: BillingCustomerContext): Promise<{
    status: "pending";
    code?: undefined;
} | {
    status: "started";
    code?: undefined;
} | {
    status: "unavailable";
    code: "AI_SEARCH_BILLING_ISSUE" | "AI_VISIBILITY_ERROR" | "AUDIT_ALREADY_RUNNING" | "AUDIT_CAPACITY_REACHED" | "AUDIT_PAGE_LIMIT_EXCEEDED" | "AUDIT_RENDERING_UNAVAILABLE" | "AUTH_CONFIG_MISSING" | "BACKLINKS_BILLING_ISSUE" | "CONFLICT" | "CRAWL_TARGET_BLOCKED" | "DATAFORSEO_AUTH_FAILED" | "FORBIDDEN" | "INSUFFICIENT_CREDITS" | "INTERNAL_ERROR" | "NOT_FOUND" | "PAYMENT_ACTION_REQUIRED" | "PAYMENT_METHOD_REQUIRED" | "PAYMENT_REQUIRED" | "RATE_LIMITED" | "SUBREQUEST_LIMIT" | "UNAUTHENTICATED" | "UNKNOWN_LOCATION" | "UPSTREAM_UNAVAILABLE" | "VALIDATION_ERROR";
} | null>;
export declare const DashboardFirstAuditService: {
    start: typeof start;
};
export {};
