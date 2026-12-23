export declare const META_SIGNUP_USER_KV_PREFIX = "meta:signup-user:";
export declare const META_SIGNUP_ORG_KV_PREFIX = "meta:signup-org:";
/** Custom events for the setup steps that come before paying. */
export declare enum MetaSetupEvent {
    AgentConnected = "AgentConnected",
    SearchConsoleConnected = "SearchConsoleConnected",
    WebsiteAdded = "WebsiteAdded"
}
/** Reports a signup and pins the visitor's Meta ids to the user so later
 *  setup, checkout and subscription events still attribute across devices.
 *  Must never fail the signup. */
export declare function captureMetaSignup(userId: string, request: Request | null | undefined): Promise<void>;
/** Copies a user's Meta signup pin onto the organization they FOUNDED, keyed
 *  by org id so setup steps and billing events resolve it directly. Founded,
 *  not merely joined: an invitee must never attribute an existing org to their
 *  ad. Removes the user pin once copied so later logins skip the DB lookup and
 *  the 30-day TTL isn't extended forever. Must never fail session creation. */
export declare function markMetaSignupOrganization(userId: string): Promise<void>;
/** Reports an organization reaching a setup step, once. Without advertising
 *  permission no marker is written, so a later allowed browser can still
 *  report it. Must never fail the step. */
export declare function captureMetaSetupStep(event: MetaSetupEvent, organizationId: string, request?: Request | null): Promise<void>;
/** Reports a click through to a tier plan's checkout. */
export declare function captureMetaCheckoutStart(organizationId: string, request: Request, planId: string): Promise<void>;
/** Pins the buyer's Meta ids for the organization's checkout, or clears
 *  earlier pins when the checkout browser opts out of advertising. Must never
 *  fail the checkout. */
export declare function pinMetaCheckout(organizationId: string, request: Request): Promise<void>;
/** Reports a new tier plan subscription for an organization whose checkout or
 *  signup was pinned. Must never fail the webhook. */
export declare function captureMetaPurchase(organizationId: string, planId: string): Promise<void>;
