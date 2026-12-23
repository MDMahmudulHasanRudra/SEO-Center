export declare const ENFORCED_CSP = "frame-ancestors 'self'; object-src 'none'; base-uri 'self'";
/**
 * The full policy for OpenSEO Cloud's app documents, sent report-only: the
 * browser blocks nothing and posts what it would have blocked to
 * CSP_REPORT_PATH. It is the enforced policy plus everything a page may load:
 * - scripts: the app's own files, the inline scripts carrying this response's
 *   nonce, Turnstile, and PostHog's lazy bundles. No 'unsafe-inline'.
 *   'report-sample' allows nothing: it puts the first 40 characters of a
 *   refused inline script or eval in the report.
 * - styles: inline is allowed, because React, charts, toasts and the map all
 *   write style attributes and <style> tags.
 * - images: the app's own, plus Google's favicon service (which redirects to
 *   gstatic.com) for the domains in AI visibility.
 * - connections: the app, PostHog and Turnstile.
 * - frames: saved reports (same origin) and the Turnstile challenge.
 */
export declare function reportOnlyCsp(options: {
    nonce: string;
    posthogHost: string | undefined;
}): string;
/**
 * Takes a browser's report of something the report-only policy would have
 * blocked and writes one `[csp-report]` line to the Worker's logs. Anyone can
 * post here, so a report is size capped, counted per IP, and logged only as
 * the few fields below. Violations a browser extension caused are dropped.
 */
export declare function handleCspReport(request: Request, limiter: RateLimit | undefined, posthogHost: string | undefined): Promise<Response>;
