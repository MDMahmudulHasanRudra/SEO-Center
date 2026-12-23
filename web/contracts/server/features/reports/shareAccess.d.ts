/**
 * Sharing needs a deployment with its own accounts (hosted and password modes): a
 * public origin and a sign-in page. The other self-hosted modes are behind
 * Cloudflare Access or have no auth at all, and neither can serve a link to a
 * reader who is not signed in. One predicate, so the mint, the share page and
 * the raw endpoint cannot disagree.
 */
export declare function sharesEnabled(): Promise<boolean>;
/**
 * The shape check both public entry points run before touching the database, so
 * a scanner walking `/s/<anything>` is answered without a query. Matches what
 * mintShareToken emits: 32 base64url characters.
 */
export declare const SHARE_TOKEN_PATTERN: RegExp;
