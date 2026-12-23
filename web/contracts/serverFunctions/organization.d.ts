import { z } from "zod";
export declare const getOrganizationContext: import("@tanstack/react-start").OptionalFetcher<readonly [import("@tanstack/react-start").FunctionMiddlewareAfterServer<{}, unknown, undefined, import("../middleware/ensure-user/types").EnsuredUserContext, undefined, undefined, undefined>], undefined, Promise<{
    organizationId: string;
    organizationName: string;
    role: string;
    organizations: {
        organizationId: string;
        organizationName: string;
        role: string;
    }[];
}>>;
export declare const getTeam: import("@tanstack/react-start").OptionalFetcher<readonly [import("@tanstack/react-start").FunctionMiddlewareAfterServer<{}, unknown, undefined, import("../middleware/ensure-user/types").EnsuredUserContext, undefined, undefined, undefined>], undefined, Promise<{
    members: {
        id: string;
        organizationId: string;
        role: "admin" | "member" | "owner";
        createdAt: Date;
        userId: string;
        user: {
            id: string;
            email: string;
            name: string;
            image?: string | undefined;
        };
        projectIds: string[] | null;
    }[];
    pendingInvitations: {
        id: string;
        organizationId: string;
        email: string;
        role: "admin" | "member" | "owner";
        status: import("better-auth/plugins").InvitationStatus;
        inviterId: string;
        expiresAt: Date;
        createdAt: Date;
        projectIds: string[] | null;
    }[];
}>>;
export declare const switchOrganization: import("@tanstack/react-start").RequiredFetcher<readonly [import("@tanstack/react-start").FunctionMiddlewareAfterServer<{}, unknown, undefined, import("../middleware/ensure-user/types").EnsuredUserContext, undefined, undefined, undefined>], z.ZodObject<{
    organizationId: z.ZodString;
}, z.core.$strip>, Promise<{
    organizationId: string;
}>>;
export declare const switchToProjectOrganization: import("@tanstack/react-start").RequiredFetcher<readonly [import("@tanstack/react-start").FunctionMiddlewareAfterServer<{}, unknown, undefined, import("../middleware/ensure-user/types").EnsuredUserContext, undefined, undefined, undefined>], z.ZodObject<{
    projectId: z.ZodString;
}, z.core.$strip>, Promise<{
    organizationId: string;
}>>;
export declare const sendTeamInvitation: import("@tanstack/react-start").RequiredFetcher<readonly [import("@tanstack/react-start").FunctionMiddlewareAfterServer<{}, unknown, undefined, import("../middleware/ensure-user/types").EnsuredUserContext, undefined, undefined, undefined>], z.ZodObject<{
    email: z.ZodString;
    projectIds: z.ZodNullable<z.ZodArray<z.ZodString>>;
}, z.core.$strip>, Promise<{
    invitationId: string;
    inviteUrl: string;
} | {
    invitationId: string;
    inviteUrl: undefined;
}>>;
export declare const setMemberAccess: import("@tanstack/react-start").RequiredFetcher<readonly [import("@tanstack/react-start").FunctionMiddlewareAfterServer<{}, unknown, undefined, import("../middleware/ensure-user/types").EnsuredUserContext, undefined, undefined, undefined>], z.ZodObject<{
    memberId: z.ZodString;
    projectIds: z.ZodNullable<z.ZodArray<z.ZodString>>;
}, z.core.$strip>, Promise<{
    memberId: string;
}>>;
export declare const transferOwnership: import("@tanstack/react-start").RequiredFetcher<readonly [import("@tanstack/react-start").FunctionMiddlewareAfterServer<{}, unknown, undefined, import("../middleware/ensure-user/types").EnsuredUserContext, undefined, undefined, undefined>], z.ZodObject<{
    memberId: z.ZodString;
}, z.core.$strip>, Promise<{
    memberId: string;
}>>;
