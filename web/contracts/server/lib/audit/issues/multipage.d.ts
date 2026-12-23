import type { DetectedIssue } from "@/server/lib/audit/issues/page-reporters";
export declare function runMultipageChecks(input: {
    auditId: string;
}): Promise<{
    issues: DetectedIssue[];
    hasUnreadShells: boolean;
}>;
