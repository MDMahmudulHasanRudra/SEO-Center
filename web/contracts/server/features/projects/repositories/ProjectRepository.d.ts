import type { AnalyticsProvider } from "@/shared/analytics";
declare function listProjects(organizationId: string): Promise<{
    aiResearchKeywords: string | null;
    analyticsProvider: AnalyticsProvider | null;
    archivedAt: string | null;
    brandName: string | null;
    createdAt: string;
    domain: string | null;
    id: string;
    indexnowKey: string | null;
    languageCode: string;
    locationCode: number;
    name: string;
    organizationId: string;
}[]>;
declare function selectMemberProjects(organizationId: string, userId: string): import("drizzle-orm/sqlite-core").SQLiteSelectBase<"projects", "async", D1Response & {
    results: unknown[];
}, {
    id: import("drizzle-orm/sqlite-core").SQLiteColumn<{
        name: "id";
        tableName: "projects";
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
    name: import("drizzle-orm/sqlite-core").SQLiteColumn<{
        name: "name";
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
    brandName: import("drizzle-orm/sqlite-core").SQLiteColumn<{
        name: "brand_name";
        tableName: "projects";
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
    domain: import("drizzle-orm/sqlite-core").SQLiteColumn<{
        name: "domain";
        tableName: "projects";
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
    locationCode: import("drizzle-orm/sqlite-core").SQLiteColumn<{
        name: "location_code";
        tableName: "projects";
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
        tableName: "projects";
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
    createdAt: import("drizzle-orm/sqlite-core").SQLiteColumn<{
        name: "created_at";
        tableName: "projects";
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
    archivedAt: import("drizzle-orm/sqlite-core").SQLiteColumn<{
        name: "archived_at";
        tableName: "projects";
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
    aiResearchKeywords: import("drizzle-orm/sqlite-core").SQLiteColumn<{
        name: "ai_research_keywords";
        tableName: "projects";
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
    indexnowKey: import("drizzle-orm/sqlite-core").SQLiteColumn<{
        name: "indexnow_key";
        tableName: "projects";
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
    analyticsProvider: import("drizzle-orm/sqlite-core").SQLiteColumn<{
        name: "analytics_provider";
        tableName: "projects";
        dataType: "string";
        columnType: "SQLiteText";
        data: AnalyticsProvider;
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
        $type: AnalyticsProvider;
    }>;
}, "partial", Record<"projects", "not-null"> & {
    member_projects: "not-null";
} & {
    member: "not-null";
}, true, never, {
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
}[], {
    id: import("drizzle-orm/sqlite-core").SQLiteColumn<{
        name: "id";
        tableName: "projects";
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
    name: import("drizzle-orm/sqlite-core").SQLiteColumn<{
        name: "name";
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
    brandName: import("drizzle-orm/sqlite-core").SQLiteColumn<{
        name: "brand_name";
        tableName: "projects";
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
    domain: import("drizzle-orm/sqlite-core").SQLiteColumn<{
        name: "domain";
        tableName: "projects";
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
    locationCode: import("drizzle-orm/sqlite-core").SQLiteColumn<{
        name: "location_code";
        tableName: "projects";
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
        tableName: "projects";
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
    createdAt: import("drizzle-orm/sqlite-core").SQLiteColumn<{
        name: "created_at";
        tableName: "projects";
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
    archivedAt: import("drizzle-orm/sqlite-core").SQLiteColumn<{
        name: "archived_at";
        tableName: "projects";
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
    aiResearchKeywords: import("drizzle-orm/sqlite-core").SQLiteColumn<{
        name: "ai_research_keywords";
        tableName: "projects";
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
    indexnowKey: import("drizzle-orm/sqlite-core").SQLiteColumn<{
        name: "indexnow_key";
        tableName: "projects";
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
    analyticsProvider: import("drizzle-orm/sqlite-core").SQLiteColumn<{
        name: "analytics_provider";
        tableName: "projects";
        dataType: "string";
        columnType: "SQLiteText";
        data: AnalyticsProvider;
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
        $type: AnalyticsProvider;
    }>;
}>;
declare function listProjectsForMember(organizationId: string, userId: string): Promise<{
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
}[]>;
declare function getProjectForMember(projectId: string, organizationId: string, userId: string): Promise<{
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
}>;
declare function countProjects(organizationId: string): Promise<number>;
declare function getProjectForOrganization(projectId: string, organizationId: string): Promise<{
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
}>;
declare function getArchivedProjectForOrganization(projectId: string, organizationId: string): Promise<{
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
}>;
declare function getProjectById(projectId: string): Promise<{
    organizationId: string;
}>;
declare function createProject(organizationId: string, name: string, domain?: string, market?: {
    locationCode: number;
    languageCode: string;
}): Promise<{
    aiResearchKeywords: string | null;
    analyticsProvider: AnalyticsProvider | null;
    archivedAt: string | null;
    brandName: string | null;
    createdAt: string;
    domain: string | null;
    id: string;
    indexnowKey: string | null;
    languageCode: string;
    locationCode: number;
    name: string;
    organizationId: string;
}>;
declare function updateProject(projectId: string, organizationId: string, input: {
    name: string;
    brandName?: string;
    domain?: string;
    market?: {
        locationCode: number;
        languageCode: string;
    };
}): Promise<{
    aiResearchKeywords: string | null;
    analyticsProvider: AnalyticsProvider | null;
    archivedAt: string | null;
    brandName: string | null;
    createdAt: string;
    domain: string | null;
    id: string;
    indexnowKey: string | null;
    languageCode: string;
    locationCode: number;
    name: string;
    organizationId: string;
}>;
declare function updateProjectWebsite(projectId: string, organizationId: string, domain: string, market: {
    locationCode: number;
    languageCode: string;
}): Promise<{
    aiResearchKeywords: string | null;
    analyticsProvider: AnalyticsProvider | null;
    archivedAt: string | null;
    brandName: string | null;
    createdAt: string;
    domain: string | null;
    id: string;
    indexnowKey: string | null;
    languageCode: string;
    locationCode: number;
    name: string;
    organizationId: string;
}>;
/** The analytics source chosen for the project, if one was. */
declare function getAnalyticsProvider(projectId: string): Promise<AnalyticsProvider | null>;
declare function setAnalyticsProvider(projectId: string, provider: AnalyticsProvider): Promise<void>;
declare function setIndexNowKeyIfMissing(projectId: string, organizationId: string, key: string): Promise<void>;
declare function tryCreateDefaultProject(organizationId: string): Promise<`${string}-${string}-${string}-${string}-${string}` | null>;
declare function listArchivedProjects(organizationId: string): Promise<{
    aiResearchKeywords: string | null;
    analyticsProvider: AnalyticsProvider | null;
    archivedAt: string | null;
    brandName: string | null;
    createdAt: string;
    domain: string | null;
    id: string;
    indexnowKey: string | null;
    languageCode: string;
    locationCode: number;
    name: string;
    organizationId: string;
}[]>;
declare function restoreProject(projectId: string, organizationId: string): Promise<void>;
declare function archiveProject(projectId: string, organizationId: string): Promise<void>;
declare function deleteArchivedProject(projectId: string, organizationId: string): Promise<string[] | null>;
export declare const ProjectRepository: {
    readonly selectMemberProjects: typeof selectMemberProjects;
    readonly listProjects: typeof listProjects;
    readonly listProjectsForMember: typeof listProjectsForMember;
    readonly listArchivedProjects: typeof listArchivedProjects;
    readonly countProjects: typeof countProjects;
    readonly getProjectForOrganization: typeof getProjectForOrganization;
    readonly getProjectForMember: typeof getProjectForMember;
    readonly getArchivedProjectForOrganization: typeof getArchivedProjectForOrganization;
    readonly getProjectById: typeof getProjectById;
    readonly createProject: typeof createProject;
    readonly updateProject: typeof updateProject;
    readonly updateProjectWebsite: typeof updateProjectWebsite;
    readonly setIndexNowKeyIfMissing: typeof setIndexNowKeyIfMissing;
    readonly getAnalyticsProvider: typeof getAnalyticsProvider;
    readonly setAnalyticsProvider: typeof setAnalyticsProvider;
    readonly tryCreateDefaultProject: typeof tryCreateDefaultProject;
    readonly archiveProject: typeof archiveProject;
    readonly restoreProject: typeof restoreProject;
    readonly deleteArchivedProject: typeof deleteArchivedProject;
};
export {};
