/**
 * Invites the organization's owner to review OpenSEO on its first MCP tool
 * call while paying, the point Trustpilot advised, once ever per
 * organization. Called on every successful external tool call; never throws,
 * so it can't fail one. Inert until the Trustpilot settings exist (hosted
 * production only).
 *
 * Only the database work runs inline. Trustpilot is called in the
 * background so a slow or failing Trustpilot never delays the tool call. A
 * failed send is reported to PostHog and not retried: the org is already
 * marked invited.
 */
export declare function inviteToReviewIfDue(organizationId: string): Promise<void>;
