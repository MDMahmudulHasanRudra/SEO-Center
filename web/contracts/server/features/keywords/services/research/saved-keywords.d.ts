import type { DeleteSavedKeywordTagInput, ExportSavedKeywordsInput, GetSavedKeywordsInput, RemoveSavedKeywordsInput, ResolvedSaveKeywordsInput, UpdateSavedKeywordTagInput, UpdateSavedKeywordTagsInput } from "@/types/schemas/keywords";
import type { SavedKeywordRow, SavedKeywordTagSummary } from "@/types/keywords";
export declare function saveKeywords(input: ResolvedSaveKeywordsInput & {
    organizationId: string;
}): Promise<{
    success: boolean;
    savedKeywordIds: string[];
}>;
export declare function getSavedKeywords(input: GetSavedKeywordsInput): Promise<{
    rows: SavedKeywordRow[];
    totalCount: number;
    tags: SavedKeywordTagSummary[];
}>;
export declare function exportSavedKeywords(input: ExportSavedKeywordsInput): Promise<{
    rows: SavedKeywordRow[];
}>;
export declare function updateSavedKeywordTags(input: UpdateSavedKeywordTagsInput): Promise<{
    success: boolean;
    taggedCount: number;
    addedTags: {
        id: string;
        name: string;
        normalizedName: string;
        color: string | null;
    }[];
    removedTagIds: string[];
    removedAssignments: number;
}>;
export declare function updateSavedKeywordTag(input: UpdateSavedKeywordTagInput): Promise<{
    success: false;
    tag?: undefined;
} | {
    success: true;
    tag: {
        id: string;
        name: string;
        normalizedName: string;
        color: string | null;
    };
}>;
export declare function deleteSavedKeywordTag(input: DeleteSavedKeywordTagInput): Promise<{
    success: boolean;
}>;
export declare function removeSavedKeywords(projectId: string, input: RemoveSavedKeywordsInput): Promise<{
    success: boolean;
    deletedCount: number;
}>;
