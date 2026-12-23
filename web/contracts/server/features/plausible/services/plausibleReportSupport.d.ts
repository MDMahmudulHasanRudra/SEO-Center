import type { ReportRow } from "@/server/features/analytics/keyProviderReports";
import type { PlausibleRow } from "@/server/lib/plausibleClient";
export declare const ORGANIC_DEFINITION = "Plausible's Organic Search channel: visits from a search engine with no paid click ID or paid UTM medium. It is Plausible's own grouping, so counts won't match Google Analytics exactly.";
export declare const CONVERSIONS_DEFINITION = "Plausible's goals: the custom events and page visits set up as goals for the site. Conversion rate is the share of visitors who completed each goal.";
export declare const ORGANIC_FILTER: (string | string[])[];
export declare const VISIT_METRICS: readonly ["visitors", "visits", "pageviews", "bounce_rate", "visit_duration"];
export declare function metricName(metric: string): string;
/** A Plausible row with OpenSEO's dimension and metric names. */
export declare function reportRow(row: PlausibleRow, dimensions: Record<string, string>, metrics: readonly string[]): ReportRow;
export declare function mapPlausibleError(error: unknown): never;
export declare function unsupported(message: string): never;
