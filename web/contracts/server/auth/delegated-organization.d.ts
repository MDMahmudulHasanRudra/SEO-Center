export declare const SHARED_WORKSPACE_ORGANIZATION_ID = "shared-workspace";
export declare function ensureSharedWorkspaceOrganization(): Promise<string>;
export declare function ensureDelegatedOrganizationForUser(userId: string, email: string): Promise<string>;
