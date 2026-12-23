import { z } from "zod";
export declare const getNotificationStatus: import("@tanstack/react-start").OptionalFetcher<readonly [import("@tanstack/react-start").FunctionMiddlewareAfterServer<{}, unknown, undefined, import("../middleware/ensure-user/types").EnsuredUserContext, undefined, undefined, undefined>], undefined, Promise<{
    userId: string;
    organizationId: string;
    unread: boolean;
}>>;
export declare const getNotifications: import("@tanstack/react-start").RequiredFetcher<readonly [import("@tanstack/react-start").FunctionMiddlewareAfterServer<{}, unknown, undefined, import("../middleware/ensure-user/types").EnsuredUserContext, undefined, undefined, undefined>], z.ZodObject<{
    before: z.ZodOptional<z.ZodObject<{
        id: z.ZodUUID;
        createdAt: z.ZodISODateTime;
    }, z.core.$strip>>;
}, z.core.$strip>, Promise<{
    items: ({
        readonly id: string;
        readonly projectId: string;
        readonly projectName: string;
        readonly createdAt: string;
        readonly read: boolean;
        readonly kind: import("@/shared/notifications").NotificationKind.Audit;
        readonly auditId: string;
        readonly issueType: "blocked-page" | "broken-internal-link" | "broken-page" | "canonical-conflict" | "canonicalized-page" | "crawl-credits-exhausted" | "crawl-page-limit" | "crawl-rate-limited" | "crawl-time-limit" | "deep-page" | "duplicate-content" | "duplicate-meta-description" | "duplicate-title" | "heading-order-skip" | "images-missing-alt" | "javascript-rendering-suspected" | "meta-description-too-long" | "meta-description-too-short" | "missing-h1" | "missing-meta-description" | "missing-title" | "multiple-h1" | "no-outgoing-links" | "noindex-page" | "orphan-page" | "rate-limited-page" | "redirect-chain" | "redirect-loop" | "server-error" | "slow-response" | "thin-content" | "title-too-long" | "title-too-short" | null;
        readonly affectedPages: number;
    } | {
        readonly id: string;
        readonly projectId: string;
        readonly projectName: string;
        readonly createdAt: string;
        readonly read: boolean;
        readonly kind: import("@/shared/notifications").NotificationKind.Decline | import("@/shared/notifications").NotificationKind.Win;
        readonly endDate: string;
        readonly percent: number;
    })[];
    next: {
        createdAt: string;
        id: string;
    } | null;
}>>;
export declare const markNotificationsRead: import("@tanstack/react-start").RequiredFetcher<readonly [import("@tanstack/react-start").FunctionMiddlewareAfterServer<{}, unknown, undefined, import("../middleware/ensure-user/types").EnsuredUserContext, undefined, undefined, undefined>], z.ZodUnion<readonly [z.ZodObject<{
    id: z.ZodUUID;
}, z.core.$strip>, z.ZodObject<{
    through: z.ZodObject<{
        id: z.ZodUUID;
        createdAt: z.ZodISODateTime;
    }, z.core.$strip>;
}, z.core.$strip>]>, Promise<void>>;
