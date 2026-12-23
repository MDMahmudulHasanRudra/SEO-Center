import { localRankBusinesses } from "@/db/schema";
import type { LocalPointRow } from "./LocalSeoRepository";
type BusinessRow = typeof localRankBusinesses.$inferInsert;
export declare function getPendingPointIds(pointIds: string[]): Promise<Set<string>>;
export declare function savePoint(point: Pick<LocalPointRow, "id" | "scanId">, businesses: BusinessRow[], rankings: {
    businessId: string;
    rank: number;
}[], rank: number | null, resultsCount: number): Promise<void>;
export {};
