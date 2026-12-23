import { type Ga4Connection } from "@/server/features/ga4/repositories/Ga4ConnectionRepository";
declare function getConnection(projectId: string): Promise<Ga4Connection | null>;
declare function userHasGrant(userId: string): Promise<boolean>;
declare function listPropertiesForUserWithGrantStatus(userId: string): Promise<{
    accounts: {
        accountId: string;
        email: string | null;
        requiresReconnect: boolean;
        propertiesUnavailable: boolean;
        properties: {
            propertyId: string;
            displayName: string;
            accountDisplayName: string;
        }[];
    }[];
}>;
declare function setProperty(input: {
    projectId: string;
    organizationId: string;
    propertyId: string;
    accountId: string;
    userId: string;
}): Promise<Ga4Connection>;
declare function disconnect(input: {
    projectId: string;
}): Promise<void>;
export declare const Ga4Service: {
    getConnection: typeof getConnection;
    userHasGrant: typeof userHasGrant;
    listPropertiesForUserWithGrantStatus: typeof listPropertiesForUserWithGrantStatus;
    setProperty: typeof setProperty;
    disconnect: typeof disconnect;
};
export {};
