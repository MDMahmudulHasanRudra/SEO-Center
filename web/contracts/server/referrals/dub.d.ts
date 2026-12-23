export declare const DUB_REFERRED_USER_KV_PREFIX = "dub:referred-user:";
export declare const DUB_REFERRED_ORG_KV_PREFIX = "dub:referred-org:";
/** Records a Dub lead and pins the referral in KV when the signup request
 *  carries a `dub_id` cookie. Must never fail the signup. */
export declare function captureDubReferralSignup(userId: string, request: Request | null | undefined): Promise<void>;
/** Copies a user's referral pin onto the organization they FOUNDED, keyed by
 *  org id (= Autumn customer id) so billing events resolve it directly.
 *  Founded, not merely owned or joined: commission is only for net-new users
 *  creating their own workspace — an invitee (even one later promoted to
 *  owner) must never attribute an existing org's revenue to their referrer.
 *  Called on every session (only touches the DB when a user pin exists);
 *  must never fail session creation. */
export declare function markDubReferredOrganization(userId: string): Promise<void>;
/** Billing-webhook entry point: fire-and-forget sale sweep for referred orgs.
 *  Must never fail the webhook response. */
export declare function trackDubSalesForOrganization(organizationId: string): Promise<void>;
/** Daily cron: sweep every referred org. Catches revenue the webhook path
 *  misses (renewals, one-time top-ups, invoices that were still open). */
export declare function sweepDubReferredOrganizations(): Promise<void>;
