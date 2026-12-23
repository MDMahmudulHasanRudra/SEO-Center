import { NotificationKind } from "@/shared/notifications";
import { NotificationRepository } from "./NotificationRepository";
declare function list(...args: Parameters<typeof NotificationRepository.list>): Promise<{
    items: ({
        readonly id: string;
        readonly projectId: string;
        readonly projectName: string;
        readonly createdAt: string;
        readonly read: boolean;
        readonly kind: NotificationKind.Audit;
        readonly auditId: string;
        readonly issueType: "blocked-page" | "broken-internal-link" | "broken-page" | "canonical-conflict" | "canonicalized-page" | "crawl-credits-exhausted" | "crawl-page-limit" | "crawl-rate-limited" | "crawl-time-limit" | "deep-page" | "duplicate-content" | "duplicate-meta-description" | "duplicate-title" | "heading-order-skip" | "images-missing-alt" | "javascript-rendering-suspected" | "meta-description-too-long" | "meta-description-too-short" | "missing-h1" | "missing-meta-description" | "missing-title" | "multiple-h1" | "no-outgoing-links" | "noindex-page" | "orphan-page" | "rate-limited-page" | "redirect-chain" | "redirect-loop" | "server-error" | "slow-response" | "thin-content" | "title-too-long" | "title-too-short" | null;
        readonly affectedPages: number;
    } | {
        readonly id: string;
        readonly projectId: string;
        readonly projectName: string;
        readonly createdAt: string;
        readonly read: boolean;
        readonly kind: NotificationKind.Decline | NotificationKind.Win;
        readonly endDate: string;
        readonly percent: number;
    })[];
    next: {
        createdAt: string;
        id: string;
    } | null;
}>;
export declare const NotificationService: {
    list: typeof list;
    hasUnread: (access: {
        userId: string;
        organizationId: string;
        role: string;
    }) => Promise<boolean>;
    markRead: (access: {
        userId: string;
        organizationId: string;
        role: string;
    }, target: {
        id: string;
    } | {
        through: {
            id: string;
            createdAt: string;
        };
    }) => Promise<void>;
};
export {};
