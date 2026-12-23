import { type ReportRow } from "@/server/features/analytics/keyProviderReports";
import type { PosthogQueryRow } from "@/server/lib/posthogClient";
export declare const ORGANIC_DEFINITION = "PostHog's Organic Search channel: sessions whose $channel_type is 'Organic Search' (a search-engine referrer with no paid click ID or paid UTM medium). It is PostHog's own grouping, so counts won't match Google Analytics exactly.";
export declare const SESSION_METRICS: readonly ["sessions", "visitors", "pageviews", "bounceRate", "avgSessionDuration"];
export declare const SESSION_METRIC_SQL = "count() AS sessions, uniq(distinct_id) AS visitors, sum($pageview_count) AS pageviews, avg($is_bounce) AS bounceRate, avg($session_duration) AS avgSessionDuration";
/** `column` falls inside the inclusive day range, in the project's time zone. */
export declare function inRange(column: string, range: {
    startDate: string;
    endDate: string;
}, timeZone: string): string;
export declare function normalizeRow(row: PosthogQueryRow, dimensions: readonly string[], metrics: readonly string[]): ReportRow;
export declare function mapPosthogError(error: unknown): never;
