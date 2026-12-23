import { savedKeywordTags } from "@/db/schema";
export type SavedKeywordTagRecord = typeof savedKeywordTags.$inferSelect;
declare function getTagFilterIds(params: {
    projectId: string;
    tagIds?: string[];
    tagNames?: string[];
}): Promise<{
    tagIds: string[];
    emptyTagNameMatch: boolean;
}>;
declare function listSavedKeywordTagsByProject(projectId: string): Promise<{
    id: string;
    projectId: string;
    name: string;
    normalizedName: string;
    color: string | null;
    createdAt: string;
    keywordCount: number;
}[]>;
declare function listTagsBySavedKeywordIds(projectId: string, savedKeywordIds: string[]): Promise<Map<string, {
    color: string | null;
    createdAt: string;
    id: string;
    name: string;
    normalizedName: string;
    projectId: string;
}[]>>;
declare function addTagsToSavedKeywords(params: {
    projectId: string;
    savedKeywordIds: string[];
    tagNames: string[];
}): Promise<{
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
declare function replaceTagsForSavedKeywords(params: {
    projectId: string;
    savedKeywordIds: string[];
    tagNames: string[];
}): Promise<{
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
declare function removeTagsFromSavedKeywords(params: {
    projectId: string;
    savedKeywordIds: string[];
    tagIds: string[];
}): Promise<{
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
declare function removeAllTagsFromSavedKeywords(params: {
    projectId: string;
    savedKeywordIds: string[];
}): Promise<{
    removedCount: number;
    savedKeywordCount: number;
}>;
declare function updateSavedKeywordTag(params: {
    projectId: string;
    tagId: string;
    name?: string;
    color?: string | null;
}): Promise<{
    color: string | null;
    createdAt: string;
    id: string;
    name: string;
    normalizedName: string;
    projectId: string;
} | null>;
declare function deleteSavedKeywordTag(params: {
    projectId: string;
    tagId: string;
}): Promise<{
    status: "deleted";
} | {
    status: "not_found";
} | {
    status: "in_use";
    assignmentCount: number;
}>;
export declare const SavedKeywordTagsRepository: {
    readonly getTagFilterIds: typeof getTagFilterIds;
    readonly listSavedKeywordTagsByProject: typeof listSavedKeywordTagsByProject;
    readonly listTagsBySavedKeywordIds: typeof listTagsBySavedKeywordIds;
    readonly addTagsToSavedKeywords: typeof addTagsToSavedKeywords;
    readonly replaceTagsForSavedKeywords: typeof replaceTagsForSavedKeywords;
    readonly removeTagsFromSavedKeywords: typeof removeTagsFromSavedKeywords;
    readonly removeAllTagsFromSavedKeywords: typeof removeAllTagsFromSavedKeywords;
    readonly updateSavedKeywordTag: typeof updateSavedKeywordTag;
    readonly deleteSavedKeywordTag: typeof deleteSavedKeywordTag;
};
export {};
