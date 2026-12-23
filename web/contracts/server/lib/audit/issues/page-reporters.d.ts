/**
 * Per-page issue reporters.
 *
 * Each reporter is a pure function over a single crawled page record —
 * DOM-free by design (HTML parsing runs once in crawlPage), so the engine works
 * over any crawl source that can produce a CrawledPageResult.
 *
 * Cross-page checks (duplicates, broken links, orphans, redirect chains)
 * live in multipage.ts and run over D1 after the crawl.
 */
import type { AuditIssueType } from "@/shared/audit-issues";
import type { CrawledPageResult } from "@/server/lib/audit/types";
export interface DetectedIssue {
    issueType: AuditIssueType;
    pageId: string | null;
    pageUrl: string;
    details?: Record<string, unknown>;
    /**
     * Distinguishes multiple issues of the same type on the same page
     * (e.g. one broken-internal-link issue per target). Part of the
     * deterministic row id, so step retries don't duplicate issues.
     */
    dedupeKey?: string;
}
export declare function runPageReporters(page: CrawledPageResult): DetectedIssue[];
