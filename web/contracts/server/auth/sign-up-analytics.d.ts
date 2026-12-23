type SignUpContext = {
    path?: string;
    body?: unknown;
    headers?: Headers;
    request?: Request;
} | null | undefined;
/**
 * `auth:sign_up_completed`, sent once the user row exists. Google and ChatGPT
 * sign-ups end in a full-page redirect, so the browser never reports them as complete.
 * `entry` separates sign-ups an MCP client's OAuth consent started (the
 * authorize URL rides along as the sign-up redirect) from app sign-ups.
 */
export declare function captureSignUpCompleted(user: {
    id: string;
    analyticsOptedOut?: unknown;
}, ctx: SignUpContext): Promise<void>;
export declare function saveSignUpSource(userId: string, ctx: SignUpContext): Promise<void>;
export {};
