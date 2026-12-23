import type { BillingCustomerStatusSnapshot } from "./customer-status-model";
import type { BillingLifecycleEvent } from "./lifecycle-events";
/** Refreshes every member's billing properties in Loops and sends lifecycle
 *  events to the members who can manage billing — the only people who can act
 *  on a failed payment, and the ones who cancelled.
 *
 *  Each event's idempotency key is the event, organization, recipient and the
 *  previous snapshot's timestamp, which is stable across webhook retries, so a
 *  retried send lands in Loops's 24-hour dedup window. Loops caps the key at
 *  100 characters and the raw parts exceed that, so they are hashed. */
export declare function syncBillingStatusToLoops({ snapshot, events, previousSyncedAt, }: {
    snapshot: BillingCustomerStatusSnapshot;
    events: BillingLifecycleEvent[];
    previousSyncedAt: string | null;
}): Promise<void>;
/** Every member with their role, for billing email. */
export declare function getOrganizationContacts(organizationId: string): Promise<{
    userId: string;
    email: string;
    name: string;
    role: string;
}[]>;
