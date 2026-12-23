import { Currency } from "@/shared/currency";
/** The user's saved currency, or `fallback` when they haven't picked one,
 *  with how many units of it one US dollar buys. CPC is stored in US
 *  dollars, so it shows in dollars when no exchange rate can be found. */
declare function get(input: {
    userId: string;
    fallback: Currency;
}): Promise<{
    currency: Currency;
    perUsd: number;
}>;
declare function set(input: {
    userId: string;
    currency: Currency;
}): Promise<void>;
export declare const CurrencyService: {
    get: typeof get;
    set: typeof set;
};
export {};
