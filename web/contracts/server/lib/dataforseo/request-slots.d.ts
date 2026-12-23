/** Gives `fn` (one request's work) its own DataForSEO call cap. */
export declare function withDataforseoSlots<T>(fn: () => T): T;
/**
 * Runs one DataForSEO call once fewer than the cap are in flight for this
 * request. Outside a request (Workflows, cron, tests) it runs at once.
 */
export declare function inDataforseoSlot<T>(fn: () => Promise<T>): Promise<T>;
/**
 * Resolves with `calls`' result and runs `settle` (the credit settle for
 * them) once they finish. In a request it returns without waiting for the
 * settle, which queues behind the request's earlier settles; the calls and
 * the settle are registered with waitUntil, since workerd cancels pending I/O
 * once the client goes away and a hold that never settles would let a
 * disconnect skip the deduction. Outside a request (Workflows, cron, Durable
 * Objects, tests) it awaits the settle before returning.
 */
export declare function settleAfterCalls<T>(calls: Promise<T>, settle: () => Promise<void>): Promise<T>;
