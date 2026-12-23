/**
 * Throttles password sign-in and the reset and verification emails, so
 * passwords can't be guessed and an inbox can't be flooded at machine speed.
 * Counted per IP, and per email address so guesses spread over many IPs still
 * add up against one account. Returns the 429 to send, or null to carry on.
 *
 * Better Auth's own limiter is in-memory, which on Workers is per isolate, so
 * it never engages. The binding is declared in deploy/alchemy/alchemy.run.ts;
 * the wrangler.jsonc surfaces (local dev, Docker self-host) don't have it and
 * skip limiting.
 */
export declare function throttleAuthRequest(request: Request, limiter: RateLimit | undefined): Promise<Response | null>;
