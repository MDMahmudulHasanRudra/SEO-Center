import { type GscSite, type UrlInspectionResult } from "@/server/lib/gscClient";
export { GscNotConnectedError } from "@/server/lib/gscErrors";
import { type GscPerformanceInput } from "@/server/features/gsc/searchAnalytics";
import { type GscConnection } from "@/server/features/gsc/repositories/GscConnectionRepository";
import type { GscSearchAnalyticsRequest, GscSearchAnalyticsRow } from "@/server/lib/gscClient";
type GscPerformanceResult = {
    siteUrl: string;
    connectedBy: string | null;
    request: GscSearchAnalyticsRequest;
    rows: GscSearchAnalyticsRow[];
};
type GscSiteListResult = {
    accounts: Array<{
        accountId: string;
        email: string | null;
        requiresReconnect: boolean;
        propertiesUnavailable: boolean;
        apiDisabled: boolean;
        sites: GscSite[];
    }>;
};
/** Thrown when a project has no connected GSC property. */
declare function getConnection(projectId: string): Promise<GscConnection | null>;
/** Whether this user has linked a google-search-console grant (regardless of
 *  whether they've picked a property yet). Drives the connect-vs-pick UI. */
declare function userHasGrant(userId: string): Promise<boolean>;
/** Expected ways a stored grant fails to reach Search Console: no token could be
 *  minted (refresh token revoked or expired), or Google rejected the call
 *  (401/403). These surface a reconnect prompt without fault logging. */
export declare function isExpectedGrantFailure(error: unknown): boolean;
declare function listSitesForUserWithGrantStatus(userId: string): Promise<GscSiteListResult>;
/** Map a verified property to a project. Rejects unverified properties and
 *  properties not present on the connector's grant. */
declare function setSite(input: {
    projectId: string;
    organizationId: string;
    siteUrl: string;
    accountId: string;
    userId: string;
}): Promise<GscConnection>;
declare function disconnect(input: {
    projectId: string;
}): Promise<void>;
/** Fetch a project's weekly report data on one Search Console client so the
 *  access token is minted once and sites with zero impressions (or a broken
 *  grant) exit after the single 14-day date call instead of firing 6 calls. */
declare function getWeeklyPerformance(input: {
    projectId: string;
    range: {
        startDate: string;
        endDate: string;
    };
    previousRange: {
        startDate: string;
        endDate: string;
    };
    comparisonRowLimit: number;
}): Promise<{
    siteUrl: string;
    platform: string | null;
    platformHandle: string | null;
    days: GscSearchAnalyticsRow[];
    previousDays: GscSearchAnalyticsRow[];
    queries: GscSearchAnalyticsRow[];
    previousQueries: GscSearchAnalyticsRow[];
    pages: GscSearchAnalyticsRow[];
    previousPages: GscSearchAnalyticsRow[];
} | null>;
/** Pass-through of GSC `searchAnalytics.query` for a project's connected property. */
declare function getPerformance(input: GscPerformanceInput): Promise<GscPerformanceResult>;
type GscUrlInspection = {
    url: string;
    result: UrlInspectionResult | null;
    error?: string;
};
type GscInspectUrlsResult = {
    siteUrl: string;
    connectedBy: string | null;
    results: GscUrlInspection[];
};
/** Inspect 1–N URLs against a project's connected property. Resolves the
 *  connection once, then inspects up to INSPECT_CONCURRENCY URLs at a time:
 *  Google answers each inspection in ~6 s, so a serial batch of ten held the
 *  request open for a minute and made it the usual casualty whenever its
 *  isolate ran out of memory. Per-URL failures are captured inline so one bad
 *  URL doesn't fail the batch. Token/grant failures propagate so the caller
 *  can prompt a reconnect. */
declare function inspectUrls(input: {
    projectId: string;
    urls: string[];
    languageCode?: string;
}): Promise<GscInspectUrlsResult>;
export declare const GscService: {
    getConnection: typeof getConnection;
    userHasGrant: typeof userHasGrant;
    listSitesForUserWithGrantStatus: typeof listSitesForUserWithGrantStatus;
    setSite: typeof setSite;
    disconnect: typeof disconnect;
    getPerformance: typeof getPerformance;
    getWeeklyPerformance: typeof getWeeklyPerformance;
    inspectUrls: typeof inspectUrls;
};
