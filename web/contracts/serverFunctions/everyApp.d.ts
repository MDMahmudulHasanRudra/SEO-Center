/** The signed-in person and their gateway, for the account menu. */
export declare const getEveryAppAccount: import("@tanstack/react-start").OptionalFetcher<readonly [import("@tanstack/react-start").FunctionMiddlewareAfterServer<{}, unknown, undefined, import("../middleware/ensure-user/types").EnsuredUserContext, undefined, undefined, undefined>], undefined, Promise<{
    email: string;
    gatewayUrl: string | null;
} | null>>;
