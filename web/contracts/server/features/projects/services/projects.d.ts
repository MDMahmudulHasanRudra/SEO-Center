import type { ArchiveProjectInput, CreateProjectInput, ArchivedProjectInput, SetProjectWebsiteInput, UpdateProjectInput } from "@/types/schemas/projects";
/** Who is asking for a project: the caller's organization, user and role. */
type ProjectAccess = {
    organizationId: string;
    userId: string;
    role: string;
};
export declare function isLimitedToPickedProjects(role: string): Promise<boolean>;
/** The canonical project-access check: the live project, if this caller may
 *  open it, else null. */
export declare function getAccessibleProject(access: ProjectAccess, projectId: string): Promise<{
    id: string;
    organizationId: string;
    name: string;
    brandName: string | null;
    domain: string | null;
    locationCode: number;
    languageCode: string;
    createdAt: string;
    archivedAt: string | null;
    aiResearchKeywords: string | null;
    indexnowKey: string | null;
    analyticsProvider: import("@/shared/analytics").AnalyticsProvider | null;
}>;
export declare function listProjects(access: ProjectAccess): Promise<{
    id: string;
    name: string;
    brandName: string | null;
    domain: string | null;
    locationCode: number;
    languageCode: string;
    createdAt: string;
}[]>;
export declare function listProjectsEnsuringOne(access: ProjectAccess): Promise<{
    id: string;
    name: string;
    brandName: string | null;
    domain: string | null;
    locationCode: number;
    languageCode: string;
    createdAt: string;
}[]>;
export declare function createProject(organizationId: string, input: CreateProjectInput): Promise<{
    id: string;
    name: string;
    brandName: string | null;
    domain: string | null;
    locationCode: number;
    languageCode: string;
    createdAt: string;
}>;
export declare function updateProject(organizationId: string, input: UpdateProjectInput): Promise<{
    id: string;
    name: string;
    brandName: string | null;
    domain: string | null;
    locationCode: number;
    languageCode: string;
    createdAt: string;
}>;
export declare function archiveProject(organizationId: string, input: ArchiveProjectInput): Promise<{
    success: boolean;
}>;
export declare function listArchivedProjects(organizationId: string): Promise<{
    id: string;
    name: string;
    brandName: string | null;
    domain: string | null;
    locationCode: number;
    languageCode: string;
    createdAt: string;
}[]>;
export declare function restoreProject(organizationId: string, input: ArchivedProjectInput): Promise<{
    success: boolean;
}>;
export declare function getProjectForOrganization(organizationId: string, projectId: string): Promise<{
    id: string;
    name: string;
    brandName: string | null;
    domain: string | null;
    locationCode: number;
    languageCode: string;
    createdAt: string;
}>;
/** The organization a live project belongs to, without scoping to one. Only
 *  for picking which of the caller's organizations to open; access to the
 *  project itself is still checked against that organization. */
export declare function getProjectOrganizationId(projectId: string): Promise<string>;
export declare function setProjectWebsite(organizationId: string, input: SetProjectWebsiteInput): Promise<{
    id: string;
    name: string;
    brandName: string | null;
    domain: string | null;
    locationCode: number;
    languageCode: string;
    createdAt: string;
}>;
export {};
