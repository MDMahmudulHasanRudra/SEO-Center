/**
 * Distinct-page counts per issue type for one audit — link-level issues
 * write one row per occurrence, and consumers phrase this as "N pages".
 * Lives beside AuditRepository (same pattern as rank-tracking's
 * snapshotQueries) to keep the main repository under the file-size limit.
 */
export declare function getIssueTypePageCountsForAudit(auditId: string): Promise<{
    issueType: string;
    severity: "critical" | "info" | "warning";
    pages: number;
}[]>;
export declare function getAuditsFinishedSince(since: string): Promise<{
    id: string;
    projectId: string;
    startUrl: string;
    pagesCrawled: number;
    completedAt: string | null;
    userId: string;
    email: string;
}[]>;
export declare function hasFinishedAuditBefore(userId: string, before: string): Promise<boolean>;
