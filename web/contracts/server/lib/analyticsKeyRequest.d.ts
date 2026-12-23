/**
 * How an API-key provider's requests authenticate: the project's key sent as
 * a bearer token, or an Every App gateway's fetch, which puts the gateway's
 * key on each call.
 */
export type AnalyticsKeyAuth = {
    apiKey: string;
} | {
    gatewayFetch: typeof fetch;
};
/**
 * One request to an API-key analytics provider, returning its JSON. This
 * decides where a key may go: with a project key, plain fetch reaches only
 * the provider's fixed cloud origin, and any other URL goes through
 * publicFetch, so its origin must already have been screened with
 * screenSelfHostedOrigin. Through the gateway no key is set here. Redirects
 * are never followed.
 */
export declare function requestAnalyticsApi(input: {
    providerName: string;
    auth: AnalyticsKeyAuth;
    /** The URL is on the provider's fixed cloud origin. */
    cloud: boolean;
    url: string;
    method?: "GET" | "POST";
    body?: unknown;
}): Promise<unknown>;
