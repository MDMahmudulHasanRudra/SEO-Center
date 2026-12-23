import { z } from "zod";
export declare function formatCoordinate(value: number): string;
export declare const businessDataNearSchema: z.ZodObject<{
    latitude: z.ZodNumber;
    longitude: z.ZodNumber;
    radiusKm: z.ZodOptional<z.ZodNumber>;
}, z.core.$strip>;
/** "lat,lng,radius" with the radius in meters, as Google business_data wants. */
export declare function formatBusinessDataCoordinate(near: {
    latitude: number;
    longitude: number;
    radiusKm?: number;
}): string;
export declare const businessIdentifierInputSchema: {
    readonly businessName: z.ZodOptional<z.ZodString>;
    readonly cid: z.ZodOptional<z.ZodString>;
    readonly placeId: z.ZodOptional<z.ZodString>;
};
type ResolvedBusinessIdentifier = {
    keyword?: string;
    cid?: string;
    placeId?: string;
};
/** Validates the exactly-one-identifier rule the business_data endpoints need. */
export declare function resolveBusinessIdentifier(args: {
    businessName?: string;
    cid?: string;
    placeId?: string;
}): ResolvedBusinessIdentifier;
/**
 * my_business_info and my_business_updates accept only `keyword`, which carries
 * the other identifiers through DataForSEO's documented `cid:` / `place_id:`
 * prefixes.
 */
export declare function businessIdentifierKeyword(identifier: ResolvedBusinessIdentifier): string;
/**
 * Allowlist projection for provider rows. Full DataForSEO rows carry image
 * URLs, xpaths, and tracking blobs that overflow MCP clients' tool-result
 * budgets; each tool declares the fields its consumers actually read.
 */
export declare function pickRowFields(row: unknown, fields: readonly string[]): Record<string, unknown>;
/** "lat,lng" with an optional trailing map zoom, as the Maps SERP wants. */
export declare function formatLocalSerpCoordinate(near: {
    latitude: number;
    longitude: number;
    zoom?: number;
}): string;
export {};
