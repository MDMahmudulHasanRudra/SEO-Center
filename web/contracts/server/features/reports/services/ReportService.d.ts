import { type ReportMetadata } from "@/types/schemas/reports";
type SaveReportParams = {
    projectId: string;
    /** The project's organization, for the workspace-wide storage ceiling. */
    organizationId: string;
    reportId?: string;
    title: string;
    summary: string;
    html: string;
    skill?: string;
    /** Validated against the project by the caller, not here. */
    templateId?: string;
    /**
     * This call's client label, stamped by the server and never taken from the
     * model. Stored only when the report is created.
     */
    createdBy: string;
    /** From the authenticated context, and nowhere else. */
    createdByUserId: string;
};
/**
 * Create-or-update in one call. Everything is validated before anything is
 * written, so a rejected save leaves the stored report untouched — there is no
 * version history, and a half-written overwrite is unrecoverable.
 */
declare function saveReport(params: SaveReportParams): Promise<{
    reportId: string;
    title: string;
    created: boolean;
    htmlBytes: number;
    currentFormat: boolean;
    skillsOutdated: boolean;
}>;
/** Metadata only, newest update first. `remaining` is the room left under the cap. */
declare function listReports(params: {
    projectId: string;
    limit: number;
    offset: number;
}): Promise<{
    reports: ReportMetadata[];
    totalCount: number;
    remaining: number;
}>;
declare function getReport(projectId: string, reportId: string): Promise<ReportMetadata>;
/** The only reader of the `html` column, and it reads the metadata with it. */
declare function getReportWithHtml(projectId: string, reportId: string): Promise<{
    report: ReportMetadata;
    html: string;
}>;
declare function deleteReport(projectId: string, reportId: string): Promise<void>;
type ShareParams = {
    source?: "app" | "mcp";
    projectId: string;
    reportId: string;
    /** From the authenticated context — the telemetry identity, nothing else. */
    userId: string;
    organizationId: string;
};
/**
 * Mints the public link, or returns the existing one. Idempotent on purpose:
 * the modal's toggle can be flipped twice by a double click or a retried
 * mutation, and a second mint would silently break the link the user just
 * copied.
 */
declare function shareReport(params: ShareParams): Promise<ReportMetadata>;
/** Revokes the link by nulling the token. A second call is a no-op. */
declare function unshareReport(params: ShareParams): Promise<ReportMetadata>;
export declare const ReportService: {
    readonly saveReport: typeof saveReport;
    readonly listReports: typeof listReports;
    readonly getReport: typeof getReport;
    readonly getReportWithHtml: typeof getReportWithHtml;
    readonly deleteReport: typeof deleteReport;
    readonly shareReport: typeof shareReport;
    readonly unshareReport: typeof unshareReport;
};
export {};
