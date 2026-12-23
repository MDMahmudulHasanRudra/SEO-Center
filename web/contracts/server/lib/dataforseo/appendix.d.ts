import { type DataforseoApiResponse } from "@/server/lib/dataforseo/envelope";
/**
 * The real page behind each google.com/goto URL, keyed by that URL. A URL
 * DataForSEO couldn't resolve is left out. POST /v3/appendix/goto_url_converter
 * is billed per request, whatever the number of URLs.
 */
export declare function resolveGotoUrls(input: {
    gotoUrls: string[];
}): Promise<DataforseoApiResponse<Map<string, string>>>;
/**
 * Account snapshot from the free GET /v3/appendix/user_data. Every field is
 * optional on the wire; `money.statistics.day` / `.minute` group spend by
 * function under `total_<function>` keys, so those stay untyped records.
 */
interface DataforseoUserData {
    login?: string | null;
    timezone?: string | null;
    money?: {
        total?: number | null;
        balance?: number | null;
        statistics?: {
            day?: Record<string, unknown> | null;
            minute?: Record<string, unknown> | null;
            [key: string]: unknown;
        } | null;
        [key: string]: unknown;
    } | null;
    [key: string]: unknown;
}
/**
 * Reads account spend + balance from DataForSEO's free GET
 * /v3/appendix/user_data. This is the standard, non-billable way to inspect
 * cost — unlike the other billing scripts, it does NOT make a live billable
 * call to observe spend, so there is nothing to meter and it is deliberately
 * NOT wired through meterDataforseoCall / client.ts.
 *
 * The result carries `money.total` (lifetime deposited), `money.balance`
 * (remaining), and `money.statistics.day` / `.minute` — spend grouped by
 * function (serp, keywords_data, backlinks, dataforseo_labs, on_page,
 * business_data, …) for the rolling day / minute window.
 */
export declare function fetchUserData(): Promise<DataforseoUserData | undefined>;
export {};
