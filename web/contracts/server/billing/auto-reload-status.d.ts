import type { autumn } from "@/server/billing/autumn";
import { type AutoReloadSettings } from "@/shared/billing";
type AutumnCustomer = Awaited<ReturnType<typeof autumn.customers.get>>;
export type AutoReloadStatus = AutoReloadSettings & {
    enabled: boolean;
    /** The top-up balance at or below which Autumn reloads. Fixed by the app,
     *  read back from Autumn. */
    thresholdUsd: number;
    /** Top-up credits spent so far this billing cycle, in USD, as Autumn
     *  counts them against the budget. Open holds count; the cycle resets
     *  with the monthly credits. */
    spentUsd: number;
    /** The last reload Autumn could not charge, until one succeeds or the
     *  settings are saved again. */
    failure: {
        reason: string;
        at: number;
    } | null;
};
export declare const AUTO_RELOAD_FAILURE_METADATA_KEY = "autoReloadFailure";
/** The customer's auto-reload control as the billing page shows it. Null
 *  when it has never been set up. */
export declare function readAutoReload(customer: AutumnCustomer): AutoReloadStatus | null;
/**
 * Whether turning auto-reload on buys the first reload right away, which the
 * page must say before the click. Autumn prices a reload from the
 * organization's own top-up purchase, so an organization without one gets
 * it now. Otherwise only when the top-up balance is already at or below the
 * threshold and Autumn would not buy on its own: it is off, or its last
 * reload failed (a successful charge is what lifts Autumn's pause on a
 * declining card). A balance above the threshold never buys now, so a retry
 * after a charge that landed cannot charge again.
 */
export declare function primesAutoReloadOnEnable(customer: AutumnCustomer): boolean;
export {};
