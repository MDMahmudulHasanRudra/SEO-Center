/** Every project id in the organization. Archived ones count: a pick survives
 *  archiving, and saving an edit keeps it. */
declare function listOrganizationProjectIds(organizationId: string): Promise<string[]>;
/** Set a member's role and the projects picked for them, together. */
declare function setMemberAccess(memberId: string, role: string, projectIds: string[]): Promise<void>;
/** Set a pending invitation's role and the projects it grants, together. */
declare function setInvitationAccess(invitationId: string, role: string, projectIds: string[]): Promise<void>;
/** Give a new member the projects their accepted invitation granted. */
declare function grantInvitationProjects(invitationId: string, memberId: string): Promise<void>;
/** Every member's and invitation's picked projects in the org, by their id. */
declare function listOrganizationPicks(organizationId: string): Promise<{
    memberPicks: {
        id: string;
        projectId: string;
    }[];
    invitationPicks: {
        id: string;
        projectId: string;
    }[];
}>;
declare function getMemberInOrganization(memberId: string, organizationId: string): Promise<{
    userId: string;
    role: string;
}>;
export declare const TeamAccessRepository: {
    readonly listOrganizationProjectIds: typeof listOrganizationProjectIds;
    readonly setMemberAccess: typeof setMemberAccess;
    readonly setInvitationAccess: typeof setInvitationAccess;
    readonly grantInvitationProjects: typeof grantInvitationProjects;
    readonly listOrganizationPicks: typeof listOrganizationPicks;
    readonly getMemberInOrganization: typeof getMemberInOrganization;
};
export {};
