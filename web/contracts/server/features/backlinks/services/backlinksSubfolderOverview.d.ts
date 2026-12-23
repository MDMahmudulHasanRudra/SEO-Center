import type { createDataforseoClient, normalizeBacklinksTarget } from "@/server/lib/dataforseo";
import type { BacklinksOverviewResult } from "@/server/features/backlinks/services/backlinksOverviewSchema";
/**
 * The summary and history endpoints only take a whole target, so subfolder
 * totals come from two filtered `total_count` reads of the backlinks list:
 * every link (`as_is`) and one per referring domain. Rank, spam scores,
 * new/lost, and trends have no filtered source and stay null/empty.
 */
export declare function buildSubfolderOverview(dataforseo: ReturnType<typeof createDataforseoClient>, normalizedTarget: ReturnType<typeof normalizeBacklinksTarget>, now: Date): Promise<BacklinksOverviewResult>;
