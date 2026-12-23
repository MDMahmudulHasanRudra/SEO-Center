import type { CrawledPageResult } from "@/server/lib/audit/types";
import type { RenderedPage } from "@/server/lib/audit/rendered-page";
import type { CrawlThrottle } from "@/server/lib/audit/crawl-throttle";
import { type CrawlerAccess } from "@/shared/crawler-access";
/** Null leaves this URL deferred when the shared cooldown stops its fetch. */
export declare function crawlPage(url: string, crawlDepth: number | null, inSitemap: boolean, throttle: CrawlThrottle, options?: {
    /** Correlate hosted page fetch diagnostics with the persisted audit. */
    hostedAuditId?: string;
    /** Crawler-access headers for the audited host, when the org has one. */
    access?: CrawlerAccess | null;
    render?: (url: string) => Promise<RenderedPage>;
    /**
     * Shopify's edge throttles Cloudflare Workers before the store sees the
     * request, and waiting rarely helps. A rendered audit of a Shopify store
     * reads a throttled page through the renderer instead of backing off.
     */
    renderThrottled?: boolean;
}): Promise<CrawledPageResult | null>;
