import { WeeklyReportSendStatus } from "@/shared/weekly-report";
/** Verified users with product updates on who used the app since
 *  `activeSince`, in an organization with a Search Console connection and not
 *  yet handled this week. Walks `user.id` with a keyset cursor and `EXISTS`
 *  so large batches never materialize `member × gsc_connections` before LIMIT.
 *  Whether the project the report is about has GSC, and whether they may open
 *  it, is checked per user. */
declare function listCandidates(input: {
    weekStart: string;
    activeSince: Date;
    afterUserId?: string;
    limit: number;
}): Promise<{
    id: string;
    email: string;
    lastProjectId: string | null;
    lastActiveOrganizationId: string | null;
}[]>;
/** Takes this user's week. False when another worker already has it. */
declare function claim(userId: string, weekStart: string): Promise<boolean>;
declare function finish(input: {
    userId: string;
    weekStart: string;
    projectId: string | null;
    status: Exclude<WeeklyReportSendStatus, WeeklyReportSendStatus.Sending>;
}): Promise<void>;
/** The organization's live projects with a working Search Console
 *  connection, the most recently connected first. */
declare function listConnectedProjects(organizationId: string): Promise<{
    id: string;
}[]>;
declare function setLastProjectId(userId: string, projectId: string): Promise<void>;
declare function hasProductUpdatesOptIn(userId: string): Promise<boolean>;
export declare const WeeklyReportRepository: {
    listCandidates: typeof listCandidates;
    claim: typeof claim;
    finish: typeof finish;
    listConnectedProjects: typeof listConnectedProjects;
    setLastProjectId: typeof setLastProjectId;
    hasProductUpdatesOptIn: typeof hasProductUpdatesOptIn;
};
export {};
