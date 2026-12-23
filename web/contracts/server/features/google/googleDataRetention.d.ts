/**
 * Daily cron body: drops Google grants no project uses any more, as the
 * privacy policy promises. Cached Google reports expire on their own: the
 * bucket's `dataforseo-cache/` lifecycle rule deletes them after 7 days.
 */
export declare function purgeUnusedGoogleData(now?: Date): Promise<{
    googleGrants: number;
}>;
