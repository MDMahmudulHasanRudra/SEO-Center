import type { EveryAppUser, GatewayCallFor } from "@every-app/sdk/server";
/**
 * Serve `fn` for a request the gateway forwarded with `user`'s verified
 * identity: gateway calls made while it runs forward that identity. A request
 * with no user (a public route) forwards nothing.
 */
export declare function serveEveryAppRequest<T>(request: Request, user: EveryAppUser | null, fn: () => T): T;
/**
 * The SDK's `for` for a gateway call made now: the served request while its
 * identity is good, else background work.
 */
export declare function gatewayCallFor(): GatewayCallFor;
/**
 * The SDK's `for` for a call on `userId`'s own connection to an OAuth
 * provider (Google): the served request when it is that member's and its
 * identity is good, else that member's connection named as background work
 * (a Workflow or another member reading a project whose
 * property `userId` connected).
 */
export declare function gatewayCallForUser(userId: string): GatewayCallFor;
