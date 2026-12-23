import { keywordMetrics, savedKeywords } from "@/db/schema";
import { type SavedKeywordTagRecord } from "./SavedKeywordTagsRepository";
type SavedKeywordRecord = typeof savedKeywords.$inferSelect;
type KeywordMetricRecord = typeof keywordMetrics.$inferSelect;
type SavedKeywordsListParams = {
    projectId: string;
    search?: string;
    includeTerms?: string[];
    excludeTerms?: string[];
    minVolume?: number | null;
    maxVolume?: number | null;
    minCpc?: number | null;
    maxCpc?: number | null;
    minDifficulty?: number | null;
    maxDifficulty?: number | null;
    tagIds?: string[];
    tagNames?: string[];
    page?: number;
    pageSize?: number;
    sort?: SavedKeywordSortField;
    order?: "asc" | "desc";
};
type SavedKeywordSortField = "createdAt" | "keyword" | "searchVolume" | "cpc" | "competition" | "keywordDifficulty" | "fetchedAt";
type SavedKeywordListRow = {
    row: SavedKeywordRecord;
    metric: KeywordMetricRecord | null;
    tags: SavedKeywordTagRecord[];
};
type Metric = Omit<KeywordMetricRecord, "id" | "fetchedAt">;
/** Store one project's metrics in a single market. A multi-row Postgres
 * upsert must never target the same keyword twice in one statement. */
declare function upsertKeywordMetrics(market: Pick<Metric, "projectId" | "locationCode" | "languageCode">, metrics: Omit<Metric, keyof typeof market>[]): Promise<void>;
declare function countSavedKeywords(projectId: string): Promise<number>;
declare function saveKeywordsToProject(params: {
    projectId: string;
    keywords: string[];
    locationCode: number;
    languageCode: string;
}): Promise<SavedKeywordRecord[]>;
declare function listSavedKeywordsByProject(params: SavedKeywordsListParams): Promise<{
    rows: SavedKeywordListRow[];
    totalCount: number;
    tags: (SavedKeywordTagRecord & {
        keywordCount: number;
    })[];
}>;
declare function countSavedKeywordsForOrganization(organizationId: string): Promise<number>;
declare function listSavedKeywordRowsByKeywords(params: {
    projectId: string;
    keywords: string[];
    locationCode: number;
    languageCode: string;
}): Promise<{
    createdAt: string;
    id: string;
    keyword: string;
    languageCode: string;
    locationCode: number;
    projectId: string;
}[]>;
declare function removeSavedKeywords(savedKeywordIds: string[], projectId: string): Promise<number>;
export declare const KeywordResearchRepository: {
    readonly upsertKeywordMetrics: typeof upsertKeywordMetrics;
    readonly countSavedKeywords: typeof countSavedKeywords;
    readonly saveKeywordsToProject: typeof saveKeywordsToProject;
    readonly countSavedKeywordsForOrganization: typeof countSavedKeywordsForOrganization;
    readonly listSavedKeywordRowsByKeywords: typeof listSavedKeywordRowsByKeywords;
    readonly listSavedKeywordsByProject: typeof listSavedKeywordsByProject;
    readonly addTagsToSavedKeywords: (params: {
        projectId: string;
        savedKeywordIds: string[];
        tagNames: string[];
    }) => Promise<{
        savedKeywordCount: number;
        tags: {
            id: string;
            projectId: string;
            name: string;
            normalizedName: string;
            color: string | null;
            createdAt: string;
        }[];
    }>;
    readonly replaceTagsForSavedKeywords: (params: {
        projectId: string;
        savedKeywordIds: string[];
        tagNames: string[];
    }) => Promise<{
        savedKeywordCount: number;
        tags: {
            id: string;
            projectId: string;
            name: string;
            normalizedName: string;
            color: string | null;
            createdAt: string;
        }[];
        removedCount: number;
    }>;
    readonly removeTagsFromSavedKeywords: (params: {
        projectId: string;
        savedKeywordIds: string[];
        tagIds: string[];
    }) => Promise<{
        removedCount: number;
        savedKeywordCount: number;
        tags: {
            color: string | null;
            createdAt: string;
            id: string;
            name: string;
            normalizedName: string;
            projectId: string;
        }[];
    }>;
    readonly removeAllTagsFromSavedKeywords: (params: {
        projectId: string;
        savedKeywordIds: string[];
    }) => Promise<{
        removedCount: number;
        savedKeywordCount: number;
    }>;
    readonly updateSavedKeywordTag: (params: {
        projectId: string;
        tagId: string;
        name?: string;
        color?: string | null;
    }) => Promise<{
        color: string | null;
        createdAt: string;
        id: string;
        name: string;
        normalizedName: string;
        projectId: string;
    } | null>;
    readonly deleteSavedKeywordTag: (params: {
        projectId: string;
        tagId: string;
    }) => Promise<{
        status: "deleted";
    } | {
        status: "not_found";
    } | {
        status: "in_use";
        assignmentCount: number;
    }>;
    readonly removeSavedKeywords: typeof removeSavedKeywords;
};
export {};
