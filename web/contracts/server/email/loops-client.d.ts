type LoopsContactProperty = string | number | boolean | null | undefined | Record<string, boolean>;
type LoopsContactUpdatePayload = {
    email?: string;
    userId?: string;
    firstName?: string;
    lastName?: string;
    source?: string;
    subscribed?: boolean;
    userGroup?: string;
    mailingLists?: Record<string, boolean>;
} & Record<string, LoopsContactProperty>;
export declare function updateLoopsContact({ apiKey, payload, logContext, }: {
    apiKey: string;
    payload: LoopsContactUpdatePayload;
    logContext?: Record<string, unknown>;
}): Promise<void>;
type LoopsEventPayload = {
    email: string;
    userId: string;
    eventName: string;
    eventProperties?: Record<string, string | number | boolean>;
};
/** Sends a Loops event, which triggers any workflow listening for it. Loops
 *  honours the idempotency key for 24 hours and answers a replay with 409,
 *  which is a success here: the email was already queued. Returns whether
 *  this call was such a replay and the team's remaining rate-limit headroom. */
export declare function sendLoopsEvent({ apiKey, payload, idempotencyKey, retryRateLimit, logContext, }: {
    apiKey: string;
    payload: LoopsEventPayload;
    idempotencyKey: string;
    /** Back off and retry HTTP 429 for background batch senders. */
    retryRateLimit?: boolean;
    logContext?: Record<string, unknown>;
}): Promise<{
    duplicate: boolean;
    rateLimitRemaining?: number | null;
}>;
export declare function getContactNameParts(name: string | null | undefined): {};
export {};
