import type { RobotsResult } from "@/server/lib/audit/discovery";
import type { AuditConfig, CrawledPageResult } from "@/server/lib/audit/types";
import type { getAuditScratchpad, FrontierStats } from "@/server/features/audit/AuditScratchpad";
/**
 * Persists one crawled sub-batch: page rows and issues to the app DB, links
 * and newly discovered URLs to the scratchpad, and progress for the UI.
 */
export declare function persistCrawledPages(input: {
    auditId: string;
    workflowInstanceId: string;
    origin: string;
    robots: RobotsResult;
    sitePlatform: AuditConfig["sitePlatform"];
    scratchpad: ReturnType<typeof getAuditScratchpad>;
    pages: CrawledPageResult[];
    depthByUrl: Map<string, number | null>;
    maxPages: number;
}): Promise<FrontierStats>;
