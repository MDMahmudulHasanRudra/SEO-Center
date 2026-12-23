import { deleteSavedKeywordTag, getSavedKeywords, getSerpAnalysis, removeSavedKeywords, research, saveKeywords, exportSavedKeywords, updateSavedKeywordTag, updateSavedKeywordTags, refreshSavedKeywordMetrics } from "@/server/features/keywords/services/research";
export declare const KeywordResearchService: {
    readonly research: typeof research;
    readonly getSerpAnalysis: typeof getSerpAnalysis;
    readonly saveKeywords: typeof saveKeywords;
    readonly getSavedKeywords: typeof getSavedKeywords;
    readonly exportSavedKeywords: typeof exportSavedKeywords;
    readonly updateSavedKeywordTags: typeof updateSavedKeywordTags;
    readonly updateSavedKeywordTag: typeof updateSavedKeywordTag;
    readonly deleteSavedKeywordTag: typeof deleteSavedKeywordTag;
    readonly removeSavedKeywords: typeof removeSavedKeywords;
    readonly refreshSavedKeywordMetrics: typeof refreshSavedKeywordMetrics;
};
