import { z } from "zod";
export declare const getMcpConsentRequest: import("@tanstack/react-start").RequiredFetcher<readonly [import("@tanstack/react-start").FunctionMiddlewareAfterServer<{}, unknown, undefined, import("../middleware/ensure-user/types").EnsuredUserContext, undefined, undefined, undefined>], z.ZodObject<{
    query: z.ZodString;
}, z.core.$strip>, Promise<{
    clientName: string | undefined;
    redirectUri: string;
    hasMcpScope: boolean;
}>>;
export declare const getMcpConsentPrompt: import("@tanstack/react-start").OptionalFetcher<readonly [import("@tanstack/react-start").FunctionMiddlewareAfterServer<{}, unknown, undefined, import("../middleware/ensure-user/types").EnsuredUserContext, undefined, undefined, undefined>], undefined, Promise<{
    showPrompt: boolean;
} | null>>;
export declare const listMcpConnections: import("@tanstack/react-start").OptionalFetcher<readonly [import("@tanstack/react-start").FunctionMiddlewareAfterServer<{}, unknown, undefined, import("../middleware/ensure-user/types").EnsuredUserContext, undefined, undefined, undefined>], undefined, Promise<({
    kind: "oauth";
    id: string;
    clientName: string;
    webChat: "chatgpt" | "claude" | null;
    createdAt: number;
    organizationId: string | null;
} | {
    kind: "stripe";
    id: string;
    clientName: string;
    webChat: null;
    createdAt: number;
    organizationId: string;
    stripeAccountId: string;
})[]>>;
export declare const revokeMcpConnection: import("@tanstack/react-start").RequiredFetcher<readonly [import("@tanstack/react-start").FunctionMiddlewareAfterServer<{}, unknown, undefined, import("../middleware/ensure-user/types").EnsuredUserContext, undefined, undefined, undefined>], z.ZodDiscriminatedUnion<[z.ZodObject<{
    kind: z.ZodLiteral<"oauth">;
    grantId: z.ZodString;
}, z.core.$strip>, z.ZodObject<{
    kind: z.ZodLiteral<"stripe">;
    organizationId: z.ZodString;
    stripeAccountId: z.ZodString;
}, z.core.$strip>], "kind">, Promise<void>>;
