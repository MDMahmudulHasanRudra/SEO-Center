import { type AnalyticsKeyConnection } from "@/server/features/analytics/repositories/AnalyticsKeyConnectionRepository";
import { type UmamiWebsite } from "@/server/lib/umamiClient";
import { type AnalyticsSetupProblem } from "@/shared/analytics";
/** The key is null behind an Every App gateway, which holds its own. */
type Credentials = {
    host: string;
    apiKey: string | null;
};
/** A client for the project's saved connection, its key decrypted in memory. */
declare function clientFor(connection: AnalyticsKeyConnection): Promise<{
    listWebsites(): Promise<UmamiWebsite[]>;
    getWebsite(websiteId: string): Promise<UmamiWebsite>;
    metrics(websiteId: string, options: {
        type: string;
        range: import("@/server/lib/umamiClient").UmamiRange;
        limit: number;
        filters?: Record<string, string>;
    }): Promise<import("@/server/lib/umamiClient").UmamiMetricRow[]>;
    dailyPageviews(websiteId: string, options: {
        range: import("@/server/lib/umamiClient").UmamiRange;
        filters?: Record<string, string>;
    }): Promise<{
        pageviews: {
            x: string;
            y: number;
        }[];
        sessions: {
            x: string;
            y: number;
        }[];
    }>;
}>;
type WebsiteListResult = {
    ok: true;
    host: string;
    websites: UmamiWebsite[];
} | {
    ok: false;
    problem: AnalyticsSetupProblem;
};
/** The Umami websites an entered address and key can view. Nothing is saved. */
declare function listWebsites(credentials: Credentials): Promise<WebsiteListResult>;
type ConnectResult = {
    ok: true;
    connection: AnalyticsKeyConnection;
} | {
    ok: false;
    problem: AnalyticsSetupProblem;
};
/**
 * Saves the project's Umami website. Umami keeps no time zone for a website
 * and its own dashboard reads days in the viewer's, so the time zone is the
 * browser's of whoever connects.
 */
declare function connect(input: Credentials & {
    projectId: string;
    organizationId: string;
    userId: string;
    websiteId: string;
    timeZone: string;
}): Promise<ConnectResult>;
declare function disconnect(projectId: string): Promise<void>;
/** The project's saved Umami connection, if any. */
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
export declare const UmamiService: {
    getConnection: typeof getConnection;
    clientFor: typeof clientFor;
    listWebsites: typeof listWebsites;
    connect: typeof connect;
    disconnect: typeof disconnect;
};
export {};
