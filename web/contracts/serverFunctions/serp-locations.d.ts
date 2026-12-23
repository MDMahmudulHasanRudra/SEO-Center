import { z } from "zod";
export declare const searchSerpLocations: import("@tanstack/react-start").RequiredFetcher<readonly [import("@tanstack/react-start").FunctionMiddlewareAfterServer<{}, unknown, undefined, import("../middleware/ensure-user/types").EnsuredUserContext, undefined, undefined, undefined>], z.ZodObject<{
    query: z.ZodString;
    countryCode: z.ZodString;
}, z.core.$strip>, Promise<import("@/server/lib/dataforseo/serp-locations").SerpLocationResult[]>>;
/**
 * Warm the per-country location cache so the first real search is fast.
 * Fired when the user switches to Local targeting; the first search per
 * country otherwise pays the full ~9.5MB DataForSEO fetch (~3s).
 */
export declare const prewarmSerpLocations: import("@tanstack/react-start").RequiredFetcher<readonly [import("@tanstack/react-start").FunctionMiddlewareAfterServer<{}, unknown, undefined, import("../middleware/ensure-user/types").EnsuredUserContext, undefined, undefined, undefined>], z.ZodObject<{
    countryCode: z.ZodString;
}, z.core.$strip>, Promise<{
    warmed: true;
}>>;
