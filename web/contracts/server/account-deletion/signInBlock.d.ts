/**
 * Refuses a sign-in while the account waits to be deleted. Kept apart from
 * the service, which imports the auth instance that calls this. 400, not
 * 403: the sign-in page reads a 403 as an unverified email.
 */
export declare function assertNotScheduledForDeletion(userId: string): Promise<void>;
