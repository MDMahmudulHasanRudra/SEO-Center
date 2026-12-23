import { z } from "zod";
import type { EnsuredUserContext } from "@/middleware/ensure-user/types";
export declare const teamProjectIdsSchema: z.ZodNullable<z.ZodArray<z.ZodString>>;
type TeamProjectIds = z.infer<typeof teamProjectIdsSchema>;
type TeamAccess = {
    role: "admin" | "member";
    projectIds: string[];
};
/** Validates the picks and resolves them to a role and project ids. */
export declare function resolveTeamAccess(organizationId: string, projectIds: TeamProjectIds): Promise<TeamAccess>;
/** Sets what a just-created (or re-sent) invitation grants. */
export declare function setInvitationAccess(invitationId: string, access: TeamAccess): Promise<void>;
export declare function setTeamMemberAccess(context: EnsuredUserContext, memberId: string, projectIds: TeamProjectIds): Promise<void>;
/** The projects picked for each member and pending invitation, by id. */
export declare function listTeamPicks(organizationId: string): Promise<{
    byMember: Map<string, string[]>;
    byInvitation: Map<string, string[]>;
}>;
export {};
