import { type OAuthHelpers } from "@cloudflare/workers-oauth-provider";
export type OpenSeoOAuthEnv = Env & {
    OAUTH_KV: KVNamespace;
    OAUTH_PROVIDER?: OAuthHelpers;
};
type AppFetch = (request: Request) => Response | Promise<Response>;
export declare function getCapturedOAuthHelpers(): OAuthHelpers;
export declare function getConsentRequest(request: Request, query: string): Promise<{
    clientName: string | undefined;
    redirectUri: string;
    hasMcpScope: boolean;
}>;
export declare function createOpenSeoOAuthProvider(appFetch: AppFetch): {
    fetch(request: Request, env: OpenSeoOAuthEnv, ctx: ExecutionContext): Promise<Response>;
    purgeExpiredData(env: OpenSeoOAuthEnv): Promise<import("@cloudflare/workers-oauth-provider").PurgeResult>;
};
export {};
