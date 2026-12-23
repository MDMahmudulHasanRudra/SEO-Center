import type { EnsuredUserContext } from "@/middleware/ensure-user/types";
type Access = Pick<EnsuredUserContext, "userId" | "organizationId" | "role">;
type Cursor = {
    id: string;
    createdAt: string;
};
export declare function expireNotifications(): Promise<void>;
declare function hasUnread(access: Access): Promise<boolean>;
declare function list(access: Access, before?: Cursor): Promise<{
    rows: {
        event: {
            id: string;
            projectId: string;
            createdAt: string;
            kind: import("@/shared/notifications").NotificationKind;
            auditId: string | null;
            issueType: "blocked-page" | "broken-internal-link" | "broken-page" | "canonical-conflict" | "canonicalized-page" | "crawl-credits-exhausted" | "crawl-page-limit" | "crawl-rate-limited" | "crawl-time-limit" | "deep-page" | "duplicate-content" | "duplicate-meta-description" | "duplicate-title" | "heading-order-skip" | "images-missing-alt" | "javascript-rendering-suspected" | "meta-description-too-long" | "meta-description-too-short" | "missing-h1" | "missing-meta-description" | "missing-title" | "multiple-h1" | "no-outgoing-links" | "noindex-page" | "orphan-page" | "rate-limited-page" | "redirect-chain" | "redirect-loop" | "server-error" | "slow-response" | "thin-content" | "title-too-long" | "title-too-short" | null;
            affectedPages: number | null;
            endDate: string | null;
            clicks: number | null;
            previousClicks: number | null;
        };
        projectName: string;
        readAt: string | null;
    }[];
    next: {
        createdAt: string;
        id: string;
    } | null;
}>;
declare function markRead(access: Access, target: {
    id: string;
} | {
    through: Cursor;
}): Promise<void>;
export declare const NotificationRepository: {
    list: typeof list;
    hasUnread: typeof hasUnread;
    markRead: typeof markRead;
};
export {};
