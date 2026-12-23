export interface SerpLocationResult {
    locationCode: number;
    locationName: string;
    locationType: string;
    displayLabel: string;
}
/**
 * Full sub-country location list for one country. `countryCode` is ISO
 * 3166-1 alpha-2 ("us", "gb") — the endpoint rejects country *names* with a
 * task-level Invalid Field error, which assertOk surfaces.
 *
 * The DataForSEO response is ~9.5MB for the US and the endpoint has no search
 * parameter, so the slimmed list (~1.5MB) is cached in KV (30d TTL, hot reads
 * edge-cached via cacheTtl); only a miss pays the origin fetch. The endpoint
 * is free (cost 0), so no billing envelope.
 */
export declare function fetchSerpLocationsForCountry(countryCode: string): Promise<SerpLocationResult[]>;
