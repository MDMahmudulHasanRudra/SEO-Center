export declare function getConsentPromptExperiment(userId: string): Promise<{
    showPrompt: boolean;
} | null>;
/**
 * Milestone writes for the dashboard's MCP activation card. Both are awaited
 * inline by their callers (not waitUntil) so the upsert runs inside the
 * request's DB client scope, and both swallow errors: activation tracking
 * must never fail an OAuth flow or a tool call.
 */
export declare function recordMcpAuthorized(organizationId: string): Promise<void>;
export declare function recordExternalMcpToolCall(caller: {
    userId: string;
    userEmail: string;
    organizationId: string;
}): Promise<void>;
/**
 * Tells the onboarding emails that a user connected an agent (OAuth consent
 * or a new API key), and which chat app it runs in. Whether OpenSEO has been
 * used from an agent is per workspace, so connecting in a workspace that
 * already has counts as used: a teammate who joins later isn't asked to try
 * their agent. Best-effort like the milestones above.
 */
export declare function markMcpConnected(user: {
    userId: string;
    userEmail: string;
    organizationId: string;
}, agentProvider?: "claude" | "chatgpt"): Promise<void>;
/**
 * An agent's first connection or first project finishes the user's
 * onboarding. Reports the completion only from the call that made it.
 * Best-effort like the milestones above: the agent's action already worked.
 */
export declare function completeOnboardingFromAgent(user: {
    userId: string;
    organizationId: string;
}, via: "agent_connect" | "agent_project"): Promise<void>;
