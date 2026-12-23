import type { SaveProjectWebsiteSetup } from "@/types/schemas/projectWebsite";
import type { BillingCustomerContext } from "@/server/billing/subscription";
/** Seeds weekly tracking from website setup's first three suggested topics. */
export declare function prepareWebsiteTracking(input: Pick<SaveProjectWebsiteSetup, "projectId" | "suggestedTopics">, market: {
    locationCode: number;
    languageCode: string;
}): Promise<import("../repositories/aiVisibilityConfigurationRepository").ConfigurationRows | null>;
/**
 * In-app onboarding collects the seeded prompts once, so Prompt Tracking
 * opens on a run in progress rather than an empty tracker. The run is the
 * tracker's baseline; collection checks credits before paid work. Setup is
 * already saved, so a run that cannot start leaves the prompts ready to run.
 */
export declare function startWebsiteTrackingRun(projectId: string, billing: BillingCustomerContext): Promise<void>;
