import type { Autumn } from "autumn-js";
/** Shape-preserving lazy facade over the SDK client: call sites keep the
 *  plain `autumn.check(...)` form. Covers only the methods we use — add a
 *  line here when adopting a new one. */
export declare const autumn: {
    check: (...args: Parameters<Autumn["check"]>) => Promise<import("autumn-js").CheckResponse>;
    track: (...args: Parameters<Autumn["track"]>) => Promise<import("autumn-js").TrackResponse>;
    customers: {
        getOrCreate: (...args: Parameters<Autumn["customers"]["getOrCreate"]>) => Promise<import("autumn-js").Customer>;
        get: (...args: Parameters<Autumn["customers"]["get"]>) => Promise<import("autumn-js").GetCustomerResponse>;
        update: (...args: Parameters<Autumn["customers"]["update"]>) => Promise<import("autumn-js").UpdateCustomerResponse>;
        delete: (...args: Parameters<Autumn["customers"]["delete"]>) => Promise<import("autumn-js").DeleteCustomerResponse>;
    };
    events: {
        aggregate: (...args: Parameters<Autumn["events"]["aggregate"]>) => Promise<import("autumn-js").AggregateEventsResponse>;
    };
    invoices: {
        list: (...args: Parameters<Autumn["invoices"]["list"]>) => Promise<import("autumn-js").ListInvoicesResponse>;
    };
    balances: {
        finalize: (...args: Parameters<Autumn["balances"]["finalize"]>) => Promise<import("autumn-js").FinalizeLockResponse>;
        update: (...args: Parameters<Autumn["balances"]["update"]>) => Promise<import("autumn-js").UpdateBalanceResponse>;
    };
    billing: {
        attach: (...args: Parameters<Autumn["billing"]["attach"]>) => Promise<import("autumn-js").AttachResponse>;
        previewAttach: (...args: Parameters<Autumn["billing"]["previewAttach"]>) => Promise<import("autumn-js").PreviewAttachResponse>;
        openCustomerPortal: (...args: Parameters<Autumn["billing"]["openCustomerPortal"]>) => Promise<import("autumn-js").OpenCustomerPortalResponse>;
        update: (...args: Parameters<Autumn["billing"]["update"]>) => Promise<import("autumn-js").BillingUpdateResponse>;
    };
};
export declare const AUTUMN_TRACK_RETRY_OPTIONS: Parameters<Autumn["track"]>[1];
export declare const AUTUMN_CHARGE_OPTIONS: Parameters<Autumn["billing"]["attach"]>[1];
