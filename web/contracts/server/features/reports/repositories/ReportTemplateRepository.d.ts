import type { ReportTemplate } from "@/types/schemas/report-templates";
declare function listTemplates(projectId: string): Promise<ReportTemplate[]>;
declare function getTemplate(projectId: string, templateId: string): Promise<ReportTemplate | null>;
declare function insertTemplate(params: {
    id: string;
    projectId: string;
    name: string;
    description: string;
    instructions: string;
    createdBy: string;
    createdByUserId: string;
}): Promise<void>;
declare function updateTemplate(params: {
    templateId: string;
    projectId: string;
    name: string;
    description: string;
    instructions: string;
}): Promise<void>;
/** True when a row was deleted; false when the id is not in this project. */
declare function deleteTemplate(projectId: string, templateId: string): Promise<boolean>;
export declare const ReportTemplateRepository: {
    readonly listTemplates: typeof listTemplates;
    readonly getTemplate: typeof getTemplate;
    readonly insertTemplate: typeof insertTemplate;
    readonly updateTemplate: typeof updateTemplate;
    readonly deleteTemplate: typeof deleteTemplate;
};
export {};
