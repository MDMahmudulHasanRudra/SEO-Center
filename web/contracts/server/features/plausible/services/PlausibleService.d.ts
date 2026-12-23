import { type AnalyticsKeyConnection } from "@/server/features/analytics/repositories/AnalyticsKeyConnectionRepository";
import { type AnalyticsSetupProblem } from "@/shared/analytics";
/** The key is null behind an Every App gateway, which holds its own. */
type Credentials = {
    host: string;
    apiKey: string | null;
};
/** A client for the project's saved connection, its key decrypted in memory. */
declare function clientFor(connection: AnalyticsKeyConnection): Promise<{
    query(siteId: string, query: Omit<{
        metrics: readonly string[];
        dateRange: {
            startDate: string;
            endDate: string;
        };
        dimensions?: readonly string[];
        filters?: readonly unknown[];
        orderBy?: readonly [string, "asc" | "desc"][];
        pagination?: {
            limit: number;
            offset: number;
        };
    }, "pagination">): Promise<import("@/server/lib/plausibleClient").PlausibleRow[]>;
    queryPage(siteId: string, query: {
        metrics: readonly string[];
        dateRange: {
            startDate: string;
            endDate: string;
        };
        dimensions?: readonly string[];
        filters?: readonly unknown[];
        orderBy?: readonly [string, "asc" | "desc"][];
        pagination?: {
            limit: number;
            offset: number;
        };
    } & {
        pagination: {
            limit: number;
            offset: number;
        };
    }): Promise<{
        rows: import("@/server/lib/plausibleClient").PlausibleRow[];
        totalRows: number;
    }>;
}>;
type ConnectResult = {
    ok: true;
    connection: AnalyticsKeyConnection;
} | {
    ok: false;
    problem: AnalyticsSetupProblem;
};
/**
 * Saves the project's Plausible site. Plausible's Stats API names a site by
 * its domain and doesn't list sites on Community Edition, so the member types
 * the domain; the time zone is the site's in Plausible, which the member
 * confirms, since the Stats API doesn't return it.
 */
declare function connect(input: Credentials & {
    projectId: string;
    organizationId: string;
    userId: string;
    siteDomain: string;
    timeZone: string;
}): Promise<ConnectResult>;
declare function disconnect(projectId: string): Promise<void>;
/** The project's saved Plausible connection, if any. */
declare function getConnection(projectId: string): Promise<{
    apiKeyHint: string | null;
    connectedByUserId: string;
    createdAt: string;
    encryptedApiKey: string | null;
    host: string;
    id: string;
    organizationId: string;
    projectId: string;
    provider: import("@/shared/analytics").ApiKeyAnalyticsProvider;
    siteId: string;
    siteName: string;
    timeZone: string;
    updatedAt: string;
} | null>;
export declare const PlausibleService: {
    getConnection: typeof getConnection;
    clientFor: typeof clientFor;
    connect: typeof connect;
    disconnect: typeof disconnect;
};
export {};
