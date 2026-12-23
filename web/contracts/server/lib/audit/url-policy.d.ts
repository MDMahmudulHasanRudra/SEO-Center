import type { CrawlerAccess } from "@/shared/crawler-access";
/**
 * Shopify storefronts, custom domains included, resolve into Shopify's
 * 23.227.38.0/24. This identifies a store even when its edge answers with a
 * bare 429 that carries no `powered-by` header.
 */
export declare function isShopifyHost(hostname: string): Promise<boolean>;
/**
 * Synchronous SSRF check for URLs discovered mid-crawl (links, redirect
 * targets, sitemap entries). Blocks non-http(s) schemes, private/loopback IP
 * literals, and internal hostnames. DNS resolution is only performed for the
 * start URL (see normalizeAndValidateStartUrl); per-link DoH lookups would be
 * prohibitively slow.
 */
export declare function isCrawlableUrl(url: string): boolean;
export declare function normalizeAndValidateStartUrl(input: string, { requirePublicDns }?: {
    requirePublicDns?: boolean;
}): Promise<string>;
/**
 * Follow redirects on the audit's start URL so the audit anchors to the
 * site's real origin. Without this, auditing a domain that 301s elsewhere
 * (…net -> …com, apex -> www) dead-ends after one page: the redirect target
 * is a different origin, so the same-origin crawl policy can't follow it.
 *
 * Every hop re-runs the full start-URL validation (SSRF, blocked hosts), so
 * a redirect can't smuggle the audit somewhere the user couldn't have
 * pointed it directly. Probe failures (timeouts, HEAD rejected) fall back
 * to the last validated URL — the crawl records the real fetch result.
 *
 * Also reports the final response's `powered-by` header, which is how a
 * Shopify storefront identifies itself.
 */
export declare function resolveStartUrlRedirects(startUrl: string, access?: CrawlerAccess | null, pathPrefix?: string): Promise<{
    url: string;
    poweredBy: string | null;
}>;
