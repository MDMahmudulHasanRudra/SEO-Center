import { type OrgPermissionRequest } from "@/lib/org-permissions";
import type { EnsuredUserContext } from "@/middleware/ensure-user/types";
export declare function requireOrgPermission(context: Pick<EnsuredUserContext, "role">, permissions: OrgPermissionRequest): void;
