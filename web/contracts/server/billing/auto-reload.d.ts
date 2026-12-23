import type { EnsuredUserContext } from "@/middleware/ensure-user/types";
import { type AutoReloadSettings } from "@/shared/billing";
/**
 * Auto-reload: Autumn buys top-up credits with the organization's saved card
 * whenever the top-up balance is at or below the threshold, and the
 * organization's monthly budget caps what it spends on top-up credits per
 * billing cycle. Autumn holds both as customer billing controls on the same
 * balance (an auto top-up and a usage limit) and enforces them itself: it
 * buys after each deduction or refused check on the top-up balance, and
 * refuses the hold that would take the cycle's spend past the budget. This
 * module turns them on and off and records what Autumn reports back.
 */
type BillingCaller = Pick<EnsuredUserContext, "organizationId" | "role" | "userId">;
export declare function setOrganizationAutoReload(caller: BillingCaller, input: {
    enabled: false;
} | ({
    enabled: true;
} & AutoReloadSettings)): Promise<void>;
/** Turns auto-reload off for a customer who no longer holds a paid plan, so
 *  a canceled subscription stops the card charges with it. Called from the
 *  billing.updated sync. */
export declare function disableAutoReloadIfUnpaid(customerId: string): Promise<void>;
export declare const AUTO_RELOAD_WEBHOOK_TYPES: Set<string>;
/** Records what Autumn's auto top-up webhooks say about an organization's
 *  reloads: the notice the billing page shows, an email to the people who
 *  can fix the card, and analytics. The Autumn customer id is the
 *  organization id. */
export declare function handleAutoReloadWebhook(payload: unknown): Promise<void>;
export {};
