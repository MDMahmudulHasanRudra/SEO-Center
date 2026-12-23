import { z } from "zod";
export declare const getGoogleAccountRemovalImpact: import("@tanstack/react-start").RequiredFetcher<readonly [import("@tanstack/react-start").FunctionMiddlewareAfterServer<{}, unknown, undefined, import("../middleware/ensure-user/types").EnsuredUserContext, undefined, undefined, undefined>], z.ZodObject<{
    provider: z.ZodEnum<{
        ga4: "ga4";
        gsc: "gsc";
    }>;
    accountId: z.ZodString;
}, z.core.$strip>, Promise<{
    projectCount: number;
}>>;
export declare const removeGoogleAccount: import("@tanstack/react-start").RequiredFetcher<readonly [import("@tanstack/react-start").FunctionMiddlewareAfterServer<{}, unknown, undefined, import("../middleware/ensure-user/types").EnsuredUserContext, undefined, undefined, undefined>], z.ZodObject<{
    provider: z.ZodEnum<{
        ga4: "ga4";
        gsc: "gsc";
    }>;
    accountId: z.ZodString;
    confirmed: z.ZodLiteral<true>;
}, z.core.$strip>, Promise<{
    removed: true;
}>>;
