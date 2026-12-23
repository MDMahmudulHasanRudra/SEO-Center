export declare class AnalyticsApiError extends Error {
    readonly status: number;
    readonly retryAfterSeconds: number | null;
    constructor(status: number, message: string, retryAfterSeconds?: number | null);
}
export declare class AnalyticsMalformedResponseError extends Error {
    constructor(providerName: string);
}
/**
 * A self-hosted instance on the Docker edition: its DNS-pinning gateway carries
 * crawler GETs only, without the Authorization header an analytics API needs.
 */
export declare class SelfHostedUnavailableError extends Error {
    constructor(providerName: string);
}
/** A self-hosted address OpenSEO refuses to call (private, reserved or not https). */
export declare class SelfHostedAddressRejectedError extends Error {
    constructor(providerName: string);
}
