import { ga4Connections } from "@/db/schema";
export type Ga4Connection = typeof ga4Connections.$inferSelect;
/** The project's connection, while the member who made it is still in the
 *  organization (see connectorIsMember). */
declare function getByProjectId(projectId: string): Promise<Ga4Connection | null>;
declare function upsert(input: {
    projectId: string;
    organizationId: string;
    propertyId: string;
    propertyDisplayName: string;
    propertyTimeZone: string;
    propertyCurrencyCode: string;
    connectedByUserId: string;
    ga4AccountId: string;
    connectedAccountEmail: string | null;
}): Promise<Ga4Connection>;
declare function deleteByProjectId(projectId: string): Promise<void>;
export declare const Ga4ConnectionRepository: {
    getByProjectId: typeof getByProjectId;
    upsert: typeof upsert;
    deleteByProjectId: typeof deleteByProjectId;
};
export {};
