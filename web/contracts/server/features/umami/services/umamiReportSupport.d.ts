import { type ReportRow } from "@/server/features/analytics/keyProviderReports";
import type { UmamiMetricRow, UmamiRange } from "@/server/lib/umamiClient";
export declare const ORGANIC_DEFINITION = "Umami's Organic Search channel: visits from a search engine (Google, Bing, DuckDuckGo, Ecosia, Baidu, MSN, Brave Search or Yandex) with no paid click ID or paid UTM medium. It is Umami's own grouping, so counts won't match Google Analytics exactly.";
export declare const SEARCH_REFERRER_DEFINITION = "Umami can't filter by channel, so these count visits that arrived from the search engines of its Organic Search channel, leaving out URLs with a paid click ID. They can differ slightly from the Organic Search totals, and Umami reports no bounce rate or time on site for them.";
export declare const REFERRER_DEFINITION = "Umami counts the visits each referring domain brought, and reports no bounce rate or time on site for them. Direct visits have no referrer and aren't listed.";
export declare const CAMPAIGN_DEFINITION = "Umami counts the visits each UTM campaign brought, and reports no bounce rate or time on site for them. Visits without a campaign aren't listed.";
export declare const CONVERSIONS_DEFINITION = "Umami has no conversion flag, so these are the website's custom events, from every channel. Decide which of them are conversions.";
export declare const SEARCH_REFERRER_FILTERS: {
    referrer: string;
    query: string;
};
export declare const ORGANIC_CHANNEL = "organicSearch";
export declare const ROW_LIMIT: number;
export declare const MAX_HOSTNAMES = 10;
export declare const VISIT_METRICS: readonly ["visits", "visitors", "pageviews", "bounceRate", "avgVisitDuration"];
export declare const COUNT_METRICS: readonly ["visits", "visitors"];
export declare function mapUmamiError(error: unknown): never;
export declare function unsupported(message: string): never;
/** A metric row's visit metrics, with bounce rate and average visit seconds. */
export declare function visitMetrics(row: UmamiMetricRow | undefined): ReportRow;
export declare function countMetrics(row: UmamiMetricRow): {
    visits: number | null;
    visitors: number | null;
};
export declare function umamiRange(range: {
    startDate: string;
    endDate: string;
}, timeZone: string): UmamiRange;
