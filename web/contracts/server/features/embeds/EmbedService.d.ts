declare function getLink(projectId: string): Promise<{
    token: string;
}>;
declare function enableLink(projectId: string, userId: string): Promise<{
    token: string;
}>;
/** Deleting the row is the revocation; turning it back on mints a new token. */
declare function disableLink(projectId: string): Promise<{
    token: string;
}>;
/**
 * Who a public request reads as: the member who made the link, in that link's
 * project. Null for every dead end (bad shape, unknown or revoked token,
 * archived project, creator gone from the organization or no longer allowed to
 * manage integrations, embeds off), so the routes answer them all the same way.
 */
declare function resolveToken(token: string): Promise<{
    projectId: string;
    archivedAt: string | null;
    domain: string | null;
    role: string | null;
} | null>;
export declare const EmbedService: {
    getLink: typeof getLink;
    enableLink: typeof enableLink;
    disableLink: typeof disableLink;
    resolveToken: typeof resolveToken;
};
export {};
