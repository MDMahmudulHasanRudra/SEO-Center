import { AnalyticsSetupProblem, type ApiKeyAnalyticsProvider } from "@/shared/analytics";
/** Why setup couldn't reach the provider with the address and key entered. */
export declare function setupProblem(error: unknown): AnalyticsSetupProblem;
/**
 * A report failure as the shared analytics error codes. `reconnectHint` tells
 * a person what key to connect with when the saved one is rejected.
 */
export declare function mapApiKeyProviderError(error: unknown, provider: ApiKeyAnalyticsProvider, reconnectHint: string): never;
