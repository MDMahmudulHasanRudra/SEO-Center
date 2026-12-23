import type { ApiKeyAnalyticsProvider } from "@/shared/analytics";
/**
 * API-key analytics providers through the Every App gateway
 * (AUTH_MODE=everyapp): the gateway holds one key per provider for every app
 * and puts it on each call, so OpenSEO stores none. Each provider's gateway
 * capability has the provider's own id (`posthog`, `umami`), declared in
 * everyapp.config.ts.
 */
/** Whether the gateway holds the analytics keys, instead of each project. */
export declare function analyticsKeyOnGateway(): Promise<boolean>;
/** Whether the gateway holds a key for `provider` OpenSEO may use. Never calls the provider. */
export declare function gatewayAnalyticsReady(provider: ApiKeyAnalyticsProvider): Promise<boolean>;
/**
 * A fetch that reaches `provider` with the gateway's key on it. Send the
 * provider's real URLs and no Authorization header.
 */
export declare function getGatewayAnalyticsFetch(provider: ApiKeyAnalyticsProvider): Promise<typeof fetch>;
