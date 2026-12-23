declare function getTokenForProject(projectId: string): Promise<string>;
/** Keeps the first link when two members turn it on at once. */
declare function insertLink(params: {
    projectId: string;
    token: string;
    userId: string;
}): Promise<void>;
declare function deleteLink(projectId: string): Promise<void>;
/**
 * The public read path. The creator's membership is joined in, so a link whose
 * creator has left the organization reads as having no role.
 */
declare function getLinkByToken(token: string): Promise<{
    projectId: string;
    archivedAt: string | null;
    domain: string | null;
    role: string | null;
}>;
export declare const EmbedRepository: {
    getTokenForProject: typeof getTokenForProject;
    insertLink: typeof insertLink;
    deleteLink: typeof deleteLink;
    getLinkByToken: typeof getLinkByToken;
};
export {};
