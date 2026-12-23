import type { WeeklyReportEventProperties } from "@/server/features/weekly-report/weeklyReportContent";
export declare function upsertHostedSignupContact({ userId, email, name, productUpdates, }: {
    userId: string;
    email: string;
    name?: string | null;
    productUpdates: boolean;
}): Promise<void>;
/** Adds the contact to the product updates list or removes it. Turning
 *  updates off leaves `subscribed` alone, because lifecycle emails depend on
 *  it; turning them on also resubscribes a contact who once unsubscribed from
 *  everything, since Loops won't email list members who are unsubscribed. */
export declare function updateProductUpdatesSubscription({ userId, email, optIn, }: {
    userId: string;
    email: string;
    optIn: boolean;
}): Promise<void>;
export declare function sendHostedVerificationEmail({ email, confirmationUrl, }: {
    email: string;
    confirmationUrl: string;
}): Promise<void>;
export declare function sendHostedInvitationEmail({ email, inviteUrl, organizationName, inviterName, inviterEmail, }: {
    email: string;
    inviteUrl: string;
    organizationName: string;
    inviterName: string;
    inviterEmail: string;
}): Promise<void>;
export declare function sendHostedPasswordResetEmail({ email, resetUrl, }: {
    email: string;
    resetUrl: string;
}): Promise<void>;
/** Tells the person their account will be deleted and how to stop it, which
 *  also warns them if someone else made the request. */
export declare function sendAccountDeletionScheduledEmail({ email, deletionDate, }: {
    email: string;
    /** As the email shows it, e.g. "November 16, 2026". */
    deletionDate: string;
}): Promise<void>;
/** The weekly Search Console report's Loops workflow settings, or null until
 *  both are set: the cron sends nothing before the Loops workflow is started. */
export declare function getWeeklyReportEventConfig(): {
    apiKey: string;
    eventName: string;
} | null;
export declare function sendWeeklyReportEvent(input: {
    config: {
        apiKey: string;
        eventName: string;
    };
    userId: string;
    email: string;
    idempotencyKey: string;
    eventProperties: WeeklyReportEventProperties;
}): Promise<{
    duplicate: boolean;
    rateLimitRemaining?: number | null;
}>;
