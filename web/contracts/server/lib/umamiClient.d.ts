import { z } from "zod";
import { type AnalyticsKeyAuth } from "@/server/lib/analyticsKeyRequest";
declare const websiteSchema: z.ZodObject<{
    id: z.ZodString;
    name: z.ZodString;
    domain: z.ZodNullable<z.ZodString>;
}, z.core.$strip>;
declare const metricRowSchema: z.ZodObject<{
    name: z.ZodString;
    pageviews: z.ZodUnion<readonly [z.ZodNumber, z.ZodString]>;
    visitors: z.ZodUnion<readonly [z.ZodNumber, z.ZodString]>;
    visits: z.ZodUnion<readonly [z.ZodNumber, z.ZodString]>;
    bounces: z.ZodUnion<readonly [z.ZodNumber, z.ZodString]>;
    totaltime: z.ZodUnion<readonly [z.ZodNumber, z.ZodString]>;
}, z.core.$strip>;
export type UmamiWebsite = z.infer<typeof websiteSchema>;
export type UmamiMetricRow = z.infer<typeof metricRowSchema>;
/**
 * The origin requests go to: Umami Cloud as is, or a screened self-hosted
 * origin (see screenSelfHostedOrigin).
 */
export declare function normalizeUmamiHost(input: string): Promise<string>;
/** A date range as Umami takes it: epoch milliseconds and the zone to bucket days in. */
export type UmamiRange = {
    startAt: number;
    endAt: number;
    timeZone: string;
};
/**
 * Behind an Every App gateway, the gateway reaches Umami Cloud or the one
 * self-hosted host it names.
 */
export declare function createUmamiClient(input: {
    host: string;
    auth: AnalyticsKeyAuth;
}): {
    /** Websites the key can view, its teams' included. */
    listWebsites(): Promise<UmamiWebsite[]>;
    getWebsite(websiteId: string): Promise<UmamiWebsite>;
    /**
     * Visits, visitors, pageviews, bounces and time on site grouped by `type`
     * (channel, entry, referrer, utmCampaign, event), largest first. `filters`
     * are Umami's own, such as `referrer: "re.<regex>"`.
     */
    metrics(websiteId: string, options: {
        type: string;
        range: UmamiRange;
        limit: number;
        filters?: Record<string, string>;
    }): Promise<UmamiMetricRow[]>;
    /** Pageviews and sessions per day. */
    dailyPageviews(websiteId: string, options: {
        range: UmamiRange;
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
};
export {};
