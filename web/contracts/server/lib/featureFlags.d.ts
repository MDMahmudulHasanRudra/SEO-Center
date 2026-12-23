import type { FlagshipEvaluationContext } from "@cloudflare/workers-types";
/**
 * Every feature flag the server reads, through isFeatureFlagOn. Each is a
 * global boolean in hosted production's Flagship app, created and flipped in
 * the Cloudflare dashboard, so it can change without a deploy. Off is the
 * normal state, and a flag reads off whenever Flagship can't answer, so
 * nothing may depend on one being on.
 */
export declare enum FeatureFlag {
    PauseScheduledRankChecks = "pause-scheduled-rank-checks",
    PauseScheduledLocalChecks = "pause-scheduled-local-checks",
    PauseScheduledSiteAudits = "pause-scheduled-site-audits",
    ChatGptSignIn = "chatgpt-sign-in",
    SeoWrapped = "seo-wrapped"
}
/**
 * Numeric feature flags read through getFeatureFlagNumber. Only hosted
 * production binds FLAGS; everywhere else each flag returns its default.
 */
export declare enum NumericFeatureFlag {
    AgentRolloutPercent = "agent-rollout-percent",
    CloroSerpTrafficPercent = "cloro-serp-traffic-percent",
    CloroAiLiveTrafficPercent = "cloro-ai-live-traffic-percent",
    CloroAiScheduledTrafficPercent = "cloro-ai-scheduled-traffic-percent"
}
/**
 * Whether hosted production's Flagship binding is present on this Worker.
 */
export declare function hasFlagshipBinding(): Promise<boolean>;
/**
 * Whether a feature flag is on. Only hosted production binds FLAGS
 * (deploy/alchemy/alchemy.run.ts), so self-hosted instances and previews never
 * answer to our flags.
 */
export declare function isFeatureFlagOn(flag: FeatureFlag): Promise<boolean>;
/**
 * Numeric value of a feature flag, or `defaultValue` when FLAGS is unbound or
 * Flagship fails to answer.
 */
export declare function getFeatureFlagNumber(flag: NumericFeatureFlag, defaultValue?: number, ...context: [context?: FlagshipEvaluationContext]): Promise<number>;
