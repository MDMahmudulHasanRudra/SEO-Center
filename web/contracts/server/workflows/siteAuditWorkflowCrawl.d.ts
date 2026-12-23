import { type WorkflowStep } from "cloudflare:workers";
import type { RobotsResult } from "@/server/lib/audit/discovery";
import type { AuditConfig } from "@/server/lib/audit/types";
import { type RenderUsage } from "@/shared/audit-rendering";
import type { CRAWL_STOP_ISSUE_TYPES } from "@/shared/audit-issues";
import type { CrawlerAccess } from "@/shared/crawler-access";
type CrawlPhaseParams = {
    auditId: string;
    workflowInstanceId: string;
    origin: string;
    maxPages: number;
    robots: RobotsResult;
    /** Frontier size after discovery seeding (from the discover-urls step). */
    seededCount: number;
    renderJavaScript?: boolean;
    sitePlatform?: AuditConfig["sitePlatform"];
    /**
     * Rendering totals across chunks. Mutated as each chunk step returns, so a
     * failed audit can still settle what its completed chunks rendered.
     */
    renderUsage: RenderUsage;
    /** Crawler-access headers for the audited host, when the org has one. */
    access?: CrawlerAccess | null;
    /**
     * A metered rendered audit's credit hold. No fetch starts after its
     * deadline or once rendering it could cost more than it holds.
     */
    renderHold?: {
        deadlineAt: number;
        credits: number;
    };
};
export type CrawlPhaseResult = {
    pagesCrawled: number;
    /** True when the frontier was exhausted before hitting maxPages. */
    completed: boolean;
    /** The report's issue for a crawl that stopped with URLs left unvisited. */
    stopIssue?: {
        issueType: (typeof CRAWL_STOP_ISSUE_TYPES)[number];
        details?: Record<string, number>;
    };
};
export declare function runCrawlPhase(step: WorkflowStep, params: CrawlPhaseParams): Promise<CrawlPhaseResult>;
export {};
