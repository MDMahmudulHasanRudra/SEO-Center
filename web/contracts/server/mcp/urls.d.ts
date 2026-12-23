export declare function buildDashboardUrl(baseUrl: string, path: string, params?: Record<string, string | number | undefined>): string;
/** Why a tool sent the user to the plans page, as the link's utm_content. */
export declare enum PlansLinkSource {
    CreditsRefused = "credits_refused",
    PaidGate = "paid_gate",
    AuditCap = "audit_cap"
}
/**
 * The link a tool gives a user that credits or their plan blocked. App
 * directories let a tool explain that and link a page describing the plans,
 * never checkout or Billing, so MCP clients get the public pricing page. Its
 * utm_content sets these visits apart from the tags a client adds itself
 * (ChatGPT adds utm_source).
 */
export declare function buildPlansUrl(source: PlansLinkSource): string;
export declare function buildConnectGscUrl(baseUrl: string, projectId: string): string;
