import type { DetectedIssue } from "@/server/lib/audit/issues/page-reporters";
export declare function insertIssues(auditId: string, issues: DetectedIssue[]): Promise<void>;
