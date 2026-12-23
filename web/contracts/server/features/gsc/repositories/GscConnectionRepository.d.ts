import { gscConnections } from "@/db/schema";
export type GscConnection = typeof gscConnections.$inferSelect;
/** The project's connection, while the member who made it is still in the
 *  organization (see connectorIsMember). */
declare function getByProjectId(projectId: string): Promise<GscConnection | null>;
declare function upsert(input: {
    projectId: string;
    organizationId: string;
    siteUrl: string;
    platform?: string | null;
    platformHandle?: string | null;
    connectedByUserId: string;
    gscAccountId: string;
    connectedAccountEmail: string | null;
}): Promise<GscConnection>;
declare function deleteByProjectId(projectId: string): Promise<void>;
export declare const GscConnectionRepository: {
    getByProjectId: typeof getByProjectId;
    upsert: typeof upsert;
    deleteByProjectId: typeof deleteByProjectId;
};
export {};
