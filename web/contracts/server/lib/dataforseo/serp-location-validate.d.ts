/**
 * Ask the DataForSEO sandbox whether a SERP task with this location and
 * language would be accepted. The sandbox returns canned results but validates
 * request fields exactly like production and costs nothing, so a 20000 here
 * means the live endpoint will take the name too.
 */
export declare function probeSerpLocation(location: string | {
    location_code: number;
}, languageCode: string, options?: {
    signal?: AbortSignal;
}): Promise<{
    status_code: number;
    status_message: string;
}>;
/**
 * Reject a non-canonical `location_name` at save time instead of at check
 * time. DataForSEO matches `location_name` verbatim, so "Catonsville, MD"
 * fails every run with task status 40501 and the tracker silently records no
 * snapshots.
 *
 * Fails open: a sandbox outage must not block saving a tracker, and the worst
 * case is the pre-existing behaviour for that one config.
 */
export declare function assertSerpLocationNameAccepted(input: {
    locationName: string;
    languageCode: string;
    countryCode?: string;
}): Promise<void>;
/**
 * Whether DataForSEO has no Google results for this `location_code`, so a rank
 * check would have every task rejected with 40501. The supported-country list
 * can't answer this: trackers also hold city, state and unlisted-country codes
 * that DataForSEO serves.
 *
 * Fails open like the name check: only a rejection that names `location_code`
 * counts.
 */
export declare function isSerpLocationCodeRejected(locationCode: number, languageCode: string): Promise<boolean>;
