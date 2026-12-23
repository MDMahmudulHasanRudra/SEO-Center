import type { CrawlerAccess } from "@/shared/crawler-access";
export interface RobotsResult {
    isAllowed: (url: string) => boolean;
    sitemapUrls: string[];
}
/**
 * Deterministic: same text in, same result out. Null = robots.txt allows
 * everything. The audit's own subfolder scope and excluded paths are folded
 * into `isAllowed`, so every place that respects robots.txt also enforces them.
 */
export declare function parseRobotsTxt(origin: string, text: string | null, excludePaths?: readonly string[], pathPrefix?: string): RobotsResult;
/**
 * Discover all page URLs from robots.txt + sitemaps for an origin.
 * Also tries the default /sitemap.xml if not listed in robots.txt (and
 * `${pathPrefix}/sitemap.xml` when scoped to a subfolder).
 */
export declare function discoverUrls(origin: string, maxPages?: number, access?: CrawlerAccess | null, pathPrefix?: string): Promise<{
    urls: string[];
    robotsText: string | null;
}>;
