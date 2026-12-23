export declare const GSC_API_DISABLED_MESSAGE = "The Search Console API isn't enabled in the Google Cloud project that owns this deployment's OAuth client. Enable it, then retry.";
export declare class GscApiError extends Error {
    readonly status: number;
    readonly body?: string | undefined;
    constructor(status: number, message: string, body?: string | undefined);
    /** Google's 403 when the API isn't enabled in the OAuth client's Cloud
     *  project: a self-host setup fault, not a dead grant. */
    get apiDisabled(): boolean;
}
export declare class GscTokenError extends Error {
    readonly cause?: unknown;
    constructor(message: string, cause?: unknown);
}
export declare class GscNotConnectedError extends Error {
    readonly projectId: string;
    constructor(projectId: string);
}
