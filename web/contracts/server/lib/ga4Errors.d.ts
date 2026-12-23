export declare class Ga4AdminApiError extends Error {
    readonly status: number;
    constructor(status: number, message: string);
}
export declare class Ga4TokenError extends Error {
    readonly cause?: unknown;
    constructor(message: string, cause?: unknown);
}
export declare class Ga4DataApiError extends Error {
    readonly status: number;
    readonly retryAfterSeconds: number | null;
    readonly upstreamReason: string | null;
    constructor(status: number, message: string, retryAfterSeconds?: number | null, upstreamReason?: string | null);
}
export declare class Ga4MalformedResponseError extends Error {
    constructor();
}
