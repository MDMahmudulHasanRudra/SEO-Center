import { type GoogleLinkProvider } from "@/shared/google-link";
export type GoogleOAuthIntegration = {
    provider: GoogleLinkProvider;
    providerId: string;
    displayName: string;
    callbackPath: `/${string}`;
    scopes: readonly string[];
    /** The data permission the integration can't work without. */
    requiredScope: string;
};
export declare const GSC_INTEGRATION: GoogleOAuthIntegration;
export declare const GA4_INTEGRATION: GoogleOAuthIntegration;
export declare function createGoogleAuthorizationUrl(input: {
    integration: GoogleOAuthIntegration;
    userId: string;
    callbackURL: string;
    publicOrigin: string;
}): Promise<string>;
/**
 * A currently valid access token for one of the user's Google grants,
 * refreshed against Google and re-persisted when it is about to expire.
 * `accountId` (the Google sub) picks between several grants for the same
 * provider; legacy connections without one fall back to the first grant.
 */
export declare function getGoogleAccessToken(input: {
    userId: string;
    providerId: string;
    accountId?: string;
}): Promise<string>;
/**
 * Revokes a Google access or refresh token. Google revokes the whole grant
 * the token belongs to (every scope this OAuth client holds for that Google
 * account), so callers must make sure no other stored grant still needs it.
 */
export declare function revokeGoogleToken(token: string): Promise<void>;
export declare function handleGoogleOAuthCallbackRequest(request: Request, integration: GoogleOAuthIntegration): Promise<Response>;
