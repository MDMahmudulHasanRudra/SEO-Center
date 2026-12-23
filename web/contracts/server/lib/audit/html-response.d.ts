import type { Response as BrowserResponse } from "@cloudflare/workers-types";
/**
 * The most HTML the audit reads from one page. Some themes inline over 1 MB
 * of CSS in the head, so a 1 MiB cap cut off the whole body.
 */
export declare const MAX_HTML_BYTES: number;
export declare function readTextUpTo(response: Response | BrowserResponse, maxBytes: number): Promise<string>;
/** The first `maxBytes` of `text` as UTF-8, as readTextUpTo keeps from a body. */
export declare function truncateToBytes(text: string, maxBytes: number): string;
/** Read a response body up to maxBytes; null when the body exceeds it. */
export declare function readBodyCapped(response: Response, maxBytes: number): Promise<string | null>;
