import type { EnsuredUserContext } from "@/middleware/ensure-user/types";
export declare function transferOrganizationOwnership(context: Pick<EnsuredUserContext, "userId" | "organizationId" | "role">, newOwnerMemberId: string): Promise<void>;
