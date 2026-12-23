/**
 * Pure cross-page checks (no database access): duplicate grouping and
 * redirect chain/loop detection. The D1-backed checks (broken links,
 * orphans) live in multipage.ts.
 */
import type { DetectedIssue } from "@/server/lib/audit/issues/page-reporters";
import type { PageFetchClass } from "@/shared/audit-fetch-class";
export interface SlimPage {
    id: string;
    url: string;
    statusCode: number | null;
    fetchClass: PageFetchClass;
    title: string | null;
    metaDescription: string | null;
    contentHash: string | null;
    redirectUrl: string | null;
    wordCount: number;
    isIndexable: boolean;
    canonicalUrl: string | null;
    headerCanonicalUrl: string | null;
}
export declare function findDuplicates(pages: SlimPage[]): DetectedIssue[];
export declare function findRedirectChainsAndLoops(pages: SlimPage[]): DetectedIssue[];
