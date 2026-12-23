export declare function deleteLoopsContact(userId: string, email: string): Promise<void>;
/** Deletes the person and queues deletion of their events and session
 *  recordings. PostHog's private
 *  API lives on the app host (us.posthog.com), not the ingestion host
 *  (us.i.posthog.com) the capture key uses. POSTHOG_HOST may also be a
 *  reverse proxy, which must never see the personal API key: then the app
 *  host is POSTHOG_API_HOST, or US cloud. */
export declare function deletePostHogPerson(userId: string): Promise<void>;
/** Deletes each organization's Autumn customer and the Stripe customer behind
 *  it, which also ends any subscription still on it. */
export declare function deleteAutumnCustomers(organizationIds: string[]): Promise<void>;
/** Deletes the review invitation data Trustpilot holds for the address.
 *  Skipped where Trustpilot isn't configured (it was never sent anything). */
export declare function deleteTrustpilotInvitations(email: string): Promise<void>;
