import type { NotificationKind, DeclineState } from "@/shared/notifications";
export declare const notifications: import("drizzle-orm/sqlite-core").SQLiteTableWithColumns<{
    name: "notifications";
    schema: undefined;
    columns: {
        id: import("drizzle-orm/sqlite-core").SQLiteColumn<{
            name: "id";
            tableName: "notifications";
            dataType: "string";
            columnType: "SQLiteText";
            data: string;
            driverParam: string;
            notNull: true;
            hasDefault: false;
            isPrimaryKey: true;
            isAutoincrement: false;
            hasRuntimeDefault: false;
            enumValues: [string, ...string[]];
            baseColumn: never;
            identity: undefined;
            generated: undefined;
        }, {}, {
            length: number | undefined;
        }>;
        projectId: import("drizzle-orm/sqlite-core").SQLiteColumn<{
            name: "project_id";
            tableName: "notifications";
            dataType: "string";
            columnType: "SQLiteText";
            data: string;
            driverParam: string;
            notNull: true;
            hasDefault: false;
            isPrimaryKey: false;
            isAutoincrement: false;
            hasRuntimeDefault: false;
            enumValues: [string, ...string[]];
            baseColumn: never;
            identity: undefined;
            generated: undefined;
        }, {}, {
            length: number | undefined;
        }>;
        kind: import("drizzle-orm/sqlite-core").SQLiteColumn<{
            name: "kind";
            tableName: "notifications";
            dataType: "string";
            columnType: "SQLiteText";
            data: NotificationKind;
            driverParam: string;
            notNull: true;
            hasDefault: false;
            isPrimaryKey: false;
            isAutoincrement: false;
            hasRuntimeDefault: false;
            enumValues: [string, ...string[]];
            baseColumn: never;
            identity: undefined;
            generated: undefined;
        }, {}, {
            length: number | undefined;
            $type: NotificationKind;
        }>;
        createdAt: import("drizzle-orm/sqlite-core").SQLiteColumn<{
            name: "created_at";
            tableName: "notifications";
            dataType: "string";
            columnType: "SQLiteText";
            data: string;
            driverParam: string;
            notNull: true;
            hasDefault: false;
            isPrimaryKey: false;
            isAutoincrement: false;
            hasRuntimeDefault: false;
            enumValues: [string, ...string[]];
            baseColumn: never;
            identity: undefined;
            generated: undefined;
        }, {}, {
            length: number | undefined;
        }>;
        auditId: import("drizzle-orm/sqlite-core").SQLiteColumn<{
            name: "audit_id";
            tableName: "notifications";
            dataType: "string";
            columnType: "SQLiteText";
            data: string;
            driverParam: string;
            notNull: false;
            hasDefault: false;
            isPrimaryKey: false;
            isAutoincrement: false;
            hasRuntimeDefault: false;
            enumValues: [string, ...string[]];
            baseColumn: never;
            identity: undefined;
            generated: undefined;
        }, {}, {
            length: number | undefined;
        }>;
        previousAuditId: import("drizzle-orm/sqlite-core").SQLiteColumn<{
            name: "previous_audit_id";
            tableName: "notifications";
            dataType: "string";
            columnType: "SQLiteText";
            data: string;
            driverParam: string;
            notNull: false;
            hasDefault: false;
            isPrimaryKey: false;
            isAutoincrement: false;
            hasRuntimeDefault: false;
            enumValues: [string, ...string[]];
            baseColumn: never;
            identity: undefined;
            generated: undefined;
        }, {}, {
            length: number | undefined;
        }>;
        issueType: import("drizzle-orm/sqlite-core").SQLiteColumn<{
            name: "issue_type";
            tableName: "notifications";
            dataType: "string";
            columnType: "SQLiteText";
            data: "blocked-page" | "broken-internal-link" | "broken-page" | "canonical-conflict" | "canonicalized-page" | "crawl-credits-exhausted" | "crawl-page-limit" | "crawl-rate-limited" | "crawl-time-limit" | "deep-page" | "duplicate-content" | "duplicate-meta-description" | "duplicate-title" | "heading-order-skip" | "images-missing-alt" | "javascript-rendering-suspected" | "meta-description-too-long" | "meta-description-too-short" | "missing-h1" | "missing-meta-description" | "missing-title" | "multiple-h1" | "no-outgoing-links" | "noindex-page" | "orphan-page" | "rate-limited-page" | "redirect-chain" | "redirect-loop" | "server-error" | "slow-response" | "thin-content" | "title-too-long" | "title-too-short";
            driverParam: string;
            notNull: false;
            hasDefault: false;
            isPrimaryKey: false;
            isAutoincrement: false;
            hasRuntimeDefault: false;
            enumValues: [string, ...string[]];
            baseColumn: never;
            identity: undefined;
            generated: undefined;
        }, {}, {
            length: number | undefined;
            $type: "blocked-page" | "broken-internal-link" | "broken-page" | "canonical-conflict" | "canonicalized-page" | "crawl-credits-exhausted" | "crawl-page-limit" | "crawl-rate-limited" | "crawl-time-limit" | "deep-page" | "duplicate-content" | "duplicate-meta-description" | "duplicate-title" | "heading-order-skip" | "images-missing-alt" | "javascript-rendering-suspected" | "meta-description-too-long" | "meta-description-too-short" | "missing-h1" | "missing-meta-description" | "missing-title" | "multiple-h1" | "no-outgoing-links" | "noindex-page" | "orphan-page" | "rate-limited-page" | "redirect-chain" | "redirect-loop" | "server-error" | "slow-response" | "thin-content" | "title-too-long" | "title-too-short";
        }>;
        affectedPages: import("drizzle-orm/sqlite-core").SQLiteColumn<{
            name: "affected_pages";
            tableName: "notifications";
            dataType: "number";
            columnType: "SQLiteInteger";
            data: number;
            driverParam: number;
            notNull: false;
            hasDefault: false;
            isPrimaryKey: false;
            isAutoincrement: false;
            hasRuntimeDefault: false;
            enumValues: undefined;
            baseColumn: never;
            identity: undefined;
            generated: undefined;
        }, {}, {}>;
        connectionId: import("drizzle-orm/sqlite-core").SQLiteColumn<{
            name: "connection_id";
            tableName: "notifications";
            dataType: "string";
            columnType: "SQLiteText";
            data: string;
            driverParam: string;
            notNull: false;
            hasDefault: false;
            isPrimaryKey: false;
            isAutoincrement: false;
            hasRuntimeDefault: false;
            enumValues: [string, ...string[]];
            baseColumn: never;
            identity: undefined;
            generated: undefined;
        }, {}, {
            length: number | undefined;
        }>;
        endDate: import("drizzle-orm/sqlite-core").SQLiteColumn<{
            name: "end_date";
            tableName: "notifications";
            dataType: "string";
            columnType: "SQLiteText";
            data: string;
            driverParam: string;
            notNull: false;
            hasDefault: false;
            isPrimaryKey: false;
            isAutoincrement: false;
            hasRuntimeDefault: false;
            enumValues: [string, ...string[]];
            baseColumn: never;
            identity: undefined;
            generated: undefined;
        }, {}, {
            length: number | undefined;
        }>;
        clicks: import("drizzle-orm/sqlite-core").SQLiteColumn<{
            name: "clicks";
            tableName: "notifications";
            dataType: "number";
            columnType: "SQLiteInteger";
            data: number;
            driverParam: number;
            notNull: false;
            hasDefault: false;
            isPrimaryKey: false;
            isAutoincrement: false;
            hasRuntimeDefault: false;
            enumValues: undefined;
            baseColumn: never;
            identity: undefined;
            generated: undefined;
        }, {}, {}>;
        previousClicks: import("drizzle-orm/sqlite-core").SQLiteColumn<{
            name: "previous_clicks";
            tableName: "notifications";
            dataType: "number";
            columnType: "SQLiteInteger";
            data: number;
            driverParam: number;
            notNull: false;
            hasDefault: false;
            isPrimaryKey: false;
            isAutoincrement: false;
            hasRuntimeDefault: false;
            enumValues: undefined;
            baseColumn: never;
            identity: undefined;
            generated: undefined;
        }, {}, {}>;
    };
    dialect: 'sqlite';
}>;
export declare const notificationReads: import("drizzle-orm/sqlite-core").SQLiteTableWithColumns<{
    name: "notification_reads";
    schema: undefined;
    columns: {
        notificationId: import("drizzle-orm/sqlite-core").SQLiteColumn<{
            name: "notification_id";
            tableName: "notification_reads";
            dataType: "string";
            columnType: "SQLiteText";
            data: string;
            driverParam: string;
            notNull: true;
            hasDefault: false;
            isPrimaryKey: false;
            isAutoincrement: false;
            hasRuntimeDefault: false;
            enumValues: [string, ...string[]];
            baseColumn: never;
            identity: undefined;
            generated: undefined;
        }, {}, {
            length: number | undefined;
        }>;
        userId: import("drizzle-orm/sqlite-core").SQLiteColumn<{
            name: "user_id";
            tableName: "notification_reads";
            dataType: "string";
            columnType: "SQLiteText";
            data: string;
            driverParam: string;
            notNull: true;
            hasDefault: false;
            isPrimaryKey: false;
            isAutoincrement: false;
            hasRuntimeDefault: false;
            enumValues: [string, ...string[]];
            baseColumn: never;
            identity: undefined;
            generated: undefined;
        }, {}, {
            length: number | undefined;
        }>;
        readAt: import("drizzle-orm/sqlite-core").SQLiteColumn<{
            name: "read_at";
            tableName: "notification_reads";
            dataType: "string";
            columnType: "SQLiteText";
            data: string;
            driverParam: string;
            notNull: true;
            hasDefault: false;
            isPrimaryKey: false;
            isAutoincrement: false;
            hasRuntimeDefault: false;
            enumValues: [string, ...string[]];
            baseColumn: never;
            identity: undefined;
            generated: undefined;
        }, {}, {
            length: number | undefined;
        }>;
    };
    dialect: 'sqlite';
}>;
export declare const searchNotificationState: import("drizzle-orm/sqlite-core").SQLiteTableWithColumns<{
    name: "search_notification_state";
    schema: undefined;
    columns: {
        connectionId: import("drizzle-orm/sqlite-core").SQLiteColumn<{
            name: "connection_id";
            tableName: "search_notification_state";
            dataType: "string";
            columnType: "SQLiteText";
            data: string;
            driverParam: string;
            notNull: true;
            hasDefault: false;
            isPrimaryKey: true;
            isAutoincrement: false;
            hasRuntimeDefault: false;
            enumValues: [string, ...string[]];
            baseColumn: never;
            identity: undefined;
            generated: undefined;
        }, {}, {
            length: number | undefined;
        }>;
        endDate: import("drizzle-orm/sqlite-core").SQLiteColumn<{
            name: "end_date";
            tableName: "search_notification_state";
            dataType: "string";
            columnType: "SQLiteText";
            data: string;
            driverParam: string;
            notNull: true;
            hasDefault: false;
            isPrimaryKey: false;
            isAutoincrement: false;
            hasRuntimeDefault: false;
            enumValues: [string, ...string[]];
            baseColumn: never;
            identity: undefined;
            generated: undefined;
        }, {}, {
            length: number | undefined;
        }>;
        decline: import("drizzle-orm/sqlite-core").SQLiteColumn<{
            name: "decline";
            tableName: "search_notification_state";
            dataType: "string";
            columnType: "SQLiteText";
            data: DeclineState;
            driverParam: string;
            notNull: true;
            hasDefault: false;
            isPrimaryKey: false;
            isAutoincrement: false;
            hasRuntimeDefault: false;
            enumValues: [string, ...string[]];
            baseColumn: never;
            identity: undefined;
            generated: undefined;
        }, {}, {
            length: number | undefined;
            $type: DeclineState;
        }>;
        lastWin: import("drizzle-orm/sqlite-core").SQLiteColumn<{
            name: "last_win";
            tableName: "search_notification_state";
            dataType: "string";
            columnType: "SQLiteText";
            data: string;
            driverParam: string;
            notNull: false;
            hasDefault: false;
            isPrimaryKey: false;
            isAutoincrement: false;
            hasRuntimeDefault: false;
            enumValues: [string, ...string[]];
            baseColumn: never;
            identity: undefined;
            generated: undefined;
        }, {}, {
            length: number | undefined;
        }>;
    };
    dialect: 'sqlite';
}>;
