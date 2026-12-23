/**
 * URL normalization and utility functions for the site audit crawler.
 */
/**
 * Normalize a URL for deduplication:
 * - Resolve relative URLs against a base
 * - Strip fragments (#...)
 * - Sort query parameters
 * - Lowercase the hostname
 * - Drop click and campaign tracking params (see TRACKING_PARAMS), unless
 *   `keepTrackingParams` is set
 * - Preserve trailing slashes. A trailing slash is the canonical form on most
 *   CMS platforms (WordPress etc.), which 301-redirect the non-slash version to
 *   it. Stripping it here would rewrite the canonical URL into its own redirect
 *   source, so the crawler would follow /path -> /path/ and strip back to /path
 *   forever — a 508 loop. Keeping /path and /path/ distinct lets the redirect
 *   resolve normally.
 */
export declare function normalizeUrl(url: string, base?: string, { keepTrackingParams }?: {
    keepTrackingParams?: boolean | undefined;
}): string | null;
/**
 * A canonical key for URL equality checks that should survive the common
 * redirect patterns a site uses to reach its canonical form:
 *   - trailing-slash redirects   (/services -> /services/)
 *   - www <-> non-www            (www.example.com -> example.com)
 *   - http -> https upgrades
 *
 * Forces https, drops a leading "www.", lowercases the hostname, sorts query
 * params, and strips the fragment. Trailing slashes are intentionally left
 * intact so two genuinely different paths never collapse together; this key is
 * only for "is this effectively the same page as the start URL" comparisons
 * (e.g. picking the homepage for the Lighthouse sample), not for crawl dedup.
 */
export declare function canonicalUrlKey(url: string): string;
/**
 * Check if a URL belongs to the same crawl boundary as the crawl target.
 *
 * Rules:
 * - Hostname must match exactly.
 * - Same protocol/port is always allowed.
 * - http -> https upgrade on default ports is allowed.
 */
export declare function isSameOrigin(url: string, origin: string): boolean;
/**
 * Detect a URL template pattern by replacing path segments that look like
 * dynamic values (IDs, slugs, dates) with `:param`.
 *
 * Examples:
 *   /blog/my-great-post      → /blog/:slug
 *   /products/12345           → /products/:id
 *   /users/john-doe/settings  → /users/:slug/settings
 */
export declare function detectUrlTemplate(pathname: string): string;
/**
 * Extract the origin (protocol + hostname + port) from a URL string.
 */
export declare function getOrigin(url: string): string;
/**
 * Whether a same-origin URL is worth a page fetch. Links to images, fonts,
 * scripts and other files pass the SSRF check but are not pages: Shopify
 * themes link every gallery photo on the storefront origin, and one store's
 * audit spent 1,986 of its 2,608 fetches on them. Unknown extensions pass.
 * The trade: a broken link to such a file is no longer reported.
 *
 * Cloudflare's reserved `/cdn-cgi/` paths are skipped too. Its email
 * obfuscation rewrites every mailto link to `/cdn-cgi/l/email-protection`,
 * which answers crawlers with a 404, so a site with an email in its footer
 * got one false broken link per page.
 */
export declare function isAuditablePageUrl(url: string, sitePlatform?: "shopify"): boolean;
