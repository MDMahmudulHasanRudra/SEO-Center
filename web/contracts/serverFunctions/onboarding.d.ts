import { z } from "zod";
export declare const getOnboardingAnswers: import("@tanstack/react-start").OptionalFetcher<readonly [import("@tanstack/react-start").FunctionMiddlewareAfterServer<{}, unknown, undefined, import("../middleware/ensure-user/types").EnsuredUserContext, undefined, undefined, undefined>], undefined, Promise<{
    completedAt: string | null;
    gscNudgeDismissedAt: string | null;
    sidebarNoticeDismissedAt: string | null;
    userCreatedAt: string | null;
    answers: {
        interestedFeatures: string[];
        workFor: string | null;
        clientWebsiteCount: string | null;
        foundVia: string | null;
    };
}>>;
export declare const getOnboardingAgent: import("@tanstack/react-start").OptionalFetcher<readonly [import("@tanstack/react-start").FunctionMiddlewareAfterServer<{}, unknown, undefined, import("../middleware/ensure-user/types").EnsuredUserContext, undefined, undefined, undefined>], undefined, Promise<{
    webChat: "chatgpt" | "claude" | null;
    domain: string | null;
} | null>>;
export declare const saveOnboardingAnswers: import("@tanstack/react-start").RequiredFetcher<readonly [import("@tanstack/react-start").FunctionMiddlewareAfterServer<{}, unknown, undefined, import("../middleware/ensure-user/types").EnsuredUserContext, undefined, undefined, undefined>], z.ZodObject<{
    interestedFeatures: z.ZodOptional<z.ZodArray<z.ZodString>>;
    workFor: z.ZodOptional<z.ZodString>;
    clientWebsiteCount: z.ZodOptional<z.ZodString>;
    foundVia: z.ZodOptional<z.ZodString>;
    completed: z.ZodOptional<z.ZodBoolean>;
}, z.core.$strip>, Promise<{
    ok: true;
}>>;
export declare const dismissGscNudge: import("@tanstack/react-start").OptionalFetcher<readonly [import("@tanstack/react-start").FunctionMiddlewareAfterServer<{}, unknown, undefined, import("../middleware/ensure-user/types").EnsuredUserContext, undefined, undefined, undefined>], undefined, Promise<{
    ok: true;
}>>;
export declare const dismissSidebarNotice: import("@tanstack/react-start").OptionalFetcher<readonly [import("@tanstack/react-start").FunctionMiddlewareAfterServer<{}, unknown, undefined, import("../middleware/ensure-user/types").EnsuredUserContext, undefined, undefined, undefined>], undefined, Promise<string>>;
