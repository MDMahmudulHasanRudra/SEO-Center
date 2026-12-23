export declare const OAUTH_AUTHORIZE_PATH = "/api/auth/oauth2/authorize";
export declare function normalizeAuthRedirect(value: string | null | undefined): string;
export declare function getOAuthSignedQuery(search: string | null | undefined): string | null;
export declare function getAuthRedirectFromSearch(search: string | null | undefined, redirect: string | null | undefined): string;
export declare function getCurrentAuthRedirect(redirect: string | null | undefined, location?: Pick<Location, "search"> | null | undefined): string;
/**
 * Where an account that already exists goes from /sign-up. The pricing page's
 * Base monthly button signs up with ?plan=base: a new account starts free and
 * goes through onboarding, but an account that already exists chose the
 * plan, so it goes to that plan's checkout instead of back to the app.
 */
export declare function getExistingAccountRedirect(redirectTo: string, plan: "base" | undefined): string;
export declare function getCurrentAuthRedirectFromHref(href: string): string;
/**
 * Routes served as a raw document by a server handler, with no client
 * component. They are still matchable in the generated client route tree, where
 * a route with no component renders an empty shell — so an SPA navigation to
 * one lands the user on a blank page. Navigate to these with a document load.
 */
export declare function isDocumentRoute(redirectTo: string): boolean;
/**
 * Better Auth only accepts a relative callbackURL made of a narrow character
 * set, so a redirect like an MCP authorize URL (`redirect_uri=http://...`) or
 * one with a `#hash` fails as "Invalid callbackURL". An absolute same-origin
 * URL is checked against trustedOrigins by origin alone. Reads `window`, so
 * call it from event handlers, not during render.
 */
export declare function toAuthCallbackURL(redirectTo: string): string;
export declare function getSignInSearch(redirectTo: string): {
    redirect?: undefined;
} | {
    redirect: string;
};
export declare function getVerifyEmailSearch(email: string | undefined, redirectTo: string): {
    email?: string;
    redirect?: string;
};
export declare function getSignInHref(redirectTo: string): string;
export declare function getSignInHrefForLocation(location: {
    pathname: string;
    search: string;
    hash?: string;
}): string;
