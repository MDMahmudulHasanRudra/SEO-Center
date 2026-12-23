import { getObservations, getObservation, getObservationSummaries } from "./aiVisibilityResultRepository";
export type { ObservationWithPrompt } from "./aiVisibilityResultRepository";
import { aiRuns, aiObservations, aiSources, aiMatches } from "@/db/schema";
import { getTracker, getConfiguration, saveConfiguration, replaceResearchKeywords, type ObservationRow, type RunRow, type TrackerRow } from "./aiVisibilityConfigurationRepository";
export type { ConfigurationRows, RunRow, ObservationRow, PromptRow, TrackerRow, } from "./aiVisibilityConfigurationRepository";
declare function enableScheduleIfUnchanged(tracker: TrackerRow, promptIds: string[], changes: Pick<TrackerRow, "enabled" | "scheduleInterval" | "nextCheckAt" | "lastSkipReason">): Promise<boolean>;
/** One atomic batch; the one-active-run index rejects a second active run. */
declare function createRun(run: typeof aiRuns.$inferInsert, observations: (typeof aiObservations.$inferInsert)[]): Promise<void>;
declare function getRun(projectId: string, runId: string): Promise<{
    id: string;
    trackerId: string;
    projectId: string;
    trigger: "baseline" | "manual" | "scheduled";
    status: "completed" | "failed" | "partial" | "queued" | "running";
    locationCode: number;
    languageCode: string;
    createdAt: string;
    completedAt: string | null;
}>;
declare function getRunInternal(runId: string): Promise<{
    id: string;
    trackerId: string;
    projectId: string;
    trigger: "baseline" | "manual" | "scheduled";
    status: "completed" | "failed" | "partial" | "queued" | "running";
    locationCode: number;
    languageCode: string;
    createdAt: string;
    completedAt: string | null;
}>;
declare function listRuns(projectId: string, limit?: number): Promise<{
    id: string;
    trackerId: string;
    projectId: string;
    trigger: "baseline" | "manual" | "scheduled";
    status: "completed" | "failed" | "partial" | "queued" | "running";
    locationCode: number;
    languageCode: string;
    createdAt: string;
    completedAt: string | null;
}[]>;
declare function getActiveRun(trackerId: string): Promise<{
    id: string;
    trackerId: string;
    projectId: string;
    trigger: "baseline" | "manual" | "scheduled";
    status: "completed" | "failed" | "partial" | "queued" | "running";
    locationCode: number;
    languageCode: string;
    createdAt: string;
    completedAt: string | null;
}>;
declare function getEvidence(observationIds: string[]): Promise<{
    sources: {
        domain: string;
        id: string;
        observationId: string;
        position: number;
        title: string | null;
        url: string;
    }[];
    matches: {
        cited: boolean;
        domain: string;
        firstMention: number | null;
        id: string;
        mentioned: boolean;
        name: string;
        observationId: string;
        own: boolean;
    }[];
}>;
/**
 * Prompts with at least one collected answer, in any run. A completed
 * collection with no answer text (no AI Overview shown) does not count.
 */
declare function listAnsweredPromptIds(trackerId: string): Promise<string[]>;
/** Replaces an answer's evidence, so a retried collect step stays idempotent. */
declare function persistAnswer(input: {
    observationId: string;
    values: Partial<ObservationRow>;
    sources: (typeof aiSources.$inferInsert)[];
    matches: (typeof aiMatches.$inferInsert)[];
}): Promise<void>;
/** Fails the given answers, or every unfinished answer in the run. */
declare function failPendingObservations(runId: string, error: string, ids?: string[]): Promise<void>;
/** Advances a due tracker only if no one else has since, like claimDueConfig. */
declare function claimDueTracker(input: {
    trackerId: string;
    observedNextCheckAt: string;
    values: Partial<TrackerRow>;
}): Promise<boolean>;
export declare const AiVisibilityRepository: {
    listResearchKeywords: (projectId: string) => Promise<string[]>;
    replaceResearchKeywords: typeof replaceResearchKeywords;
    getTracker: typeof getTracker;
    getConfiguration: typeof getConfiguration;
    saveConfiguration: typeof saveConfiguration;
    enableScheduleIfUnchanged: typeof enableScheduleIfUnchanged;
    updateTracker: (id: string, values: Partial<TrackerRow>) => Omit<import("drizzle-orm/sqlite-core").SQLiteUpdateBase<import("drizzle-orm/sqlite-core").SQLiteTableWithColumns<{
        name: "ai_trackers";
        schema: undefined;
        columns: {
            id: import("drizzle-orm/sqlite-core").SQLiteColumn<{
                name: "id";
                tableName: "ai_trackers";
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
                tableName: "ai_trackers";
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
            enabled: import("drizzle-orm/sqlite-core").SQLiteColumn<{
                name: "enabled";
                tableName: "ai_trackers";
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
            chatgpt: import("drizzle-orm/sqlite-core").SQLiteColumn<{
                name: "chatgpt";
                tableName: "ai_trackers";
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
            gemini: import("drizzle-orm/sqlite-core").SQLiteColumn<{
                name: "gemini";
                tableName: "ai_trackers";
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
            claude: import("drizzle-orm/sqlite-core").SQLiteColumn<{
                name: "claude";
                tableName: "ai_trackers";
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
            perplexity: import("drizzle-orm/sqlite-core").SQLiteColumn<{
                name: "perplexity";
                tableName: "ai_trackers";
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
            googleAiOverview: import("drizzle-orm/sqlite-core").SQLiteColumn<{
                name: "google_ai_overview";
                tableName: "ai_trackers";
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
            googleAiMode: import("drizzle-orm/sqlite-core").SQLiteColumn<{
                name: "google_ai_mode";
                tableName: "ai_trackers";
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
            locationCode: import("drizzle-orm/sqlite-core").SQLiteColumn<{
                name: "location_code";
                tableName: "ai_trackers";
                dataType: "number";
                columnType: "SQLiteInteger";
                data: number;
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
            languageCode: import("drizzle-orm/sqlite-core").SQLiteColumn<{
                name: "language_code";
                tableName: "ai_trackers";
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
            scheduleInterval: import("drizzle-orm/sqlite-core").SQLiteColumn<{
                name: "schedule_interval";
                tableName: "ai_trackers";
                dataType: "string";
                columnType: "SQLiteText";
                data: "daily" | "monthly" | "weekly";
                driverParam: string;
                notNull: true;
                hasDefault: true;
                isPrimaryKey: false;
                isAutoincrement: false;
                hasRuntimeDefault: false;
                enumValues: ["daily", "weekly", "monthly"];
                baseColumn: never;
                identity: undefined;
                generated: undefined;
            }, {}, {
                length: number | undefined;
            }>;
            nextCheckAt: import("drizzle-orm/sqlite-core").SQLiteColumn<{
                name: "next_check_at";
                tableName: "ai_trackers";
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
            lastSkipReason: import("drizzle-orm/sqlite-core").SQLiteColumn<{
                name: "last_skip_reason";
                tableName: "ai_trackers";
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
                tableName: "ai_trackers";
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
    }>, "async", D1Result<unknown>, undefined, undefined, false, "fullJoin" | "innerJoin" | "leftJoin" | "rightJoin" | "where">, "fullJoin" | "innerJoin" | "leftJoin" | "rightJoin" | "where">;
    claimDueTracker: typeof claimDueTracker;
    /** Oldest due first; every processed tracker advances its next check. */
    listDue: (now: string) => Omit<import("drizzle-orm/sqlite-core").SQLiteSelectBase<"ai_trackers", "async", D1Response & {
        results: unknown[];
    }, {
        tracker: import("drizzle-orm/sqlite-core").SQLiteTableWithColumns<{
            name: "ai_trackers";
            schema: undefined;
            columns: {
                id: import("drizzle-orm/sqlite-core").SQLiteColumn<{
                    name: "id";
                    tableName: "ai_trackers";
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
                    tableName: "ai_trackers";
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
                enabled: import("drizzle-orm/sqlite-core").SQLiteColumn<{
                    name: "enabled";
                    tableName: "ai_trackers";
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
                chatgpt: import("drizzle-orm/sqlite-core").SQLiteColumn<{
                    name: "chatgpt";
                    tableName: "ai_trackers";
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
                gemini: import("drizzle-orm/sqlite-core").SQLiteColumn<{
                    name: "gemini";
                    tableName: "ai_trackers";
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
                claude: import("drizzle-orm/sqlite-core").SQLiteColumn<{
                    name: "claude";
                    tableName: "ai_trackers";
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
                perplexity: import("drizzle-orm/sqlite-core").SQLiteColumn<{
                    name: "perplexity";
                    tableName: "ai_trackers";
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
                googleAiOverview: import("drizzle-orm/sqlite-core").SQLiteColumn<{
                    name: "google_ai_overview";
                    tableName: "ai_trackers";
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
                googleAiMode: import("drizzle-orm/sqlite-core").SQLiteColumn<{
                    name: "google_ai_mode";
                    tableName: "ai_trackers";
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
                locationCode: import("drizzle-orm/sqlite-core").SQLiteColumn<{
                    name: "location_code";
                    tableName: "ai_trackers";
                    dataType: "number";
                    columnType: "SQLiteInteger";
                    data: number;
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
                languageCode: import("drizzle-orm/sqlite-core").SQLiteColumn<{
                    name: "language_code";
                    tableName: "ai_trackers";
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
                scheduleInterval: import("drizzle-orm/sqlite-core").SQLiteColumn<{
                    name: "schedule_interval";
                    tableName: "ai_trackers";
                    dataType: "string";
                    columnType: "SQLiteText";
                    data: "daily" | "monthly" | "weekly";
                    driverParam: string;
                    notNull: true;
                    hasDefault: true;
                    isPrimaryKey: false;
                    isAutoincrement: false;
                    hasRuntimeDefault: false;
                    enumValues: ["daily", "weekly", "monthly"];
                    baseColumn: never;
                    identity: undefined;
                    generated: undefined;
                }, {}, {
                    length: number | undefined;
                }>;
                nextCheckAt: import("drizzle-orm/sqlite-core").SQLiteColumn<{
                    name: "next_check_at";
                    tableName: "ai_trackers";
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
                lastSkipReason: import("drizzle-orm/sqlite-core").SQLiteColumn<{
                    name: "last_skip_reason";
                    tableName: "ai_trackers";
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
                    tableName: "ai_trackers";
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
        organizationId: import("drizzle-orm/sqlite-core").SQLiteColumn<{
            name: "organization_id";
            tableName: "projects";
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
    }, "partial", Record<"ai_trackers", "not-null"> & {
        projects: "not-null";
    }, false, "limit" | "orderBy" | "where", {
        tracker: {
            id: string;
            projectId: string;
            enabled: boolean;
            chatgpt: boolean;
            gemini: boolean;
            claude: boolean;
            perplexity: boolean;
            googleAiOverview: boolean;
            googleAiMode: boolean;
            locationCode: number;
            languageCode: string;
            scheduleInterval: "daily" | "monthly" | "weekly";
            nextCheckAt: string | null;
            lastSkipReason: string | null;
            createdAt: string;
        };
        organizationId: string;
    }[], {
        tracker: {
            id: import("drizzle-orm/sqlite-core").SQLiteColumn<{
                name: "id";
                tableName: "ai_trackers";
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
                tableName: "ai_trackers";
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
            enabled: import("drizzle-orm/sqlite-core").SQLiteColumn<{
                name: "enabled";
                tableName: "ai_trackers";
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
            chatgpt: import("drizzle-orm/sqlite-core").SQLiteColumn<{
                name: "chatgpt";
                tableName: "ai_trackers";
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
            gemini: import("drizzle-orm/sqlite-core").SQLiteColumn<{
                name: "gemini";
                tableName: "ai_trackers";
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
            claude: import("drizzle-orm/sqlite-core").SQLiteColumn<{
                name: "claude";
                tableName: "ai_trackers";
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
            perplexity: import("drizzle-orm/sqlite-core").SQLiteColumn<{
                name: "perplexity";
                tableName: "ai_trackers";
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
            googleAiOverview: import("drizzle-orm/sqlite-core").SQLiteColumn<{
                name: "google_ai_overview";
                tableName: "ai_trackers";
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
            googleAiMode: import("drizzle-orm/sqlite-core").SQLiteColumn<{
                name: "google_ai_mode";
                tableName: "ai_trackers";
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
            locationCode: import("drizzle-orm/sqlite-core").SQLiteColumn<{
                name: "location_code";
                tableName: "ai_trackers";
                dataType: "number";
                columnType: "SQLiteInteger";
                data: number;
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
            languageCode: import("drizzle-orm/sqlite-core").SQLiteColumn<{
                name: "language_code";
                tableName: "ai_trackers";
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
            scheduleInterval: import("drizzle-orm/sqlite-core").SQLiteColumn<{
                name: "schedule_interval";
                tableName: "ai_trackers";
                dataType: "string";
                columnType: "SQLiteText";
                data: "daily" | "monthly" | "weekly";
                driverParam: string;
                notNull: true;
                hasDefault: true;
                isPrimaryKey: false;
                isAutoincrement: false;
                hasRuntimeDefault: false;
                enumValues: ["daily", "weekly", "monthly"];
                baseColumn: never;
                identity: undefined;
                generated: undefined;
            }, {}, {
                length: number | undefined;
            }>;
            nextCheckAt: import("drizzle-orm/sqlite-core").SQLiteColumn<{
                name: "next_check_at";
                tableName: "ai_trackers";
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
            lastSkipReason: import("drizzle-orm/sqlite-core").SQLiteColumn<{
                name: "last_skip_reason";
                tableName: "ai_trackers";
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
                tableName: "ai_trackers";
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
        organizationId: import("drizzle-orm/sqlite-core").SQLiteColumn<{
            name: "organization_id";
            tableName: "projects";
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
    }>, "limit" | "orderBy" | "where">;
    createRun: typeof createRun;
    getRun: typeof getRun;
    getRunInternal: typeof getRunInternal;
    listRuns: typeof listRuns;
    getActiveRun: typeof getActiveRun;
    latestLiveRunId: (projectId: string) => Promise<string>;
    getLatestScheduledRun: (projectId: string) => Promise<{
        id: string;
        trackerId: string;
        projectId: string;
        trigger: "baseline" | "manual" | "scheduled";
        status: "completed" | "failed" | "partial" | "queued" | "running";
        locationCode: number;
        languageCode: string;
        createdAt: string;
        completedAt: string | null;
    }>;
    updateRun: (id: string, values: Partial<RunRow>) => Omit<import("drizzle-orm/sqlite-core").SQLiteUpdateBase<import("drizzle-orm/sqlite-core").SQLiteTableWithColumns<{
        name: "ai_runs";
        schema: undefined;
        columns: {
            id: import("drizzle-orm/sqlite-core").SQLiteColumn<{
                name: "id";
                tableName: "ai_runs";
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
            trackerId: import("drizzle-orm/sqlite-core").SQLiteColumn<{
                name: "tracker_id";
                tableName: "ai_runs";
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
            projectId: import("drizzle-orm/sqlite-core").SQLiteColumn<{
                name: "project_id";
                tableName: "ai_runs";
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
            trigger: import("drizzle-orm/sqlite-core").SQLiteColumn<{
                name: "trigger";
                tableName: "ai_runs";
                dataType: "string";
                columnType: "SQLiteText";
                data: "baseline" | "manual" | "scheduled";
                driverParam: string;
                notNull: true;
                hasDefault: false;
                isPrimaryKey: false;
                isAutoincrement: false;
                hasRuntimeDefault: false;
                enumValues: ["baseline", "scheduled", "manual"];
                baseColumn: never;
                identity: undefined;
                generated: undefined;
            }, {}, {
                length: number | undefined;
            }>;
            status: import("drizzle-orm/sqlite-core").SQLiteColumn<{
                name: "status";
                tableName: "ai_runs";
                dataType: "string";
                columnType: "SQLiteText";
                data: "completed" | "failed" | "partial" | "queued" | "running";
                driverParam: string;
                notNull: true;
                hasDefault: true;
                isPrimaryKey: false;
                isAutoincrement: false;
                hasRuntimeDefault: false;
                enumValues: ["queued", "running", "completed", "partial", "failed"];
                baseColumn: never;
                identity: undefined;
                generated: undefined;
            }, {}, {
                length: number | undefined;
            }>;
            locationCode: import("drizzle-orm/sqlite-core").SQLiteColumn<{
                name: "location_code";
                tableName: "ai_runs";
                dataType: "number";
                columnType: "SQLiteInteger";
                data: number;
                driverParam: number;
                notNull: true;
                hasDefault: false;
                isPrimaryKey: false;
                isAutoincrement: false;
                hasRuntimeDefault: false;
                enumValues: undefined;
                baseColumn: never;
                identity: undefined;
                generated: undefined;
            }, {}, {}>;
            languageCode: import("drizzle-orm/sqlite-core").SQLiteColumn<{
                name: "language_code";
                tableName: "ai_runs";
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
            createdAt: import("drizzle-orm/sqlite-core").SQLiteColumn<{
                name: "created_at";
                tableName: "ai_runs";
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
            completedAt: import("drizzle-orm/sqlite-core").SQLiteColumn<{
                name: "completed_at";
                tableName: "ai_runs";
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
    }>, "async", D1Result<unknown>, undefined, undefined, false, "fullJoin" | "innerJoin" | "leftJoin" | "rightJoin" | "where">, "fullJoin" | "innerJoin" | "leftJoin" | "rightJoin" | "where">;
    /**
     * Updates a run only while it is queued or running, and reports whether it
     * did, so a failed run can't be restarted by a workflow that read it first.
     */
    updateActiveRun: (id: string, values: Partial<RunRow>) => Promise<boolean>;
    getObservations: typeof getObservations;
    getObservationSummaries: typeof getObservationSummaries;
    getObservation: typeof getObservation;
    listAnsweredPromptIds: typeof listAnsweredPromptIds;
    getObservationStatuses: (runIds: string[]) => Omit<import("drizzle-orm/sqlite-core").SQLiteSelectBase<"ai_observations", "async", D1Response & {
        results: unknown[];
    }, {
        runId: import("drizzle-orm/sqlite-core").SQLiteColumn<{
            name: "run_id";
            tableName: "ai_observations";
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
        status: import("drizzle-orm/sqlite-core").SQLiteColumn<{
            name: "status";
            tableName: "ai_observations";
            dataType: "string";
            columnType: "SQLiteText";
            data: "completed" | "failed" | "pending";
            driverParam: string;
            notNull: true;
            hasDefault: true;
            isPrimaryKey: false;
            isAutoincrement: false;
            hasRuntimeDefault: false;
            enumValues: ["pending", "completed", "failed"];
            baseColumn: never;
            identity: undefined;
            generated: undefined;
        }, {}, {
            length: number | undefined;
        }>;
        error: import("drizzle-orm/sqlite-core").SQLiteColumn<{
            name: "error";
            tableName: "ai_observations";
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
    }, "partial", Record<"ai_observations", "not-null">, false, "where", {
        runId: string;
        status: "completed" | "failed" | "pending";
        error: string | null;
    }[], {
        runId: import("drizzle-orm/sqlite-core").SQLiteColumn<{
            name: "run_id";
            tableName: "ai_observations";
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
        status: import("drizzle-orm/sqlite-core").SQLiteColumn<{
            name: "status";
            tableName: "ai_observations";
            dataType: "string";
            columnType: "SQLiteText";
            data: "completed" | "failed" | "pending";
            driverParam: string;
            notNull: true;
            hasDefault: true;
            isPrimaryKey: false;
            isAutoincrement: false;
            hasRuntimeDefault: false;
            enumValues: ["pending", "completed", "failed"];
            baseColumn: never;
            identity: undefined;
            generated: undefined;
        }, {}, {
            length: number | undefined;
        }>;
        error: import("drizzle-orm/sqlite-core").SQLiteColumn<{
            name: "error";
            tableName: "ai_observations";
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
    }>, "where"> | Promise<never[]>;
    listPendingObservationIds: (runId: string) => Promise<string[]>;
    listFailedObservationIds: (runId: string, errors: string[]) => Promise<string[]>;
    getEvidence: typeof getEvidence;
    persistAnswer: typeof persistAnswer;
    failPendingObservations: typeof failPendingObservations;
    getProject: (projectId: string) => Promise<{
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
        analyticsProvider: import("@/shared/analytics").AnalyticsProvider | null;
    }>;
    listCompetitors: (projectId: string) => Omit<import("drizzle-orm/sqlite-core").SQLiteSelectBase<"project_competitors", "async", D1Response & {
        results: unknown[];
    }, {
        id: import("drizzle-orm/sqlite-core").SQLiteColumn<{
            name: "id";
            tableName: "project_competitors";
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
            tableName: "project_competitors";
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
        domain: import("drizzle-orm/sqlite-core").SQLiteColumn<{
            name: "domain";
            tableName: "project_competitors";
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
        name: import("drizzle-orm/sqlite-core").SQLiteColumn<{
            name: "name";
            tableName: "project_competitors";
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
        notes: import("drizzle-orm/sqlite-core").SQLiteColumn<{
            name: "notes";
            tableName: "project_competitors";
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
        updatedAt: import("drizzle-orm/sqlite-core").SQLiteColumn<{
            name: "updated_at";
            tableName: "project_competitors";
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
        updatedBy: import("drizzle-orm/sqlite-core").SQLiteColumn<{
            name: "updated_by";
            tableName: "project_competitors";
            dataType: "string";
            columnType: "SQLiteText";
            data: "agent" | "mcp" | "user";
            driverParam: string;
            notNull: true;
            hasDefault: false;
            isPrimaryKey: false;
            isAutoincrement: false;
            hasRuntimeDefault: false;
            enumValues: ["user", "agent", "mcp"];
            baseColumn: never;
            identity: undefined;
            generated: undefined;
        }, {}, {
            length: number | undefined;
        }>;
    }, "single", Record<"project_competitors", "not-null">, false, "where", {
        id: string;
        projectId: string;
        domain: string;
        name: string | null;
        notes: string | null;
        updatedAt: string;
        updatedBy: "agent" | "mcp" | "user";
    }[], {
        id: import("drizzle-orm/sqlite-core").SQLiteColumn<{
            name: "id";
            tableName: "project_competitors";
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
            tableName: "project_competitors";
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
        domain: import("drizzle-orm/sqlite-core").SQLiteColumn<{
            name: "domain";
            tableName: "project_competitors";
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
        name: import("drizzle-orm/sqlite-core").SQLiteColumn<{
            name: "name";
            tableName: "project_competitors";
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
        notes: import("drizzle-orm/sqlite-core").SQLiteColumn<{
            name: "notes";
            tableName: "project_competitors";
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
        updatedAt: import("drizzle-orm/sqlite-core").SQLiteColumn<{
            name: "updated_at";
            tableName: "project_competitors";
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
        updatedBy: import("drizzle-orm/sqlite-core").SQLiteColumn<{
            name: "updated_by";
            tableName: "project_competitors";
            dataType: "string";
            columnType: "SQLiteText";
            data: "agent" | "mcp" | "user";
            driverParam: string;
            notNull: true;
            hasDefault: false;
            isPrimaryKey: false;
            isAutoincrement: false;
            hasRuntimeDefault: false;
            enumValues: ["user", "agent", "mcp"];
            baseColumn: never;
            identity: undefined;
            generated: undefined;
        }, {}, {
            length: number | undefined;
        }>;
    }>, "where">;
};
