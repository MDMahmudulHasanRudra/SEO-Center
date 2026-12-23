import { z } from "zod";
import { DistanceUnit } from "@/shared/distance-unit";
export declare const getDistanceUnit: import("@tanstack/react-start").OptionalFetcher<readonly [import("@tanstack/react-start").FunctionMiddlewareAfterServer<{}, unknown, undefined, import("../middleware/ensure-user/types").EnsuredUserContext, undefined, undefined, undefined>], undefined, Promise<DistanceUnit>>;
export declare const setDistanceUnit: import("@tanstack/react-start").RequiredFetcher<readonly [import("@tanstack/react-start").FunctionMiddlewareAfterServer<{}, unknown, undefined, import("../middleware/ensure-user/types").EnsuredUserContext, undefined, undefined, undefined>], z.ZodObject<{
    unit: z.ZodEnum<typeof DistanceUnit>;
}, z.core.$strip>, Promise<void>>;
