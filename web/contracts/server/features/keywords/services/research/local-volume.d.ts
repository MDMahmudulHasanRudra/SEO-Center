import type { BillingCustomerContext } from "@/server/billing/subscription";
import type { CreditFeature } from "@/shared/billing-credit-features";
import type { EnrichedKeyword } from "./helpers";
/**
 * Reject a location that is not a city, county, or region of the country
 * before any paid call runs. The registry is the same list the location
 * picker searches, so it also keeps postal codes out.
 */
export declare function assertLocalResearchLocation(locationCode: number, locationName: string): Promise<void>;
/**
 * Replace each row's volume, trend, CPC, and competition with Google Ads
 * numbers for one city, county, or region. Keyword difficulty and intent stay
 * national: Labs only serves countries. A keyword Google Ads does not return
 * (collapsed close variants, or text Ads rejects) gets null metrics, never the
 * national numbers.
 */
export declare function localizeResearchRows(rows: EnrichedKeyword[], params: {
    locationCode: number;
    locationName: string;
    languageCode: string;
    creditFeature?: CreditFeature;
}, billingCustomer: BillingCustomerContext): Promise<EnrichedKeyword[]>;
