import { localRankKeywords } from "@/db/schema";
export declare function getKeywords(trackerId: string, includeArchived?: boolean): Promise<{
    id: string;
    trackerId: string;
    keyword: string;
    archivedAt: string | null;
}[]>;
export declare function saveKeywords(trackerId: string, keywords: (typeof localRankKeywords.$inferInsert)[], removedIds: string[]): Promise<void>;
