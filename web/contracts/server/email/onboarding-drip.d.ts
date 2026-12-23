/**
 * Server half of the onboarding email drip. Loops owns the timing, filters and
 * copy; the server only reports what a user has done. Milestones land as
 * contact properties the drip's emails filter on, and emails that react to
 * something happening are sent as events (the first audit's results go from
 * firstAuditEmails.ts). Every send is best-effort: a Loops outage must never
 * fail the action that triggered it.
 */
type OnboardingRecipient = {
    userId: string;
    userEmail: string;
};
type OnboardingMilestone = "auditStarted" | "gscConnected" | "rankTrackingSetUp" | "mcpConnected" | "mcpToolCalled";
export declare function markOnboardingMilestone(recipient: OnboardingRecipient, milestone: OnboardingMilestone, properties?: {
    agentProvider?: "claude" | "chatgpt";
    mcpToolCalled?: true;
}): Promise<void>;
export declare function sendCreditsExhaustedEvent(customer: OnboardingRecipient & {
    organizationId: string;
}): Promise<void>;
export {};
