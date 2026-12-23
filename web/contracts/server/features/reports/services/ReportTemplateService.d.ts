import { type ReportTemplate } from "@/types/schemas/report-templates";
/** This project's templates, and the room left under the cap. */
declare function listReportTemplates(projectId: string): Promise<{
    templates: ReportTemplate[];
    remaining: number;
}>;
declare function getReportTemplate(projectId: string, templateId: string): Promise<ReportTemplate>;
type SaveParams = {
    projectId: string;
    templateId?: string;
    name: string;
    description: string;
    instructions: string;
    /** Client label, stamped by the server. Never taken from the model. */
    createdBy: string;
    /** From the authenticated context, and nowhere else. */
    createdByUserId: string;
};
/**
 * Create-or-update in one call. Everything is validated before anything is
 * written, so a rejected save leaves the stored template untouched.
 */
declare function saveReportTemplate(params: SaveParams): Promise<{
    templateId: string;
    name: string;
    created: boolean;
}>;
declare function deleteReportTemplate(projectId: string, templateId: string): Promise<void>;
export declare const ReportTemplateService: {
    readonly listReportTemplates: typeof listReportTemplates;
    readonly getReportTemplate: typeof getReportTemplate;
    readonly saveReportTemplate: typeof saveReportTemplate;
    readonly deleteReportTemplate: typeof deleteReportTemplate;
};
export {};
