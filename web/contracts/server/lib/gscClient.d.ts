import { type GscPlatformProperty, type GscSearchScope } from "@/shared/gsc";
export { GscApiError, GscTokenError } from "./gscErrors";
/** A GSC REST call returned a non-2xx status. `status` drives user-facing messaging. */
export type GscSite = {
    siteUrl: string;
    permissionLevel: string;
    platformProperty?: GscPlatformProperty;
};
export type GscSearchAnalyticsRow = {
    keys?: string[];
    clicks: number;
    impressions: number;
    ctr: number;
    /** Omitted by Google for `discover`, `googleNews`, and `scope: "generativeAi"`. */
    position?: number;
};
export type GscDimensionFilter = {
    dimension: string;
    operator: string;
    expression: string;
};
export type GscSearchAnalyticsRequest = {
    startDate: string;
    endDate: string;
    dimensions?: string[];
    dimensionFilterGroups?: Array<{
        groupType: "and" | "or";
        filters: GscDimensionFilter[];
    }>;
    rowLimit?: number;
    startRow?: number;
    type?: string;
    scope?: GscSearchScope;
    dataState?: string;
    aggregationType?: string;
};
/** Subset of the URL Inspection API `inspectionResult` we surface. The wire
 *  shape is richer; extra fields are ignored. */
export type UrlInspectionResult = {
    indexStatusResult?: {
        verdict?: string;
        coverageState?: string;
        robotsTxtState?: string;
        indexingState?: string;
        lastCrawlTime?: string;
        pageFetchState?: string;
        googleCanonical?: string;
        userCanonical?: string;
        crawledAs?: string;
        sitemap?: string[];
        referringUrls?: string[];
    };
    mobileUsabilityResult?: {
        verdict?: string;
    };
    richResultsResult?: {
        verdict?: string;
    };
    inspectionResultLink?: string;
};
/** Free Google Search Console client. Unlike the DataForSEO client it does NOT
 *  meter credits — GSC is first-party data with no per-call cost. Access tokens
 *  come from (and are auto-refreshed against) the connector's stored
 *  google-search-console grant. */
export declare function createGscClient(opts: {
    userId: string;
    gscAccountId?: string;
}): {
    getUserInfoEmail(): Promise<string | null>;
    /** Webmasters API `sites.list` — the verified properties on the grant. */
    listSites(): Promise<GscSite[]>;
    /** Webmasters API `searchAnalytics.query`. siteUrl is used verbatim. */
    querySearchAnalytics(siteUrl: string, body: GscSearchAnalyticsRequest): Promise<GscSearchAnalyticsRow[]>;
    /** URL Inspection API `urlInspection.index.inspect`. This lives on a
     *  different host than the Webmasters v3 base, so the full URL is passed to
     *  the request helper. Same `webmasters.readonly` scope. */
    inspectUrl(siteUrl: string, inspectionUrl: string, languageCode?: string): Promise<UrlInspectionResult | null>;
};
