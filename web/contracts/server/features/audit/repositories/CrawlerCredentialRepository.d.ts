/**
 * Looks across every project in the organization, so a store audited from a
 * second project still finds the signature saved on the first. The host match
 * is exact, because Shopify scopes a signature to one domain. Returns every
 * match, the audited project's own row first, so the caller can skip an
 * expired row in favour of a live one on another project.
 */
declare function findForOrganizationAndHost(organizationId: string, projectId: string, host: string): Promise<{
    id: string;
    projectId: string;
    host: string;
    provider: "shopify";
    signatureInput: string;
    signature: string;
    expiresAt: string | null;
    createdByUserId: string | null;
    createdAt: string;
}[]>;
declare function listForOrganization(organizationId: string): Promise<{
    id: string;
    projectId: string;
    host: string;
    provider: "shopify";
    signatureInput: string;
    signature: string;
    expiresAt: string | null;
    createdByUserId: string | null;
    createdAt: string;
}[]>;
declare function upsert(input: {
    id: string;
    projectId: string;
    host: string;
    provider: "shopify";
    signatureInput: string;
    signature: string;
    expiresAt: string | null;
    createdByUserId: string | null;
}): Promise<void>;
declare function remove(organizationId: string, id: string): Promise<void>;
export declare const CrawlerCredentialRepository: {
    readonly findForOrganizationAndHost: typeof findForOrganizationAndHost;
    readonly listForOrganization: typeof listForOrganization;
    readonly upsert: typeof upsert;
    readonly remove: typeof remove;
};
export {};
