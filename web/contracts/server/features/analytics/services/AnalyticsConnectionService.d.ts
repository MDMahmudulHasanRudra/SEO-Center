import { type AnalyticsProvider } from "@/shared/analytics";
/**
 * A project can connect several analytics providers and reads one of them:
 * the active one, which the dashboard card and the agent tools use. Each
 * provider keeps its own connection (an OAuth grant for GA4, an API key for
 * the others), read through its adapter.
 */
type ProjectAnalytics = {
    provider: AnalyticsProvider;
    siteName: string;
    timeZone: string;
};
/**
 * The project's active analytics source: the provider chosen for it while it
 * is connected, else the first connected one, so disconnecting the active
 * provider hands over to another instead of leaving the project without one.
 */
declare function getProjectAnalytics(projectId: string): Promise<ProjectAnalytics | null>;
/** Every connected provider, and which one is active. */
declare function listProjectAnalytics(projectId: string): Promise<{
    active: ProjectAnalytics;
    connected: ProjectAnalytics[];
}>;
/** Makes `provider` the project's active analytics source. */
declare function setActiveProvider(projectId: string, provider: AnalyticsProvider): Promise<void>;
export declare const AnalyticsConnectionService: {
    getProjectAnalytics: typeof getProjectAnalytics;
    listProjectAnalytics: typeof listProjectAnalytics;
    setActiveProvider: typeof setActiveProvider;
};
export {};
