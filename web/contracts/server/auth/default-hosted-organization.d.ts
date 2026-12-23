type HostedOrganizationCreateInput = {
    name: string;
    slug: string;
    userId: string;
};
type HostedOrganizationCreator = (input: HostedOrganizationCreateInput) => Promise<{
    id: string;
}>;
type ActiveHostedOrganization = {
    organizationId: string;
    role: string;
};
export declare function resolveActiveHostedOrganization(userId: string, createOrganization: HostedOrganizationCreator): Promise<ActiveHostedOrganization>;
export declare function resolveSignInHostedOrganization(userId: string, createOrganization: HostedOrganizationCreator): Promise<ActiveHostedOrganization | null>;
export {};
