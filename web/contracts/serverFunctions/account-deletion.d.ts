import { z } from "zod";
export declare const getAccountDeletionStatus: import("@tanstack/react-start").OptionalFetcher<readonly [import("@tanstack/react-start").FunctionMiddlewareAfterServer<{}, unknown, undefined, import("../middleware/ensure-user/types").EnsuredUserContext, undefined, undefined, undefined>], undefined, Promise<{
    blockers: {
        kind: "shared_workspace";
        organizationName: string;
        otherMemberCount: number;
    }[];
    billingToStop: {
        organizationName: string;
        renewingPlan: boolean;
        autoReload: boolean;
    }[];
    signedInRecently: boolean;
    deletionDelayDays: number;
}>>;
export declare const requestAccountDeletion: import("@tanstack/react-start").RequiredFetcher<readonly [import("@tanstack/react-start").FunctionMiddlewareAfterServer<{}, unknown, undefined, import("../middleware/ensure-user/types").EnsuredUserContext, undefined, undefined, undefined>], z.ZodObject<{
    confirmEmail: z.ZodString;
}, z.core.$strip>, Promise<{
    deleteAfter: string;
}>>;
