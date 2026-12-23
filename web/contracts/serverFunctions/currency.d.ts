import { z } from "zod";
import { Currency } from "@/shared/currency";
export declare const getCurrency: import("@tanstack/react-start").OptionalFetcher<readonly [import("@tanstack/react-start").FunctionMiddlewareAfterServer<{}, unknown, undefined, import("../middleware/ensure-user/types").EnsuredUserContext, undefined, undefined, undefined>], undefined, Promise<{
    currency: Currency;
    perUsd: number;
}>>;
export declare const setCurrency: import("@tanstack/react-start").RequiredFetcher<readonly [import("@tanstack/react-start").FunctionMiddlewareAfterServer<{}, unknown, undefined, import("../middleware/ensure-user/types").EnsuredUserContext, undefined, undefined, undefined>], z.ZodObject<{
    currency: z.ZodEnum<typeof Currency>;
}, z.core.$strip>, Promise<void>>;
