import { z } from "zod";
declare const ratesSchema: z.ZodObject<{
    EUR: z.ZodNumber;
    GBP: z.ZodNumber;
}, z.core.$strip>;
/** Units of each currency one US dollar buys. */
type RatesPerUsd = z.infer<typeof ratesSchema>;
/** The latest ECB reference rates against the US dollar. The last rates stay
 *  stored, so an outage of the rate source keeps the previous day's rates
 *  instead of breaking every page that shows CPC in euros or pounds. */
export declare function getRatesPerUsd(): Promise<RatesPerUsd>;
export {};
