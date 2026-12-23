/**
 * `distinctId` must be the better-auth user id, the same identity
 * identifyAnalyticsUser and captureServerEvent send, so exceptions land on the
 * existing person profile. Omitting it makes posthog-node mint a fresh anonymous
 * id per event, so every error reports as many users affected as it has events.
 */
export declare function captureServerError(error: unknown, properties?: Record<string, string | null | undefined>, distinctId?: string): Promise<void>;
export declare function captureServerEvent(args: {
    distinctId: string;
    event: string;
    properties?: Record<string, unknown>;
    /** Null only before the user has an organization (sign-up). */
    organizationId: string | null;
}): Promise<void>;
