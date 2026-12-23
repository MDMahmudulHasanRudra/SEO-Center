import { z } from "zod";
export declare const setProductUpdatesOptIn: import("@tanstack/react-start").RequiredFetcher<readonly [import("@tanstack/react-start").FunctionMiddlewareAfterServer<{}, unknown, undefined, import("../middleware/ensure-user/types").EnsuredUserContext, undefined, undefined, undefined>], z.ZodObject<{
    optIn: z.ZodBoolean;
}, z.core.$strip>, Promise<void>>;
