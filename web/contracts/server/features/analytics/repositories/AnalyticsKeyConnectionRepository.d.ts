import { analyticsKeyConnections } from "@/db/schema";
import type { ApiKeyAnalyticsProvider } from "@/shared/analytics";
export type AnalyticsKeyConnection = typeof analyticsKeyConnections.$inferSelect;
/** The project's connection to `provider`, while the member who made it is
 *  still in the organization (see connectorIsMember). */
declare function getByProjectId(projectId: string, provider: ApiKeyAnalyticsProvider): Promise<AnalyticsKeyConnection | null>;
declare function upsert(input: {
    projectId: string;
    organizationId: string;
    provider: ApiKeyAnalyticsProvider;
    host: string;
    encryptedApiKey: string | null;
    apiKeyHint: string | null;
    siteId: string;
    siteName: string;
    timeZone: string;
    connectedByUserId: string;
}): Promise<AnalyticsKeyConnection>;
declare function deleteByProjectId(projectId: string, provider: ApiKeyAnalyticsProvider): Promise<void>;
export declare const AnalyticsKeyConnectionRepository: {
    getByProjectId: typeof getByProjectId;
    upsert: typeof upsert;
    deleteByProjectId: typeof deleteByProjectId;
};
export {};
