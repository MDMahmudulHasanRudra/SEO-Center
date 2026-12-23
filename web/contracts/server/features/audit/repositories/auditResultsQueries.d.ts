/**
 * Reads behind the audit results page and the MCP audit tools. An audit can hold 10,000 pages and
 * tens of thousands of issues, so nothing here loads every row: the summary
 * is aggregates, and pages and issues come one page at a time.
 * Lives beside AuditRepository (like auditSummaryQueries) to keep that file
 * under the file-size limit.
 */
import { type SQL } from "drizzle-orm";
import type { z } from "zod";
import type { getAuditPagesSchema } from "@/types/schemas/audit";
type AuditPagesParams = Omit<z.output<typeof getAuditPagesSchema>, "projectId" | "auditId"> & {
    /** MCP filters: an exact status code, and a URL-only substring. */
    statusCode?: number;
    urlContains?: string;
};
/** Issue counts per type and stored severity. */
export declare function getAuditIssueGroups(auditId: string): Omit<import("drizzle-orm/sqlite-core").SQLiteSelectBase<"audit_issues", "async", D1Response & {
    results: unknown[];
}, {
    issueType: import("drizzle-orm/sqlite-core").SQLiteColumn<{
        name: "issue_type";
        tableName: "audit_issues";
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
    severity: import("drizzle-orm/sqlite-core").SQLiteColumn<{
        name: "severity";
        tableName: "audit_issues";
        dataType: "string";
        columnType: "SQLiteText";
        data: "critical" | "info" | "warning";
        driverParam: string;
        notNull: true;
        hasDefault: true;
        isPrimaryKey: false;
        isAutoincrement: false;
        hasRuntimeDefault: false;
        enumValues: ["critical", "warning", "info"];
        baseColumn: never;
        identity: undefined;
        generated: undefined;
    }, {}, {
        length: number | undefined;
    }>;
    count: SQL<number>;
}, "partial", Record<"audit_issues", "not-null">, false, "groupBy" | "where", {
    issueType: string;
    severity: "critical" | "info" | "warning";
    count: number;
}[], {
    issueType: import("drizzle-orm/sqlite-core").SQLiteColumn<{
        name: "issue_type";
        tableName: "audit_issues";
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
    severity: import("drizzle-orm/sqlite-core").SQLiteColumn<{
        name: "severity";
        tableName: "audit_issues";
        dataType: "string";
        columnType: "SQLiteText";
        data: "critical" | "info" | "warning";
        driverParam: string;
        notNull: true;
        hasDefault: true;
        isPrimaryKey: false;
        isAutoincrement: false;
        hasRuntimeDefault: false;
        enumValues: ["critical", "warning", "info"];
        baseColumn: never;
        identity: undefined;
        generated: undefined;
    }, {}, {
        length: number | undefined;
    }>;
    count: import("drizzle-orm").DrizzleTypeError<"You cannot reference this field without assigning it an alias first - use `.as(<alias>)`">;
}>, "groupBy" | "where">;
/** At most 20 rows (10 sampled pages, mobile + desktop). */
export declare function listAuditLighthouseResults(auditId: string): Omit<import("drizzle-orm/sqlite-core").SQLiteSelectBase<"audit_lighthouse_results", "async", D1Response & {
    results: unknown[];
}, {
    id: import("drizzle-orm/sqlite-core").SQLiteColumn<{
        name: "id";
        tableName: "audit_lighthouse_results";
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
    auditId: import("drizzle-orm/sqlite-core").SQLiteColumn<{
        name: "audit_id";
        tableName: "audit_lighthouse_results";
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
    pageId: import("drizzle-orm/sqlite-core").SQLiteColumn<{
        name: "page_id";
        tableName: "audit_lighthouse_results";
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
    strategy: import("drizzle-orm/sqlite-core").SQLiteColumn<{
        name: "strategy";
        tableName: "audit_lighthouse_results";
        dataType: "string";
        columnType: "SQLiteText";
        data: "desktop" | "mobile";
        driverParam: string;
        notNull: true;
        hasDefault: false;
        isPrimaryKey: false;
        isAutoincrement: false;
        hasRuntimeDefault: false;
        enumValues: ["mobile", "desktop"];
        baseColumn: never;
        identity: undefined;
        generated: undefined;
    }, {}, {
        length: number | undefined;
    }>;
    performanceScore: import("drizzle-orm/sqlite-core").SQLiteColumn<{
        name: "performance_score";
        tableName: "audit_lighthouse_results";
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
    accessibilityScore: import("drizzle-orm/sqlite-core").SQLiteColumn<{
        name: "accessibility_score";
        tableName: "audit_lighthouse_results";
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
    bestPracticesScore: import("drizzle-orm/sqlite-core").SQLiteColumn<{
        name: "best_practices_score";
        tableName: "audit_lighthouse_results";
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
    seoScore: import("drizzle-orm/sqlite-core").SQLiteColumn<{
        name: "seo_score";
        tableName: "audit_lighthouse_results";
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
    lcpMs: import("drizzle-orm/sqlite-core").SQLiteColumn<{
        name: "lcp_ms";
        tableName: "audit_lighthouse_results";
        dataType: "number";
        columnType: "SQLiteReal";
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
    cls: import("drizzle-orm/sqlite-core").SQLiteColumn<{
        name: "cls";
        tableName: "audit_lighthouse_results";
        dataType: "number";
        columnType: "SQLiteReal";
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
    inpMs: import("drizzle-orm/sqlite-core").SQLiteColumn<{
        name: "inp_ms";
        tableName: "audit_lighthouse_results";
        dataType: "number";
        columnType: "SQLiteReal";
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
    ttfbMs: import("drizzle-orm/sqlite-core").SQLiteColumn<{
        name: "ttfb_ms";
        tableName: "audit_lighthouse_results";
        dataType: "number";
        columnType: "SQLiteReal";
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
    errorMessage: import("drizzle-orm/sqlite-core").SQLiteColumn<{
        name: "error_message";
        tableName: "audit_lighthouse_results";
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
    r2Key: import("drizzle-orm/sqlite-core").SQLiteColumn<{
        name: "r2_key";
        tableName: "audit_lighthouse_results";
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
    payloadSizeBytes: import("drizzle-orm/sqlite-core").SQLiteColumn<{
        name: "payload_size_bytes";
        tableName: "audit_lighthouse_results";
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
    pageUrl: import("drizzle-orm/sqlite-core").SQLiteColumn<{
        name: "url";
        tableName: "audit_pages";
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
}, "partial", Record<"audit_lighthouse_results", "not-null"> & {
    audit_pages: "nullable";
}, false, "where", {
    id: string;
    auditId: string;
    pageId: string;
    strategy: "desktop" | "mobile";
    performanceScore: number | null;
    accessibilityScore: number | null;
    bestPracticesScore: number | null;
    seoScore: number | null;
    lcpMs: number | null;
    cls: number | null;
    inpMs: number | null;
    ttfbMs: number | null;
    errorMessage: string | null;
    r2Key: string | null;
    payloadSizeBytes: number | null;
    pageUrl: string | null;
}[], {
    id: import("drizzle-orm/sqlite-core").SQLiteColumn<{
        name: "id";
        tableName: "audit_lighthouse_results";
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
    auditId: import("drizzle-orm/sqlite-core").SQLiteColumn<{
        name: "audit_id";
        tableName: "audit_lighthouse_results";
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
    pageId: import("drizzle-orm/sqlite-core").SQLiteColumn<{
        name: "page_id";
        tableName: "audit_lighthouse_results";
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
    strategy: import("drizzle-orm/sqlite-core").SQLiteColumn<{
        name: "strategy";
        tableName: "audit_lighthouse_results";
        dataType: "string";
        columnType: "SQLiteText";
        data: "desktop" | "mobile";
        driverParam: string;
        notNull: true;
        hasDefault: false;
        isPrimaryKey: false;
        isAutoincrement: false;
        hasRuntimeDefault: false;
        enumValues: ["mobile", "desktop"];
        baseColumn: never;
        identity: undefined;
        generated: undefined;
    }, {}, {
        length: number | undefined;
    }>;
    performanceScore: import("drizzle-orm/sqlite-core").SQLiteColumn<{
        name: "performance_score";
        tableName: "audit_lighthouse_results";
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
    accessibilityScore: import("drizzle-orm/sqlite-core").SQLiteColumn<{
        name: "accessibility_score";
        tableName: "audit_lighthouse_results";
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
    bestPracticesScore: import("drizzle-orm/sqlite-core").SQLiteColumn<{
        name: "best_practices_score";
        tableName: "audit_lighthouse_results";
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
    seoScore: import("drizzle-orm/sqlite-core").SQLiteColumn<{
        name: "seo_score";
        tableName: "audit_lighthouse_results";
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
    lcpMs: import("drizzle-orm/sqlite-core").SQLiteColumn<{
        name: "lcp_ms";
        tableName: "audit_lighthouse_results";
        dataType: "number";
        columnType: "SQLiteReal";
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
    cls: import("drizzle-orm/sqlite-core").SQLiteColumn<{
        name: "cls";
        tableName: "audit_lighthouse_results";
        dataType: "number";
        columnType: "SQLiteReal";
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
    inpMs: import("drizzle-orm/sqlite-core").SQLiteColumn<{
        name: "inp_ms";
        tableName: "audit_lighthouse_results";
        dataType: "number";
        columnType: "SQLiteReal";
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
    ttfbMs: import("drizzle-orm/sqlite-core").SQLiteColumn<{
        name: "ttfb_ms";
        tableName: "audit_lighthouse_results";
        dataType: "number";
        columnType: "SQLiteReal";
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
    errorMessage: import("drizzle-orm/sqlite-core").SQLiteColumn<{
        name: "error_message";
        tableName: "audit_lighthouse_results";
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
    r2Key: import("drizzle-orm/sqlite-core").SQLiteColumn<{
        name: "r2_key";
        tableName: "audit_lighthouse_results";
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
    payloadSizeBytes: import("drizzle-orm/sqlite-core").SQLiteColumn<{
        name: "payload_size_bytes";
        tableName: "audit_lighthouse_results";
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
    pageUrl: import("drizzle-orm").Column<import("drizzle-orm").UpdateColConfig<import("drizzle-orm").ColumnTypeConfig<{
        name: "url";
        tableName: "audit_pages";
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
    }, {
        length: number | undefined;
    } & {
        dialect: 'sqlite';
    }>, {
        notNull: false;
    }>, object, object>;
}>, "where">;
export declare function getAuditResultsSummary(auditId: string): Promise<{
    issueGroups: {
        issueType: string;
        severity: "critical" | "info" | "warning";
        count: number;
    }[];
    fetchClassRows: {
        fetchClass: "blocked" | "error" | "ok" | "rate_limited";
        count: number;
        totalResponseMs: number;
    }[];
    lighthouse: {
        id: string;
        auditId: string;
        pageId: string;
        strategy: "desktop" | "mobile";
        performanceScore: number | null;
        accessibilityScore: number | null;
        bestPracticesScore: number | null;
        seoScore: number | null;
        lcpMs: number | null;
        cls: number | null;
        inpMs: number | null;
        ttfbMs: number | null;
        errorMessage: string | null;
        r2Key: string | null;
        payloadSizeBytes: number | null;
        pageUrl: string | null;
    }[];
    okPageUrls: {
        url: string;
    }[];
}>;
export declare function listAuditPages(auditId: string, params: AuditPagesParams): Promise<{
    rows: {
        id: string;
        url: string;
        statusCode: number | null;
        redirectUrl: string | null;
        title: string | null;
        metaDescription: string | null;
        h1Count: number;
        wordCount: number;
        imagesTotal: number;
        imagesMissingAlt: number;
        fetchClass: "blocked" | "error" | "ok" | "rate_limited";
        responseTimeMs: number | null;
        isIndexable: boolean;
        crawlDepth: number | null;
        inSitemap: boolean;
        internalLinkCount: number;
        missingTitle: boolean;
    }[];
    totalCount: number;
}>;
export declare function listAuditIssues(auditId: string, params: {
    issueType?: string;
    severity?: "critical" | "warning" | "info";
    page: number;
    pageSize: number;
}): Promise<{
    id: string;
    pageUrl: string;
    issueType: string;
    severity: "critical" | "info" | "warning";
    detailsJson: string | null;
}[]>;
export {};
