import type { AuthRequest, OAuthHelpers } from "@cloudflare/workers-oauth-provider";
/**
 * Issues the MCP grant for an approved authorize request and returns the
 * client redirect.
 */
export declare function completeMcpGrant(input: {
    request: Request;
    oauth: OAuthHelpers;
    authRequest: AuthRequest;
    scopes: string[];
    context: {
        userId: string;
        userEmail: string;
        organizationId: string;
    };
}): Promise<string>;
export declare const OAUTH_AUTHORIZATION_PARAM_NAMES: readonly ["response_type", "client_id", "redirect_uri", "scope", "state", "code_challenge", "code_challenge_method", "resource"];
export declare function getRelativeRequestTarget(request: Request): string;
export declare function jsonResponse(body: unknown, init?: ResponseInit): Response;
export declare function csrfProtected(request: Request): boolean;
export declare function resolveContextForConsent(request: Request): Promise<import("../../middleware/ensure-user/types").EnsuredUserContext | null>;
export declare function buildAuthorizeRequestFromConsentQuery(request: Request, query: string): Request<unknown, CfProperties<unknown>>;
export declare function getGrantedMcpScopes(requestedScopes: string[]): string[] | null;
