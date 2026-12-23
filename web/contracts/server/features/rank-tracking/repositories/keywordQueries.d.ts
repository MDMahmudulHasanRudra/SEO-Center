import { rankTrackingKeywords } from "@/db/schema";
import { type BatchExecutor } from "@/db/runBatch";
export declare function keywordInsertStatements(tx: BatchExecutor, keywords: (typeof rankTrackingKeywords.$inferInsert)[]): import("drizzle-orm/sqlite-core").SQLiteInsertBase<import("drizzle-orm/sqlite-core").SQLiteTableWithColumns<{
    name: "rank_tracking_keywords";
    schema: undefined;
    columns: {
        id: import("drizzle-orm/sqlite-core").SQLiteColumn<{
            name: "id";
            tableName: "rank_tracking_keywords";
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
        configId: import("drizzle-orm/sqlite-core").SQLiteColumn<{
            name: "config_id";
            tableName: "rank_tracking_keywords";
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
        keyword: import("drizzle-orm/sqlite-core").SQLiteColumn<{
            name: "keyword";
            tableName: "rank_tracking_keywords";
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
        matchCase: import("drizzle-orm/sqlite-core").SQLiteColumn<{
            name: "match_case";
            tableName: "rank_tracking_keywords";
            dataType: "boolean";
            columnType: "SQLiteBoolean";
            data: boolean;
            driverParam: number;
            notNull: true;
            hasDefault: true;
            isPrimaryKey: false;
            isAutoincrement: false;
            hasRuntimeDefault: false;
            enumValues: undefined;
            baseColumn: never;
            identity: undefined;
            generated: undefined;
        }, {}, {}>;
        searchVolume: import("drizzle-orm/sqlite-core").SQLiteColumn<{
            name: "search_volume";
            tableName: "rank_tracking_keywords";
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
        keywordDifficulty: import("drizzle-orm/sqlite-core").SQLiteColumn<{
            name: "keyword_difficulty";
            tableName: "rank_tracking_keywords";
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
        cpc: import("drizzle-orm/sqlite-core").SQLiteColumn<{
            name: "cpc";
            tableName: "rank_tracking_keywords";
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
        metricsFetchedAt: import("drizzle-orm/sqlite-core").SQLiteColumn<{
            name: "metrics_fetched_at";
            tableName: "rank_tracking_keywords";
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
        pinnedAt: import("drizzle-orm/sqlite-core").SQLiteColumn<{
            name: "pinned_at";
            tableName: "rank_tracking_keywords";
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
        createdAt: import("drizzle-orm/sqlite-core").SQLiteColumn<{
            name: "created_at";
            tableName: "rank_tracking_keywords";
            dataType: "string";
            columnType: "SQLiteText";
            data: string;
            driverParam: string;
            notNull: true;
            hasDefault: true;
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
}>, "async", D1Result<unknown>, undefined, false, never>[];
export declare function getKeywordsForConfig(configId: string): Promise<{
    id: string;
    configId: string;
    keyword: string;
    matchCase: boolean;
    searchVolume: number | null;
    keywordDifficulty: number | null;
    cpc: number | null;
    metricsFetchedAt: string | null;
    pinnedAt: string | null;
    createdAt: string;
}[]>;
/** A project's most important tracked keywords: pinned first, then by search volume. */
export declare function getTopKeywordsForProject(projectId: string, limit: number): Promise<string[]>;
export declare function addKeywordsToConfig(keywords: (typeof rankTrackingKeywords.$inferInsert)[]): Promise<string[]>;
export declare function removeKeywordsFromConfig(keywordIds: string[], configId: string): Promise<string[]>;
export declare function setKeywordsPinned(keywordIds: string[], configId: string, pinned: boolean): Promise<string[]>;
export declare function updateKeywordMetrics(updates: Array<{
    id: string;
    searchVolume: number | null;
    keywordDifficulty: number | null;
    cpc: number | null;
    metricsFetchedAt: string;
}>): Promise<void>;
/** Keyword counts keyed by config id. Configs with no keywords are absent. */
export declare function getKeywordCountsForConfigs(configIds: string[]): Promise<Map<string, number>>;
