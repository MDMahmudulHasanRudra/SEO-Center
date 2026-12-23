import type { WorkflowStep } from "cloudflare:workers";
/**
 * Fails the run, and returns true, when DataForSEO has no Google results for
 * the tracker's location. It rejects every task of such a check, so the run
 * would post tasks and then end with no reason.
 *
 * A code outside our country list may still be a city, state or country
 * DataForSEO serves, so its free sandbox decides. A tracker with a location
 * name sends the name, not the code.
 */
export declare function failRunOnUnsupportedLocation(step: WorkflowStep, input: {
    runId: string;
    locationCode: number;
    languageCode: string;
    locationName?: string;
}): Promise<boolean>;
