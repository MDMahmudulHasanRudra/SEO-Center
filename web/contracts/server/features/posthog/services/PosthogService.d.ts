import { type AnalyticsKeyConnection } from "@/server/features/analytics/repositories/AnalyticsKeyConnectionRepository";
import { type PosthogProject } from "@/server/lib/posthogClient";
import { type AnalyticsSetupProblem } from "@/shared/analytics";
/** The key is null behind an Every App gateway, which holds its own. */
type Credentials = {
    host: string;
    apiKey: string | null;
};
/** A client for the project's saved connection, its key decrypted in memory. */
declare function clientFor(connection: AnalyticsKeyConnection): Promise<{
    listProjects(): Promise<PosthogProject[]>;
    getProject(projectId: string): Promise<{
        id: number;
        name: string;
        timezone: string;
    }>;
    query(projectId: string, hogql: string): Promise<import("@/server/lib/posthogClient").PosthogQueryRow[]>;
}>;
type ProjectListResult = {
    ok: true;
    host: string;
    projects: PosthogProject[];
} | {
    ok: false;
    problem: AnalyticsSetupProblem;
};
/** The PostHog projects an entered address and key can read. Nothing is saved. */
declare function listProjects(credentials: Credentials): Promise<ProjectListResult>;
type ConnectResult = {
    ok: true;
    connection: AnalyticsKeyConnection;
} | {
    ok: false;
    problem: AnalyticsSetupProblem;
};
declare function connect(input: Credentials & {
    projectId: string;
    organizationId: string;
    userId: string;
    posthogProjectId: string;
}): Promise<ConnectResult>;
declare function disconnect(projectId: string): Promise<void>;
/** The project's saved PostHog connection, if any. */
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
export declare const PosthogService: {
    getConnection: typeof getConnection;
    clientFor: typeof clientFor;
    listProjects: typeof listProjects;
    connect: typeof connect;
    disconnect: typeof disconnect;
};
export {};
