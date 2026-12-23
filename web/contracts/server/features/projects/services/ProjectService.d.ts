import { archiveProject, createProject, getAccessibleProject, getProjectForOrganization, getProjectOrganizationId, isLimitedToPickedProjects, listArchivedProjects, listProjects, listProjectsEnsuringOne, restoreProject, setProjectWebsite, updateProject } from "@/server/features/projects/services/projects";
import { deleteArchivedProject } from "@/server/features/projects/services/deleteProject";
export declare const ProjectService: {
    readonly listProjects: typeof listProjects;
    readonly listProjectsEnsuringOne: typeof listProjectsEnsuringOne;
    readonly createProject: typeof createProject;
    readonly updateProject: typeof updateProject;
    readonly setProjectWebsite: typeof setProjectWebsite;
    readonly archiveProject: typeof archiveProject;
    readonly restoreProject: typeof restoreProject;
    readonly deleteArchivedProject: typeof deleteArchivedProject;
    readonly listArchivedProjects: typeof listArchivedProjects;
    readonly getProjectForOrganization: typeof getProjectForOrganization;
    readonly getAccessibleProject: typeof getAccessibleProject;
    readonly getProjectOrganizationId: typeof getProjectOrganizationId;
    readonly isLimitedToPickedProjects: typeof isLimitedToPickedProjects;
};
